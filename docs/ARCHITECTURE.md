# Architecture

## Architectural intent

LendCore is a modular monolith for the prototype. Clean dependency direction protects a deterministic financial core, while hexagonal ports isolate persistence, identity, configuration, and integrations. Tenant variation is expressed through validated metadata and allowlisted policies.

## Runtime flow

1. The API derives tenant identity from the authenticated development principal.
2. The Application layer resolves one immutable, versioned `TenantConfigurationSnapshot`.
3. The API returns form metadata from that snapshot. The same Angular component renders the fields.
4. Submission uses the same configuration version, or receives an explicit stale-configuration conflict.
5. Common validation and the approved custom-field validator run.
6. The selected pricing strategy returns a fully explained fee result.
7. The selected approval policy produces approval requirements.
8. The integration route is recorded; posting later creates an outbox message in the same transaction.
9. Audit data records tenant, configuration version, extension identifiers, decisions, and explanations.

## Bank A and Bank B proof

Bank A metadata includes required text field `deskCode`; its pricing selects a 10% tenant discount, its approval policy requires two approvals for the canonical scenario, and its route is simulated Kafka.

Bank B metadata does not contain `deskCode`. It includes required enum field `riskCategory`; its pricing, risk-based approval policy, and simulated IBM MQ route are resolved from the Bank B snapshot. No Angular component, endpoint shape, or domain type changes when switching tenants.

## Project boundaries

| Project | Owns | Must not own |
| --- | --- | --- |
| Domain | Money, drawdown invariants, deterministic value objects | Tenants, configuration loading, UI, persistence, messaging |
| Application | Use cases, ports, processing pipeline, result contracts | EF entities, broker clients, HTTP concerns |
| Extensions | Approved pricing, approval, and validation implementations | Arbitrary plugin loading, persistence |
| Infrastructure | EF Core, PostgreSQL, identity adapter, configuration repository, outbox/adapters | Business policy decisions |
| API | Authentication boundary, HTTP mapping, Problem Details | Business calculations |
| Legacy | Illustrative hard-coded baseline | References from Domain or Extensions |

## Parity Lab

The lab calls a legacy evaluator and modern evaluator through separate Application-owned ports, using one canonical request. Each result is normalized into `EvaluationOutcome`: accepted/rejected status, validation codes, base fee, adjustments, final fee, approval count/type, and integration route. The comparer reports field-level differences and declares parity only when all supported fields match.

The legacy processor remains isolated behind an anti-corruption layer. Matching implementation structure is neither expected nor desired.

## Tenant isolation

- Tenant identity comes from authenticated claims, not a request header selected by the browser.
- Every tenant-owned persistence key includes `TenantId`; query filters are defense in depth, not the only control.
- Application commands carry an internally constructed tenant context.
- Cache keys, logs, metrics, idempotency keys, and outbox records are tenant-scoped.
- Shared SaaS and dedicated deployment stamps use the same versioned product image.

## Configuration safety

- Configuration is schema-validated, versioned, activated atomically, and immutable once referenced by a transaction.
- Strategy values are registry identifiers, not type names or scripts.
- Startup/activation validation rejects missing implementations, duplicate fields, unsafe types, inconsistent routes, and unsupported schema versions.
- An in-flight transaction retains its applied configuration version.

## Financial correctness

- Money uses `decimal` plus ISO currency; cross-currency arithmetic is forbidden without an explicit FX policy.
- Fee components retain calculation explanations and rounding metadata.
- Rounding occurs at defined boundaries using a declared midpoint rule.
- Approval requirements are produced from the evaluated outcome and cannot be reduced by the client.
- Posting is idempotent and conditioned on satisfied approvals.

## Evolution

Extract a service only when deployment cadence, scaling, resilience, data ownership, and team ownership justify the operational cost. Likely future candidates are integration dispatch and long-running workflow orchestration; the financial evaluation core stays cohesive.

