using LendCore.Application;
using LendCore.LegacyAdapter;
using LendCore.MigrationRouter;
using LendCore.ParityEngine;

namespace LendCore.ModernizationTests;

public sealed class MigrationRouterTests
{
    [Fact]
    public void BankA_ShadowMode_ReturnsLegacyAndRecordsParity()
    {
        var router = CreateRouter();
        var result = router.Evaluate(new("BANK_A", 1_500_000m, "GBP", new Dictionary<string, string?> { ["deskCode"] = "LONDON-CORP" }));

        Assert.Equal(MigrationMode.Shadow, result.Policy.Mode);
        Assert.Equal("Legacy", result.AuthoritativeProcessor);
        Assert.True(result.ShadowComparison!.Achieved);
        Assert.Equal(270m, result.Outcome.FinalFee);
    }

    [Fact]
    public void BankB_LegacyMode_UsesLegacyWithoutShadowExecution()
    {
        var result = CreateRouter().Evaluate(new("BANK_B", 1_500_000m, "GBP", new Dictionary<string, string?> { ["riskCategory"] = "Medium" }));

        Assert.Equal(MigrationMode.Legacy, result.Policy.Mode);
        Assert.Equal("Legacy", result.AuthoritativeProcessor);
        Assert.Null(result.ShadowComparison);
    }

    [Fact]
    public void BankC_ModernMode_NeverCallsUnsupportedLegacyProcessor()
    {
        var result = CreateRouter().Evaluate(new("BANK_C", 1_500_000m, "GBP", new Dictionary<string, string?> { ["regionalReference"] = "EMEA-42" }));

        Assert.Equal(MigrationMode.Modern, result.Policy.Mode);
        Assert.Equal("Modern", result.AuthoritativeProcessor);
        Assert.Equal(315m, result.Outcome.FinalFee);
        Assert.Null(result.ShadowComparison);
    }

    private static DrawdownMigrationRouter CreateRouter()
    {
        var (_, pipeline) = TestComposition.Create();
        return new(new MigrationPolicyRepository(), new LegacyProcessorAdapter(), pipeline, new OutcomeParityEngine());
    }
}
