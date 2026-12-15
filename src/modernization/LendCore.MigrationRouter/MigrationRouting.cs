using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using LendCore.Application;
using LendCore.ParityEngine;

namespace LendCore.MigrationRouter;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MigrationMode { Legacy, Shadow, Modern }
public sealed record MigrationPolicy(string TenantCode, MigrationMode Mode, string Version);
public sealed record MigrationEvaluation(MigrationPolicy Policy, string AuthoritativeProcessor, ParityOutcome Outcome, ParityComparison? ShadowComparison);

public sealed class MigrationPolicyRepository
{
    private readonly IReadOnlyList<MigrationPolicy> _policies;
    public MigrationPolicyRepository()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LendCore.MigrationRouter.Configurations.migration-policies.json") ?? throw new InvalidOperationException("Migration policy resource not found.");
        _policies = JsonSerializer.Deserialize<MigrationPolicy[]>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } }) ?? throw new InvalidOperationException("Migration policies could not be read.");
    }
    public IReadOnlyList<MigrationPolicy> GetAll() => _policies;
    public MigrationPolicy GetRequired(string tenantCode) => _policies.SingleOrDefault(item => item.TenantCode == tenantCode) ?? throw new KeyNotFoundException($"Migration policy for '{tenantCode}' was not found.");
}

public sealed class DrawdownMigrationRouter(MigrationPolicyRepository policies, ILegacyParityEvaluator legacy, DeterministicDrawdownPipeline modern, OutcomeParityEngine parity)
{
    public MigrationEvaluation Evaluate(ParityRequest request)
    {
        var policy = policies.GetRequired(request.TenantCode);
        var modernOutcome = Normalize(modern.Evaluate(new(request.TenantCode, request.Amount, request.Currency, request.CustomFields)));
        if (policy.Mode == MigrationMode.Modern) return new(policy, "Modern", modernOutcome, null);
        var legacyOutcome = legacy.Evaluate(request);
        if (policy.Mode == MigrationMode.Legacy) return new(policy, "Legacy", legacyOutcome, null);
        return new(policy, "Legacy", legacyOutcome, parity.Compare(legacyOutcome, modernOutcome));
    }

    private static ParityOutcome Normalize(LendCore.Domain.ModernEvaluationOutcome outcome) => new(outcome.Accepted, outcome.Errors.Select(error => new ParityError(error.Code, error.Field, error.Message)).ToArray(), outcome.Currency, outcome.BaseFee, outcome.PricingAdjustment, outcome.FinalFee, outcome.RequiredApprovals, outcome.ApprovalPolicy, outcome.IntegrationRoute);
}

public sealed class AssemblyMarker;
