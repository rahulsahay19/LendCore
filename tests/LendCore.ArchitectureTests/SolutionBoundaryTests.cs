namespace LendCore.ArchitectureTests;

public sealed class SolutionBoundaryTests
{
    [Fact]
    public void PhaseZeroScaffold_LoadsExpectedAssemblies()
    {
        var expectedAssemblies = new[]
        {
            typeof(LendCore.Domain.AssemblyMarker).Assembly,
            typeof(LendCore.Application.AssemblyMarker).Assembly,
            typeof(LendCore.Infrastructure.AssemblyMarker).Assembly,
            typeof(LendCore.Extensions.AssemblyMarker).Assembly,
            typeof(LendCore.Legacy.Business.AssemblyMarker).Assembly,
            typeof(LendCore.LegacyAdapter.AssemblyMarker).Assembly,
            typeof(LendCore.MigrationRouter.AssemblyMarker).Assembly,
            typeof(LendCore.ParityEngine.AssemblyMarker).Assembly
        };

        Assert.All(expectedAssemblies, assembly => Assert.StartsWith("LendCore.", assembly.GetName().Name));
    }
}

