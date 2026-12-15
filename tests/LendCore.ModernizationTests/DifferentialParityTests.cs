using System.Text.Json;
using LendCore.Application;
using LendCore.Legacy.Business;

namespace LendCore.ModernizationTests;

public sealed class DifferentialParityTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static TheoryData<ParityScenario> GoldenScenarios()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Golden", "legacy-drawdown-scenarios.json");
        var scenarios = JsonSerializer.Deserialize<ParityScenario[]>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidOperationException("Golden parity data could not be read.");

        var data = new TheoryData<ParityScenario>();
        foreach (var scenario in scenarios)
        {
            data.Add(scenario);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GoldenScenarios))]
    public void ModernEvaluation_MatchesLegacyNormalizedOutcome(ParityScenario scenario)
    {
        var legacy = new LegacyDrawdownProcessor().Evaluate(scenario.Request);
        var (_, modernPipeline) = TestComposition.Create();
        var modern = modernPipeline.Evaluate(ToModernRequest(scenario.Request));

        Assert.Equal(legacy.Accepted, modern.Accepted);
        Assert.Equal(legacy.Currency, modern.Currency);
        Assert.Equal(legacy.BaseFee, modern.BaseFee);
        Assert.Equal(legacy.PricingAdjustment, modern.PricingAdjustment);
        Assert.Equal(legacy.FinalFee, modern.FinalFee);
        Assert.Equal(legacy.RequiredApprovals, modern.RequiredApprovals);
        Assert.Equal(legacy.ApprovalPolicy, modern.ApprovalPolicy);
        Assert.Equal(legacy.IntegrationRoute, modern.IntegrationRoute);
        Assert.Equal(
            legacy.Errors.Select(error => (error.Code, error.Field, error.Message)),
            modern.Errors.Select(error => (error.Code, error.Field, error.Message)));
        Assert.Equal(scenario.Expected.Accepted, modern.Accepted);
        Assert.StartsWith(scenario.Request.TenantCode.ToLowerInvariant().Replace('_', '-'), modern.ConfigurationVersion);
    }

    private static ModernDrawdownRequest ToModernRequest(LegacyDrawdownRequest request)
    {
        var fields = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (request.DeskCode is not null)
        {
            fields["deskCode"] = request.DeskCode;
        }

        if (request.RiskCategory is not null)
        {
            fields["riskCategory"] = request.RiskCategory;
        }

        return new(request.TenantCode, request.Amount, request.Currency, fields);
    }
}

public sealed record ParityScenario(
    string Name,
    LegacyDrawdownRequest Request,
    LegacyDrawdownOutcome Expected);

