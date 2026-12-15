using System.Text.Json;
using LendCore.Application;
using LendCore.Domain;
using Microsoft.EntityFrameworkCore;

namespace LendCore.Infrastructure;

public sealed class PersistentDrawdownService(
    LendCoreDbContext db,
    DeterministicDrawdownPipeline pipeline,
    IEnumerable<IIntegrationAdapter> integrationAdapters) : IDrawdownService
{
    public async Task<IReadOnlyList<FacilityView>> GetFacilitiesAsync(
        TenantIdentity identity,
        CancellationToken cancellationToken) =>
        await db.Facilities.AsNoTracking()
            .Where(x => x.TenantCode == identity.TenantCode)
            .OrderBy(x => x.Name)
            .Select(x => new FacilityView(x.Id, x.Name, x.Currency, x.Limit, x.Available))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DrawdownView>> ListAsync(
        TenantIdentity identity,
        CancellationToken cancellationToken)
    {
        var entities = await db.Drawdowns.AsNoTracking()
            .Where(x => x.TenantCode == identity.TenantCode)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        var result = new List<DrawdownView>(entities.Count);
        foreach (var entity in entities)
        {
            result.Add(await ToViewAsync(entity, cancellationToken));
        }

        return result;
    }

    public async Task<ModernEvaluationOutcome> PreviewAsync(
        TenantIdentity identity,
        Guid facilityId,
        decimal amount,
        string currency,
        IReadOnlyDictionary<string, string?> customFields,
        string configurationVersion,
        CancellationToken cancellationToken)
    {
        var facility = await db.Facilities.AsNoTracking().SingleOrDefaultAsync(
            x => x.TenantCode == identity.TenantCode && x.Id == facilityId,
            cancellationToken) ?? throw new KeyNotFoundException("Facility was not found.");

        FinancialInvariants.EnsureFacilityCanFund(amount, currency, facility.Available, facility.Currency);
        var evaluation = pipeline.Evaluate(new(identity.TenantCode, amount, currency, customFields));
        if (!string.Equals(configurationVersion, evaluation.ConfigurationVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Configuration version '{configurationVersion}' is stale; active version is '{evaluation.ConfigurationVersion}'.");
        }

        return evaluation;
    }

    public async Task<DrawdownView?> GetAsync(
        TenantIdentity identity,
        Guid id,
        CancellationToken cancellationToken)
    {
        var entity = await db.Drawdowns.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantCode == identity.TenantCode && x.Id == id, cancellationToken);
        return entity is null ? null : await ToViewAsync(entity, cancellationToken);
    }

    public async Task<DrawdownView> SubmitAsync(
        TenantIdentity identity,
        SubmitDrawdownCommand command,
        CancellationToken cancellationToken)
    {
        var existing = await db.Drawdowns.AsNoTracking().SingleOrDefaultAsync(
            x => x.TenantCode == identity.TenantCode && x.IdempotencyKey == command.IdempotencyKey,
            cancellationToken);
        if (existing is not null)
        {
            return await ToViewAsync(existing, cancellationToken);
        }

        var facility = await db.Facilities.SingleOrDefaultAsync(
            x => x.TenantCode == identity.TenantCode && x.Id == command.FacilityId,
            cancellationToken) ?? throw new KeyNotFoundException("Facility was not found.");

        FinancialInvariants.EnsureFacilityCanFund(
            command.Amount,
            command.Currency,
            facility.Available,
            facility.Currency);

        var evaluation = pipeline.Evaluate(new(
            identity.TenantCode,
            command.Amount,
            command.Currency,
            command.CustomFields));

        if (!evaluation.Accepted)
        {
            throw new DrawdownValidationException(evaluation.Errors);
        }

        if (!string.Equals(command.ConfigurationVersion, evaluation.ConfigurationVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Configuration version '{command.ConfigurationVersion}' is stale; active version is '{evaluation.ConfigurationVersion}'.");
        }

        var now = DateTimeOffset.UtcNow;
        var entity = new DrawdownEntity
        {
            Id = Guid.NewGuid(),
            TenantCode = identity.TenantCode,
            FacilityId = facility.Id,
            Amount = command.Amount,
            Currency = command.Currency,
            CustomFieldsJson = JsonSerializer.Serialize(command.CustomFields),
            BaseFee = evaluation.BaseFee!.Value,
            PricingAdjustment = evaluation.PricingAdjustment!.Value,
            FinalFee = evaluation.FinalFee!.Value,
            RequiredApprovals = evaluation.RequiredApprovals!.Value,
            ApprovalPolicy = evaluation.ApprovalPolicy!,
            IntegrationRoute = evaluation.IntegrationRoute!,
            ConfigurationVersion = evaluation.ConfigurationVersion,
            Status = "PendingApproval",
            IdempotencyKey = command.IdempotencyKey,
            CreatedAt = now
        };

        db.Drawdowns.Add(entity);
        db.AuditEvents.Add(Audit(identity, "DrawdownSubmitted", entity.Id,
            $"Configuration={entity.ConfigurationVersion};RequiredApprovals={entity.RequiredApprovals}"));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            existing = await db.Drawdowns.AsNoTracking().SingleOrDefaultAsync(
                x => x.TenantCode == identity.TenantCode && x.IdempotencyKey == command.IdempotencyKey,
                cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return await ToViewAsync(existing, cancellationToken);
        }

        return await ToViewAsync(entity, cancellationToken);
    }

    public async Task<ApprovalView> ApproveAsync(
        TenantIdentity identity,
        Guid drawdownId,
        CancellationToken cancellationToken)
    {
        var drawdown = await db.Drawdowns.SingleOrDefaultAsync(
            x => x.TenantCode == identity.TenantCode && x.Id == drawdownId,
            cancellationToken) ?? throw new KeyNotFoundException("Drawdown was not found.");

        if (drawdown.Status == "Posted")
        {
            throw new InvalidOperationException("A posted drawdown cannot receive approvals.");
        }

        if (await db.Approvals.AnyAsync(
                x => x.TenantCode == identity.TenantCode
                     && x.DrawdownId == drawdownId
                     && x.ApproverId == identity.SubjectId,
                cancellationToken))
        {
            throw new InvalidOperationException("The same approver cannot approve a drawdown twice.");
        }

        var approval = new ApprovalEntity
        {
            Id = Guid.NewGuid(),
            TenantCode = identity.TenantCode,
            DrawdownId = drawdownId,
            ApproverId = identity.SubjectId,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Approvals.Add(approval);
        db.AuditEvents.Add(Audit(identity, "DrawdownApproved", drawdownId, "Approval recorded."));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("The same approver cannot approve a drawdown twice.");
        }

        return new(approval.Id, approval.DrawdownId, approval.ApproverId, approval.CreatedAt);
    }

    public async Task<DrawdownView> PostAsync(
        TenantIdentity identity,
        Guid drawdownId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var drawdown = await db.Drawdowns.SingleOrDefaultAsync(
            x => x.TenantCode == identity.TenantCode && x.Id == drawdownId,
            cancellationToken) ?? throw new KeyNotFoundException("Drawdown was not found.");

        if (drawdown.Status == "Posted")
        {
            await transaction.RollbackAsync(cancellationToken);
            return await ToViewAsync(drawdown, cancellationToken);
        }

        var approvalCount = await db.Approvals.CountAsync(
            x => x.TenantCode == identity.TenantCode && x.DrawdownId == drawdownId,
            cancellationToken);
        FinancialInvariants.EnsurePostingAllowed(approvalCount, drawdown.RequiredApprovals, drawdown.Status);

        var facility = await db.Facilities.SingleAsync(
            x => x.TenantCode == identity.TenantCode && x.Id == drawdown.FacilityId,
            cancellationToken);
        FinancialInvariants.EnsureFacilityCanFund(
            drawdown.Amount, drawdown.Currency, facility.Available, facility.Currency);

        facility.Available -= drawdown.Amount;
        facility.ConcurrencyStamp = Guid.NewGuid();
        drawdown.Status = "Posted";
        drawdown.PostedAt = DateTimeOffset.UtcNow;
        drawdown.ConcurrencyStamp = Guid.NewGuid();

        db.Outbox.Add(new OutboxEntity
        {
            Id = Guid.NewGuid(),
            TenantCode = identity.TenantCode,
            DrawdownId = drawdown.Id,
            Route = drawdown.IntegrationRoute,
            PayloadJson = JsonSerializer.Serialize(new { drawdown.Id, drawdown.Amount, drawdown.Currency }),
            Status = "Pending",
            CreatedAt = DateTimeOffset.UtcNow
        });
        db.AuditEvents.Add(Audit(identity, "DrawdownPosted", drawdown.Id,
            $"Route={drawdown.IntegrationRoute}"));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            var posted = await db.Drawdowns.AsNoTracking().SingleAsync(
                x => x.TenantCode == identity.TenantCode && x.Id == drawdownId,
                cancellationToken);
            if (posted.Status != "Posted")
            {
                throw;
            }

            return await ToViewAsync(posted, cancellationToken);
        }

        return await ToViewAsync(drawdown, cancellationToken);
    }

    public async Task<IReadOnlyList<AuditView>> GetAuditAsync(
        TenantIdentity identity,
        CancellationToken cancellationToken) =>
        await db.AuditEvents.AsNoTracking()
            .Where(x => x.TenantCode == identity.TenantCode)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AuditView(x.Id, x.EventType, x.DrawdownId, x.ActorId, x.Details, x.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OutboxView>> GetOutboxAsync(
        TenantIdentity identity,
        CancellationToken cancellationToken) =>
        await db.Outbox.AsNoTracking()
            .Where(x => x.TenantCode == identity.TenantCode)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new OutboxView(x.Id, x.DrawdownId, x.Route, x.Status, x.CreatedAt, x.DispatchedAt))
            .ToListAsync(cancellationToken);

    public async Task<int> DispatchOutboxAsync(
        TenantIdentity identity,
        CancellationToken cancellationToken)
    {
        var adapters = integrationAdapters.ToDictionary(adapter => adapter.Route, StringComparer.Ordinal);
        var pending = await db.Outbox
            .Where(x => x.TenantCode == identity.TenantCode && x.Status == "Pending")
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        foreach (var item in pending)
        {
            if (!adapters.TryGetValue(item.Route, out var adapter))
            {
                throw new InvalidOperationException($"No approved integration adapter is registered for '{item.Route}'.");
            }

            await adapter.PublishAsync(item.PayloadJson, cancellationToken);
            item.Status = "Published";
            item.DispatchedAt = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return pending.Count;
    }

    private async Task<DrawdownView> ToViewAsync(DrawdownEntity entity, CancellationToken cancellationToken)
    {
        var approvals = await db.Approvals.CountAsync(
            x => x.TenantCode == entity.TenantCode && x.DrawdownId == entity.Id,
            cancellationToken);
        var fields = JsonSerializer.Deserialize<Dictionary<string, string?>>(entity.CustomFieldsJson)
            ?? new Dictionary<string, string?>();

        return new(
            entity.Id,
            entity.FacilityId,
            entity.Amount,
            entity.Currency,
            fields,
            entity.BaseFee,
            entity.PricingAdjustment,
            entity.FinalFee,
            entity.RequiredApprovals,
            approvals,
            entity.Status,
            entity.ApprovalPolicy,
            entity.IntegrationRoute,
            entity.ConfigurationVersion);
    }

    private static AuditEntity Audit(TenantIdentity identity, string type, Guid? drawdownId, string details) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantCode = identity.TenantCode,
            EventType = type,
            DrawdownId = drawdownId,
            ActorId = identity.SubjectId,
            Details = details,
            CreatedAt = DateTimeOffset.UtcNow
        };
}

public sealed class DrawdownValidationException(IReadOnlyList<ValidationFailure> failures)
    : Exception("Drawdown validation failed.")
{
    public IReadOnlyList<ValidationFailure> Failures { get; } = failures;
}

