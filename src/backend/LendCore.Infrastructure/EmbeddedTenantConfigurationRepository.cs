using System.Reflection;
using System.Text.Json;
using LendCore.Application;

namespace LendCore.Infrastructure;

public sealed class EmbeddedTenantConfigurationRepository : ITenantConfigurationRepository
{
    private const string ResourceName = "LendCore.Infrastructure.Configurations.tenants.json";
    private readonly IReadOnlyList<TenantConfiguration> _configurations;

    public EmbeddedTenantConfigurationRepository(ApprovedExtensionRegistry registry)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded tenant configuration '{ResourceName}' was not found.");

        _configurations = JsonSerializer.Deserialize<TenantConfiguration[]>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Tenant configuration could not be deserialized.");

        new TenantConfigurationValidator(registry).Validate(_configurations);
    }

    public IReadOnlyList<TenantConfiguration> GetAll() => _configurations;

    public TenantConfiguration GetRequired(string tenantCode, bool includeInactive = false)
    {
        var configuration = _configurations.SingleOrDefault(candidate =>
            string.Equals(candidate.TenantCode, tenantCode, StringComparison.Ordinal));

        if (configuration is null)
        {
            throw new KeyNotFoundException($"Tenant configuration '{tenantCode}' was not found.");
        }

        if (!configuration.Active && !includeInactive)
        {
            throw new InvalidOperationException(
                $"Tenant configuration '{tenantCode}' version '{configuration.Version}' is inactive.");
        }

        return configuration;
    }
}

