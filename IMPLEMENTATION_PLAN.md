# Implementation plan

## Outcome

Deliver a small, reproducible vertical slice that proves tenant-specific lending behavior without tenant-specific product forks. The critical demonstration is a single Angular component and stable API/domain core whose resolved metadata and policies change when the development identity changes.

## Phase 0 — foundation (complete)

- Verify .NET, Node, npm, Docker, and Angular compatibility.
- Establish solution projects and dependency rules.
- Record assumptions, domain model, extension contracts, API design, test strategy, and demo sequence.
- Define the Bank A/Bank B acceptance scenarios and the Parity Lab comparison contract.
- Stop before implementing business features.

Exit criteria: the solution restores/builds, architecture tests pass, project dependencies are acyclic, and the documents agree on stable-core boundaries.

## Phase 1 — legacy baseline (complete)

- Implement a deliberately hard-coded legacy processor for Bank A and Bank B.
- Produce deterministic normalized outcomes for canonical scenarios.
- Add characterization tests and golden datasets.

Exit criteria: repeatable legacy outcomes cover validation, fee, approvals, and integration routing.

Implemented baseline rules:

- Both banks use a GBP fee rate of 0.02%, rounded to two decimals away from zero.
- Bank A requires `deskCode`, applies a 10% fee discount, requires two approvals at GBP 1,000,000 and above, and routes to simulated Kafka.
- Bank B requires `riskCategory`, uses standard pricing, applies risk/amount approval thresholds, and routes to simulated IBM MQ.
- Six reviewed golden scenarios plus focused boundary tests freeze this observable behavior for Phase 2 differential testing.

## Phase 2 — modern core and extensions (complete)

- Implement money, drawdown, validation, pricing, approval, and routing abstractions.
- Add validated tenant configuration, an allowlisted registry, and a deterministic evaluation pipeline.
- Implement Bank A and Bank B policies outside the domain core.
- Add differential tests against the Phase 1 golden outcomes.

Exit criteria: modern outcomes match supported legacy scenarios and the domain contains no tenant branches.

Implemented design:

- Tenant-neutral domain inputs and normalized evaluation outcomes.
- Application-owned extension contracts, approved registry, configuration validation, and deterministic pipeline.
- Generic metadata validation, percentage pricing, configured approval rules, and configured integration routing.
- Embedded, versioned Bank A and Bank B configurations plus the Bank C onboarding configuration activated in Phase 5.
- Differential tests against all six Phase 1 golden scenarios and a source-level guard against customer names in the modern core.

## Phase 3 — API and persistence (complete)

- Add PostgreSQL persistence, development identity, facilities, submissions, approvals, posting, audit, idempotency, and a transactional outbox.
- Keep one versioned HTTP contract for every tenant.
- Enforce server-side tenant isolation.

Exit criteria: tenant isolation and approval/posting invariants pass integration tests using real PostgreSQL.

Implemented backend slice:

- Claims-derived development identities and role policies for maker, approver, and poster actions.
- Tenant-scoped facilities, drawdown preview/submission, approvals, posting, audit, and outbox APIs.
- PostgreSQL EF Core persistence with unique idempotency and approval constraints plus optimistic concurrency tokens.
- Transactional facility deduction, posting state, audit event, and outbox creation.
- Simulated Kafka, IBM MQ, and file-drop adapters dispatched only from committed outbox rows.
- Seven real-PostgreSQL integration tests covering authentication, metadata, idempotency, cross-tenant denial, duplicate approvals, approval gates, concurrent posting, audit, and outbox delivery.

## Phase 4 — Angular application (complete)

- Create the shared workspace and metadata-driven drawdown form.
- Add tenant switching, approvals, customization view, Parity Lab, and audit trail.
- Verify the Bank A `deskCode` to Bank B `riskCategory` transition without component replacement.

Exit criteria: Angular build/tests pass and the mandatory UI scenarios work end to end.

Implemented frontend slice:

- Angular 22 standalone application with signals, reactive forms, and lazy-loaded feature routes.
- Shared enterprise workspace for dashboard, drawdown, approvals, customization, Parity Lab, and audit.
- Reusable metadata form that replaces Bank A `deskCode` with Bank B `riskCategory` without tenant-specific component branches.
- API-backed facility, configuration, pricing, submission, approval, audit, and parity views using development identities.
- Focused component coverage for the tenant metadata transition.

## Phase 5 — reproducibility and demonstration (complete)

- Add Docker Compose, seed data, Bank C configuration, CI, setup commands, and the final demo script.
- Add Bank C through configuration plus already-approved extensions, without changing the core.

Exit criteria: a clean checkout can run the documented demo and mandatory automated checks.

Implemented demonstration slice:

- Health-checked Docker Compose stack for PostgreSQL 17, ASP.NET Core, and Nginx-hosted Angular.
- Deterministic facilities and fictional development identities for all three tenants.
- Active Bank C onboarding through existing approved extensions only.
- PowerShell and Bash setup/demo scripts plus a GitHub Actions verification workflow.
- Verified frontend reverse proxy and full Bank C submission, approval, posting, audit/outbox, and simulated dispatch path.

## Phase 6 — legacy thick client and incremental migration (complete)

- Add an illustrative Windows WPF client with visible customer-specific UI branches.
- Separate the legacy business processor and legacy data access from the modern backend.
- Place legacy invocation behind an Application-owned anti-corruption port.
- Add versioned `Legacy`, `Shadow`, and `Modern` routing policies.
- Compare normalized outcomes in shadow mode before cutover.

Exit criteria: the desktop application builds and renders, all characterization/parity tests remain green, routing modes are independently tested, and the containerized API demonstrates each mode using claims-derived tenant identity.

Implemented migration slice:

- WPF legacy desktop with hard-coded Bank A Desk Code and Bank B Risk Category screens and no Bank C support.
- Dedicated legacy business/data assemblies plus a modernization-owned legacy adapter.
- Reusable parity engine and policy-driven migration router.
- Bank B on `Legacy`, Bank A on `Shadow` with achieved parity, and Bank C on `Modern`.
- Authenticated migration API and documentation for staged cutover and rollback.

## Optional future work

Add enhanced observability, persisted shadow-result telemetry, background outbox dispatch, production federation, versioned database migrations, and deployment examples after the mandatory demonstration remains stable.

## Decision gates

- Do not add microservices until an independently deployable boundary has measured scaling or ownership pressure.
- Do not accept an extension that bypasses financial invariants or tenant authorization.
- Do not declare parity from matching totals alone; compare every normalized field and rule outcome.
- Do not retain a historical customization without evidence of use, obligation, or business value.

