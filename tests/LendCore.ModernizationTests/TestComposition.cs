using LendCore.Application;
using LendCore.Extensions;
using LendCore.Infrastructure;

namespace LendCore.ModernizationTests;

internal static class TestComposition
{
    public static (EmbeddedTenantConfigurationRepository Repository, DeterministicDrawdownPipeline Pipeline) Create()
    {
        var registry = ApprovedExtensions.CreateRegistry();
        var repository = new EmbeddedTenantConfigurationRepository(registry);
        return (repository, new DeterministicDrawdownPipeline(repository, registry));
    }
}

