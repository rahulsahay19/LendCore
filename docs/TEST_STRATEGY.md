# Test strategy

## Test pyramid

### Domain unit tests

Cover money/currency rules, facility limits, lifecycle transitions, fee arithmetic, rounding boundaries, approval completion, and idempotent posting. Use table-driven boundary cases and invariant/property tests where useful.

### Extension contract tests

Run every registered strategy and policy against shared fixtures. Assert determinism, stable reason codes, valid output, no hidden I/O, and compatibility with its declared contract version.

### Characterization tests

Phase 1 captures deterministic legacy outcomes for canonical Bank A and Bank B cases, including invalid inputs and threshold boundaries. Golden files are reviewed artifacts, not regenerated automatically during normal tests.

### Differential parity tests

Pass the same canonical input to legacy and modern evaluators, normalize results, and compare:

- accepted/rejected state and validation codes;
- base fee, ordered adjustments, final fee, currency, and rounding;
- approval count, roles, and reasons;
- integration route and contract version.

Do not compare implementation details, trace IDs, timestamps, or database keys.

### API integration tests

Use the real ASP.NET Core host and PostgreSQL container. Verify authentication mapping, tenant isolation, Problem Details, stale configuration, idempotency, approval bypass prevention, transaction/outbox atomicity, and persistence mappings.

### Angular tests

Component tests prove the same drawdown component renders metadata for each tenant. A required transition test starts as Bank A, observes `deskCode`, switches to Bank B, then asserts `deskCode` and its value are removed, `riskCategory` appears, and preview uses the Bank B configuration version.

### End-to-end tests

Cover the interview happy paths, cross-tenant denial, approval gates, Parity Lab, and Bank C activation. Keep this suite small and deterministic.

## Mandatory canonical scenarios

1. Bank A GBP 1,500,000: `deskCode`, GBP 300 base, GBP 270 final, two approvals, simulated Kafka.
2. Bank B same common request: `riskCategory`, standard pricing, risk-based approvals, simulated IBM MQ.
3. Tenant switch: one component and API shape; no stale Bank A field reaches Bank B.
4. Parity Lab: all normalized fields match for each supported golden scenario.
5. Cross-tenant resource lookup: denied without revealing resource existence.

## Quality gates

- `dotnet build LendCore.slnx`
- `dotnet test LendCore.slnx --no-build`
- architecture dependency checks
- tenant configuration schema validation
- Angular lint, unit tests, and production build after Phase 4
- differential parity suite before changes to policies or normalization

Passing tests are evidence for the prototype only; they do not establish production regulatory certification.

