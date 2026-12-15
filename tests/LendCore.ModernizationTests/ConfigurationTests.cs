using LendCore.Application;

namespace LendCore.ModernizationTests;

public sealed class ConfigurationTests
{
    [Fact]
    public void BankAAndBankB_UseDifferentMetadataWithTheSameContract()
    {
        var (repository, _) = TestComposition.Create();

        var bankA = repository.GetRequired("BANK_A");
        var bankB = repository.GetRequired("BANK_B");

        Assert.Equal("deskCode", Assert.Single(bankA.Fields).Key);
        Assert.Equal("riskCategory", Assert.Single(bankB.Fields).Key);
        Assert.DoesNotContain(bankB.Fields, field => field.Key == "deskCode");
        Assert.Equal(bankA.Pricing.StrategyId, bankB.Pricing.StrategyId);
        Assert.Equal(bankA.Approval.PolicyId, bankB.Approval.PolicyId);
        Assert.Equal(bankA.Integration.ResolverId, bankB.Integration.ResolverId);
    }

    [Fact]
    public void BankC_IsOnboardedThroughApprovedConfigurationOnly()
    {
        var (repository, pipeline) = TestComposition.Create();
        var bankC = repository.GetRequired("BANK_C");

        Assert.True(bankC.Active);
        Assert.Equal("regionalReference", Assert.Single(bankC.Fields).Key);
        var result = pipeline.Evaluate(new(
            "BANK_C",
            1_500_000m,
            "GBP",
            new Dictionary<string, string?> { ["regionalReference"] = "EMEA-42" }));

        Assert.True(result.Accepted);
        Assert.Equal(315m, result.FinalFee);
        Assert.Equal(2, result.RequiredApprovals);
        Assert.Equal("File drop (simulated)", result.IntegrationRoute);
    }

    [Fact]
    public void Registry_RejectsAnUnapprovedExtensionIdentifier()
    {
        var registry = LendCore.Extensions.ApprovedExtensions.CreateRegistry();

        var configuration = new TenantConfiguration(
            "TEST",
            "test-v1",
            true,
            "GBP",
            [],
            new("pricing.arbitrary-code", 0.0002m, 0m),
            new("approval.configured-rules-v1", "Test", 1, []),
            new("integration.configured-v1", "Test (simulated)"));

        var error = Assert.Throws<InvalidOperationException>(() =>
            new TenantConfigurationValidator(registry).Validate([configuration]));

        Assert.Contains("unapproved pricing strategy", error.Message);
    }
}

