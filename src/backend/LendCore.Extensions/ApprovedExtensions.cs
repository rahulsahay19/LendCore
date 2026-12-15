using LendCore.Application;
using LendCore.Domain;

namespace LendCore.Extensions;

public sealed class MetadataFieldValidator : ICustomFieldValidator
{
    public const string ExtensionId = "field.metadata-v1";
    public string Id => ExtensionId;

    public ValidationFailure? Validate(FieldDefinition definition, string? value)
    {
        if (definition.Required && string.IsNullOrWhiteSpace(value))
        {
            return new(definition.RequiredCode, definition.Key, definition.RequiredMessage);
        }

        if (!string.IsNullOrWhiteSpace(value)
            && definition.Options.Length > 0
            && !definition.Options.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            return new(definition.InvalidCode, definition.Key, definition.InvalidMessage);
        }

        return null;
    }
}

public sealed class PercentagePricingStrategy : IPricingStrategy
{
    public const string ExtensionId = "pricing.percentage-v1";
    public string Id => ExtensionId;

    public PricingResult Calculate(DrawdownInput input, PricingConfiguration configuration)
    {
        var baseFee = decimal.Round(
            input.Amount * configuration.FeeRate,
            2,
            MidpointRounding.AwayFromZero);
        var adjustment = decimal.Round(
            baseFee * configuration.AdjustmentRate,
            2,
            MidpointRounding.AwayFromZero);

        return new(baseFee, adjustment, baseFee + adjustment);
    }
}

public sealed class ConfiguredRulesApprovalPolicy : IApprovalPolicy
{
    public const string ExtensionId = "approval.configured-rules-v1";
    public string Id => ExtensionId;

    public ApprovalResult Determine(DrawdownInput input, ApprovalConfiguration configuration)
    {
        foreach (var rule in configuration.Rules)
        {
            var amountMatches = rule.MinimumAmount is not null && input.Amount >= rule.MinimumAmount;
            var fieldMatches = rule.FieldKey is not null
                && input.CustomFields.TryGetValue(rule.FieldKey, out var value)
                && value is not null
                && rule.FieldValues.Contains(value, StringComparer.OrdinalIgnoreCase);

            if (amountMatches || fieldMatches)
            {
                return new(rule.RequiredApprovals, configuration.PolicyName);
            }
        }

        return new(configuration.DefaultApprovals, configuration.PolicyName);
    }
}

public sealed class ConfiguredIntegrationRouteResolver : IIntegrationRouteResolver
{
    public const string ExtensionId = "integration.configured-v1";
    public string Id => ExtensionId;

    public string Resolve(IntegrationConfiguration configuration) => configuration.Route;
}

public static class ApprovedExtensions
{
    public static ApprovedExtensionRegistry CreateRegistry() =>
        new(
            validators: [new MetadataFieldValidator()],
            pricingStrategies: [new PercentagePricingStrategy()],
            approvalPolicies: [new ConfiguredRulesApprovalPolicy()],
            routeResolvers: [new ConfiguredIntegrationRouteResolver()]);
}

