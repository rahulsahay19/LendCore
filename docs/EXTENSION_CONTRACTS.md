# Extension contracts

## Principles

Extensions are compiled, reviewed implementations registered by stable identifiers. Tenant configuration may select an identifier but cannot load assemblies, run scripts, or name arbitrary types. Contracts accept tenant-neutral inputs and return explainable results.

## Planned contracts

```csharp
public interface ICustomFieldValidator
{
    string Id { get; }
    ValidationResult Validate(FieldDefinition definition, JsonElement value);
}

public interface IPricingStrategy
{
    string Id { get; }
    FeeEvaluation Calculate(PricingContext context);
}

public interface IApprovalPolicy
{
    string Id { get; }
    ApprovalPlan Determine(ApprovalContext context);
}

public interface IIntegrationRouteResolver
{
    string Id { get; }
    IntegrationInstruction Resolve(IntegrationContext context);
}
```

The Phase 2 implementation follows these contract boundaries. Concrete method shapes additionally receive typed configuration records so one approved implementation can serve multiple tenants without customer branches.

## Registry

`IExtensionRegistry` resolves a contract by category, stable identifier, and supported contract version. Registration is explicit at composition-root startup. Duplicate identifiers fail startup. Configuration activation fails when an identifier is absent or incompatible.

Implemented identifiers:

| Category | Bank A | Bank B | Bank C |
| --- | --- | --- | --- |
| Pricing | `pricing.percentage-v1` | `pricing.percentage-v1` | `pricing.percentage-v1` |
| Approval | `approval.configured-rules-v1` | `approval.configured-rules-v1` | `approval.configured-rules-v1` |
| Integration | `integration.configured-v1` | `integration.configured-v1` | `integration.configured-v1` |

## Guardrails

- Extensions cannot access `DbContext`, authenticated claims, or broker clients.
- Inputs are immutable and contain only necessary business facts.
- Outputs are validated by the Application layer before use.
- Time and randomness enter through explicit deterministic abstractions when required.
- Every decision returns stable reason codes and human-readable explanations.
- Extension compatibility tests run against contract fixtures and tenant configurations.

## Configuration-only versus code changes

Adding a field using an approved type, changing thresholds, or selecting an existing strategy is configuration-only. A new calculation algorithm or field type requires a reviewed extension implementation, tests, registry entry, and product deployment. Neither path changes the domain core or creates a tenant fork.

