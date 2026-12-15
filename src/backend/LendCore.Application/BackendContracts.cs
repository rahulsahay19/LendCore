using LendCore.Domain;

namespace LendCore.Application;

public sealed record TenantIdentity(
    string TenantCode,
    string SubjectId,
    IReadOnlySet<string> Roles);

public sealed record FacilityView(
    Guid Id,
    string Name,
    string Currency,
    decimal Limit,
    decimal Available);

public sealed record SubmitDrawdownCommand(
    Guid FacilityId,
    decimal Amount,
    string Currency,
    IReadOnlyDictionary<string, string?> CustomFields,
    string ConfigurationVersion,
    string IdempotencyKey);

public sealed record DrawdownView(
    Guid Id,
    Guid FacilityId,
    decimal Amount,
    string Currency,
    IReadOnlyDictionary<string, string?> CustomFields,
    decimal BaseFee,
    decimal PricingAdjustment,
    decimal FinalFee,
    int RequiredApprovals,
    int ApprovalsReceived,
    string Status,
    string ApprovalPolicy,
    string IntegrationRoute,
    string ConfigurationVersion);

public sealed record ApprovalView(
    Guid Id,
    Guid DrawdownId,
    string ApproverId,
    DateTimeOffset CreatedAt);

public sealed record AuditView(
    Guid Id,
    string EventType,
    Guid? DrawdownId,
    string ActorId,
    string Details,
    DateTimeOffset CreatedAt);

public sealed record OutboxView(
    Guid Id,
    Guid DrawdownId,
    string Route,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DispatchedAt);

public sealed record ParityRequest(
    string TenantCode,
    decimal Amount,
    string Currency,
    IReadOnlyDictionary<string, string?> CustomFields);

public sealed record ParityError(string Code, string Field, string Message);

public sealed record ParityOutcome(
    bool Accepted,
    IReadOnlyList<ParityError> Errors,
    string Currency,
    decimal? BaseFee,
    decimal? PricingAdjustment,
    decimal? FinalFee,
    int? RequiredApprovals,
    string? ApprovalPolicy,
    string? IntegrationRoute);

public interface ILegacyParityEvaluator
{
    ParityOutcome Evaluate(ParityRequest request);
}

public interface IDrawdownService
{
    Task<IReadOnlyList<FacilityView>> GetFacilitiesAsync(TenantIdentity identity, CancellationToken cancellationToken);
    Task<IReadOnlyList<DrawdownView>> ListAsync(TenantIdentity identity, CancellationToken cancellationToken);
    Task<ModernEvaluationOutcome> PreviewAsync(
        TenantIdentity identity,
        Guid facilityId,
        decimal amount,
        string currency,
        IReadOnlyDictionary<string, string?> customFields,
        string configurationVersion,
        CancellationToken cancellationToken);
    Task<DrawdownView?> GetAsync(TenantIdentity identity, Guid id, CancellationToken cancellationToken);
    Task<DrawdownView> SubmitAsync(TenantIdentity identity, SubmitDrawdownCommand command, CancellationToken cancellationToken);
    Task<ApprovalView> ApproveAsync(TenantIdentity identity, Guid drawdownId, CancellationToken cancellationToken);
    Task<DrawdownView> PostAsync(TenantIdentity identity, Guid drawdownId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditView>> GetAuditAsync(TenantIdentity identity, CancellationToken cancellationToken);
    Task<IReadOnlyList<OutboxView>> GetOutboxAsync(TenantIdentity identity, CancellationToken cancellationToken);
    Task<int> DispatchOutboxAsync(TenantIdentity identity, CancellationToken cancellationToken);
}

