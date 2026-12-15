# Domain model

## Core concepts

### Facility

An aggregate reference with `FacilityId`, currency, approved limit, available amount, status, and version. The prototype prevents a drawdown amount from exceeding the available amount.

### Drawdown

The transaction aggregate. It contains identifiers, facility reference, `Money Amount`, lifecycle status, submitted custom-field values, applied configuration version, evaluated fee, approval requirements, and posting state.

Proposed lifecycle: `Draft -> Submitted -> PendingApproval -> Approved -> Posted`, with explicit `Rejected` and `Cancelled` terminal paths. Invalid transitions fail inside the aggregate.

### Money

Value object containing an ISO currency code and `decimal` amount. It rejects mismatched-currency arithmetic and delegates rounding to an explicit policy.

### CustomFieldValue

A key plus a typed JSON-compatible value. The Domain does not know tenant field names. The Application layer validates values against resolved metadata before constructing an accepted submission.

### FeeEvaluation

Contains base fee, ordered adjustments, final fee, strategy identifier, rounding rule, and explanation entries. `FinalFee` must equal the explained calculation.

### ApprovalRequirement

Defines role/capability, required count, separation-of-duties constraints, and reason. Approval records are append-only decisions by authorized identities.

### IntegrationInstruction

An Application result naming an approved route and contract version. The Domain never publishes messages directly.

## Application concepts

### TenantContext

An authenticated, server-created value containing tenant and subject identifiers plus authorization capabilities.

### TenantConfigurationSnapshot

An immutable snapshot containing schema version, configuration version, form metadata, and registered identifiers for validators, pricing, approvals, and integration routing.

### EvaluationOutcome

The normalized result used by API preview and Parity Lab: validation results, base fee, adjustments, final fee, approval plan, route, configuration version, and traceable explanations.

## Invariants

- Amount is positive, matches facility currency, and does not exceed availability.
- Required metadata fields are present and type-valid before evaluation.
- Pricing and approval output must be deterministic for the request plus configuration snapshot.
- Final fee cannot be negative unless an explicitly approved future policy permits it.
- Posting requires all approval constraints and is idempotent.
- Tenant-owned identifiers can be resolved only inside the active tenant context.
- The applied configuration version cannot change after submission.

