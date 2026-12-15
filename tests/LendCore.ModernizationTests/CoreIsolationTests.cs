namespace LendCore.ModernizationTests;

public sealed class CoreIsolationTests
{
    [Fact]
    public void ModernCoreSource_HasNoCustomerSpecificBranchesOrNames()
    {
        var root = FindRepositoryRoot();
        var protectedDirectories = new[]
        {
            Path.Combine(root, "src", "backend", "LendCore.Domain"),
            Path.Combine(root, "src", "backend", "LendCore.Application"),
            Path.Combine(root, "src", "backend", "LendCore.Extensions")
        };

        var forbidden = new[] { "BANK_A", "BANK_B", "BANK_C", "Bank A", "Bank B", "Bank C" };
        foreach (var file in protectedDirectories.SelectMany(directory =>
                     Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)))
        {
            var source = File.ReadAllText(file);
            Assert.All(forbidden, value => Assert.DoesNotContain(value, source, StringComparison.Ordinal));
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LendCore.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Could not locate the LendCore repository root.");
    }
}

