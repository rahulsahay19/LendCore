# Architectural assumptions

All assumptions require validation before production use.

## Prototype scope

- The lending model is intentionally narrow: one facility, one drawdown currency, configurable fields, fees, approvals, and posting route.
- Customer and bank names are fictional labels.
- Kafka, IBM MQ, and file-drop behavior will be simulated locally.
- Development identities will support the demo; production federation is outside the prototype.
- PostgreSQL is the prototype store, not a claim that every legacy database must be replaced.

## Tenant and configuration

- A user has one active tenant context per request.
- Configuration activation is administrative and outside the transaction API.
- Configuration versions are immutable after activation.
- Bank A and Bank B can be represented by the same metadata schema and approved extension contracts.
- Bank C onboarding uses an existing field type and approved extensions; a genuinely new algorithm would require a reviewed implementation and deployment, but no core change.

## Financial behavior

- The canonical Bank A amount is GBP 1,500,000, base fee GBP 300, final fee GBP 270, and two approvals.
- Bank B uses standard pricing. Low risk requires one approval below GBP 1,000,000; Medium risk or an amount from GBP 1,000,000 requires two; High risk or an amount from GBP 2,000,000 requires three. These illustrative rules are frozen by Phase 1 golden data.
- Currency precision, rounding mode, limits, and cut-off behavior are fictional until explicitly encoded and tested.

## Operations

- Docker Desktop is available for local PostgreSQL in Phase 3.
- Production RTO, RPO, throughput, retention, and residency requirements are unknown.
- Shared and dedicated deployments must use the same artifact, with environment and tenant configuration supplied separately.

## Open questions

- Should an in-flight draft continue on its original configuration version or require user revalidation after activation?
- What audit retention and evidence format would a real regulated customer require?
- Which authentication provider should a production reference architecture assume?

