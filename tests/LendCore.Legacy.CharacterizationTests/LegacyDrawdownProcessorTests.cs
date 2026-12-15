using System.Text.Json;
using LendCore.Legacy.Business;

namespace LendCore.Legacy.CharacterizationTests;

public sealed class LegacyDrawdownProcessorTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly LegacyDrawdownProcessor _processor = new();

    public static TheoryData<GoldenScenario> GoldenScenarios()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Golden", "legacy-drawdown-scenarios.json");
        var json = File.ReadAllText(path);
        var scenarios = JsonSerializer.Deserialize<GoldenScenario[]>(json, JsonOptions)
            ?? throw new InvalidOperationException("Golden scenario data could not be read.");

        var data = new TheoryData<GoldenScenario>();
        foreach (var scenario in scenarios)
        {
            data.Add(scenario);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(GoldenScenarios))]
    public void Evaluate_MatchesReviewedGoldenOutcome(GoldenScenario scenario)
    {
        var actual = _processor.Evaluate(scenario.Request);

        Assert.Equal(scenario.Expected.Accepted, actual.Accepted);
        Assert.Equal(scenario.Expected.Currency, actual.Currency);
        Assert.Equal(scenario.Expected.BaseFee, actual.BaseFee);
        Assert.Equal(scenario.Expected.PricingAdjustment, actual.PricingAdjustment);
        Assert.Equal(scenario.Expected.FinalFee, actual.FinalFee);
        Assert.Equal(scenario.Expected.RequiredApprovals, actual.RequiredApprovals);
        Assert.Equal(scenario.Expected.ApprovalPolicy, actual.ApprovalPolicy);
        Assert.Equal(scenario.Expected.IntegrationRoute, actual.IntegrationRoute);
        Assert.Equal(scenario.Expected.Errors, actual.Errors);
    }

    [Fact]
    public void BankA_ApprovalThreshold_IsInclusiveAtOneMillion()
    {
        var below = _processor.Evaluate(new(
            LegacyDrawdownProcessor.BankA, 999_999.99m, "GBP", DeskCode: "LONDON-CORP"));
        var atThreshold = _processor.Evaluate(new(
            LegacyDrawdownProcessor.BankA, 1_000_000m, "GBP", DeskCode: "LONDON-CORP"));

        Assert.Equal(1, below.RequiredApprovals);
        Assert.Equal(2, atThreshold.RequiredApprovals);
    }

    [Fact]
    public void BankB_HighRisk_RequiresThreeApprovalsRegardlessOfAmount()
    {
        var result = _processor.Evaluate(new(
            LegacyDrawdownProcessor.BankB, 10_000m, "GBP", RiskCategory: "High"));

        Assert.True(result.Accepted);
        Assert.Equal(3, result.RequiredApprovals);
    }

    [Fact]
    public void BankA_DoesNotAcceptRiskCategoryInsteadOfDeskCode()
    {
        var result = _processor.Evaluate(new(
            LegacyDrawdownProcessor.BankA, 1_500_000m, "GBP", RiskCategory: "Low"));

        Assert.False(result.Accepted);
        Assert.Contains(result.Errors, error => error.Code == "desk_code.required");
    }

    [Fact]
    public void BankB_DoesNotAcceptDeskCodeInsteadOfRiskCategory()
    {
        var result = _processor.Evaluate(new(
            LegacyDrawdownProcessor.BankB, 1_500_000m, "GBP", DeskCode: "LONDON-CORP"));

        Assert.False(result.Accepted);
        Assert.Contains(result.Errors, error => error.Code == "risk_category.required");
    }
}

