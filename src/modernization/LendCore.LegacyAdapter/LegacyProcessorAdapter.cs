using LendCore.Application;
using LendCore.Legacy.Business;

namespace LendCore.LegacyAdapter;

/// <summary>Anti-corruption adapter translating stable application contracts to legacy request shapes.</summary>
public sealed class LegacyProcessorAdapter : ILegacyParityEvaluator
{
    private readonly LegacyDrawdownProcessor _processor = new();

    public ParityOutcome Evaluate(ParityRequest request)
    {
        request.CustomFields.TryGetValue("deskCode", out var deskCode);
        request.CustomFields.TryGetValue("riskCategory", out var riskCategory);
        var outcome = _processor.Evaluate(new(request.TenantCode, request.Amount, request.Currency, deskCode, riskCategory));
        return new(outcome.Accepted, outcome.Errors.Select(error => new ParityError(error.Code, error.Field, error.Message)).ToArray(), outcome.Currency, outcome.BaseFee, outcome.PricingAdjustment, outcome.FinalFee, outcome.RequiredApprovals, outcome.ApprovalPolicy, outcome.IntegrationRoute);
    }
}

public sealed class AssemblyMarker;
