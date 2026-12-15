using LendCore.Domain;

namespace LendCore.Application;

public sealed record FieldDefinition(
    string Key,
    string Label,
    string Kind,
    bool Required,
    string[] Options,
    string ValidatorId,
    string RequiredCode,
    string InvalidCode,
    string RequiredMessage,
    string InvalidMessage);

public sealed record PricingConfiguration(
    string StrategyId,
    decimal FeeRate,
    decimal AdjustmentRate);

public sealed record ApprovalRule(
    int RequiredApprovals,
    decimal? MinimumAmount,
    string? FieldKey,
    string[] FieldValues);

public sealed record ApprovalConfiguration(
    string PolicyId,
    string PolicyName,
    int DefaultApprovals,
    ApprovalRule[] Rules);

public sealed record IntegrationConfiguration(
    string ResolverId,
    string Route);

public sealed record TenantConfiguration(
    string TenantCode,
    string Version,
    bool Active,
    string Currency,
    FieldDefinition[] Fields,
    PricingConfiguration Pricing,
    ApprovalConfiguration Approval,
    IntegrationConfiguration Integration);

public sealed record ModernDrawdownRequest(
    string TenantCode,
    decimal Amount,
    string Currency,
    IReadOnlyDictionary<string, string?> CustomFields);

public interface ITenantConfigurationRepository
{
    IReadOnlyList<TenantConfiguration> GetAll();
    TenantConfiguration GetRequired(string tenantCode, bool includeInactive = false);
}

public interface ICustomFieldValidator
{
    string Id { get; }
    ValidationFailure? Validate(FieldDefinition definition, string? value);
}

public interface IPricingStrategy
{
    string Id { get; }
    PricingResult Calculate(DrawdownInput input, PricingConfiguration configuration);
}

public interface IApprovalPolicy
{
    string Id { get; }
    ApprovalResult Determine(DrawdownInput input, ApprovalConfiguration configuration);
}

public interface IIntegrationRouteResolver
{
    string Id { get; }
    string Resolve(IntegrationConfiguration configuration);
}

public sealed class ApprovedExtensionRegistry
{
    private readonly IReadOnlyDictionary<string, ICustomFieldValidator> _validators;
    private readonly IReadOnlyDictionary<string, IPricingStrategy> _pricingStrategies;
    private readonly IReadOnlyDictionary<string, IApprovalPolicy> _approvalPolicies;
    private readonly IReadOnlyDictionary<string, IIntegrationRouteResolver> _routeResolvers;

    public ApprovedExtensionRegistry(
        IEnumerable<ICustomFieldValidator> validators,
        IEnumerable<IPricingStrategy> pricingStrategies,
        IEnumerable<IApprovalPolicy> approvalPolicies,
        IEnumerable<IIntegrationRouteResolver> routeResolvers)
    {
        _validators = BuildRegistry(validators, extension => extension.Id, "field validator");
        _pricingStrategies = BuildRegistry(pricingStrategies, extension => extension.Id, "pricing strategy");
        _approvalPolicies = BuildRegistry(approvalPolicies, extension => extension.Id, "approval policy");
        _routeResolvers = BuildRegistry(routeResolvers, extension => extension.Id, "integration resolver");
    }

    public ICustomFieldValidator Validator(string id) => Resolve(_validators, id, "field validator");
    public IPricingStrategy Pricing(string id) => Resolve(_pricingStrategies, id, "pricing strategy");
    public IApprovalPolicy Approval(string id) => Resolve(_approvalPolicies, id, "approval policy");
    public IIntegrationRouteResolver Route(string id) => Resolve(_routeResolvers, id, "integration resolver");

    private static IReadOnlyDictionary<string, T> BuildRegistry<T>(
        IEnumerable<T> extensions,
        Func<T, string> idSelector,
        string category)
    {
        var registry = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var extension in extensions)
        {
            var id = idSelector(extension);
            if (!registry.TryAdd(id, extension))
            {
                throw new InvalidOperationException($"Duplicate approved {category} identifier '{id}'.");
            }
        }

        return registry;
    }

    private static T Resolve<T>(IReadOnlyDictionary<string, T> registry, string id, string category) =>
        registry.TryGetValue(id, out var extension)
            ? extension
            : throw new InvalidOperationException($"Configuration selected unapproved {category} '{id}'.");
}

public sealed class TenantConfigurationValidator(ApprovedExtensionRegistry registry)
{
    public void Validate(IReadOnlyList<TenantConfiguration> configurations)
    {
        var tenants = new HashSet<string>(StringComparer.Ordinal);
        foreach (var configuration in configurations)
        {
            if (!tenants.Add(configuration.TenantCode))
            {
                throw new InvalidOperationException($"Duplicate tenant configuration '{configuration.TenantCode}'.");
            }

            if (string.IsNullOrWhiteSpace(configuration.Version))
            {
                throw new InvalidOperationException($"Tenant '{configuration.TenantCode}' has no configuration version.");
            }

            var fieldKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in configuration.Fields)
            {
                if (!fieldKeys.Add(field.Key))
                {
                    throw new InvalidOperationException(
                        $"Tenant '{configuration.TenantCode}' has duplicate field '{field.Key}'.");
                }

                registry.Validator(field.ValidatorId);
            }

            registry.Pricing(configuration.Pricing.StrategyId);
            registry.Approval(configuration.Approval.PolicyId);
            registry.Route(configuration.Integration.ResolverId);
        }
    }
}

public sealed class DeterministicDrawdownPipeline(
    ITenantConfigurationRepository configurations,
    ApprovedExtensionRegistry registry)
{
    public ModernEvaluationOutcome Evaluate(ModernDrawdownRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var configuration = configurations.GetRequired(request.TenantCode);
        var errors = ValidateCommon(request, configuration);

        foreach (var field in configuration.Fields)
        {
            request.CustomFields.TryGetValue(field.Key, out var value);
            var failure = registry.Validator(field.ValidatorId).Validate(field, value);
            if (failure is not null)
            {
                errors.Add(failure);
            }
        }

        foreach (var suppliedKey in request.CustomFields.Keys)
        {
            if (!configuration.Fields.Any(field => field.Key == suppliedKey))
            {
                errors.Add(new(
                    "field.unexpected",
                    suppliedKey,
                    $"Field '{suppliedKey}' is not defined by configuration '{configuration.Version}'."));
            }
        }

        if (errors.Count > 0)
        {
            return Rejected(request.Currency, configuration.Version, errors);
        }

        var input = new DrawdownInput(request.Amount, request.Currency, request.CustomFields);
        var pricing = registry.Pricing(configuration.Pricing.StrategyId)
            .Calculate(input, configuration.Pricing);
        var approval = registry.Approval(configuration.Approval.PolicyId)
            .Determine(input, configuration.Approval);
        var route = registry.Route(configuration.Integration.ResolverId)
            .Resolve(configuration.Integration);

        return new(
            Accepted: true,
            Errors: Array.Empty<ValidationFailure>(),
            Currency: request.Currency,
            BaseFee: pricing.BaseFee,
            PricingAdjustment: pricing.Adjustment,
            FinalFee: pricing.FinalFee,
            RequiredApprovals: approval.RequiredApprovals,
            ApprovalPolicy: approval.PolicyName,
            IntegrationRoute: route,
            ConfigurationVersion: configuration.Version);
    }

    private static List<ValidationFailure> ValidateCommon(
        ModernDrawdownRequest request,
        TenantConfiguration configuration)
    {
        var errors = new List<ValidationFailure>();
        if (request.Amount <= 0m)
        {
            errors.Add(new("amount.positive", "amount", "Drawdown amount must be greater than zero."));
        }

        if (!string.Equals(request.Currency, configuration.Currency, StringComparison.Ordinal))
        {
            errors.Add(new(
                "currency.unsupported",
                "currency",
                $"The illustrative modern scenario supports {configuration.Currency} only."));
        }

        return errors;
    }

    private static ModernEvaluationOutcome Rejected(
        string currency,
        string configurationVersion,
        IReadOnlyList<ValidationFailure> errors) =>
        new(
            Accepted: false,
            Errors: errors.ToArray(),
            Currency: currency,
            BaseFee: null,
            PricingAdjustment: null,
            FinalFee: null,
            RequiredApprovals: null,
            ApprovalPolicy: null,
            IntegrationRoute: null,
            ConfigurationVersion: configurationVersion);
}

