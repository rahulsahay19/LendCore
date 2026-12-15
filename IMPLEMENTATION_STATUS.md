# Implementation status

Last updated: 2026-12-15

## Current phase

Phase 6 — Legacy thick client and incremental migration complete

## Completed

- Created the .NET 10 solution and initial backend/test project boundaries.
- Recorded persistent architectural instructions in `AGENTS.md`.
- Documented architecture, assumptions, domain model, extension contracts, API design, test strategy, and the interview demo sequence.
- Defined the Bank A/Bank B field transition and Parity Lab as explicit acceptance criteria.
- Verified the local toolchain: .NET SDK 10.0.401, Node.js 24.21.0, npm 11.19.0, and Docker 29.8.1.
- Confirmed Node.js 24 compatibility and pinned Angular 22 locally without requiring a global CLI.
- Implemented an intentionally hard-coded legacy drawdown processor for Bank A and Bank B only.
- Added deterministic fee calculation, tenant-specific field validation, approval thresholds, and simulated integration routing.
- Added six reviewed golden scenarios covering canonical success and custom-field rejection outcomes.
- Added focused tests for Bank A's inclusive GBP 1,000,000 approval threshold, Bank B high-risk approval behavior, and tenant-specific field separation.
- Implemented tenant-neutral domain input, validation, pricing, approval, routing, and normalized outcome types.
- Implemented application-owned extension contracts, an allowlisted registry, versioned configuration validation, and a deterministic evaluation pipeline.
- Implemented generic approved extensions for metadata validation, percentage pricing, configured approval rules, and configured integration routing.
- Added active Bank A and Bank B configurations and an inactive Bank C draft configuration, then activated Bank C during Phase 5 onboarding.
- Added automated differential tests proving modern/legacy parity across all six reviewed golden scenarios.
- Added tests proving Bank A/Bank B metadata separation, Bank C configuration-only onboarding, rejection of unapproved extension identifiers, and absence of customer-specific names in modern core source.
- Implemented ASP.NET Core endpoints for session, facilities, form metadata, preview, submission, retrieval, approvals, posting, audit, outbox inspection, and simulated dispatch.
- Implemented claims-derived tenant identity and role authorization using fictional development identities; the browser cannot select a tenant identifier independently.
- Implemented PostgreSQL EF Core persistence for facilities, drawdowns, approvals, audit events, and transactional outbox messages.
- Enforced facility availability/currency invariants, configuration-version preservation, submission idempotency, duplicate-approval prevention, approval completion before posting, and optimistic concurrent-posting protection.
- Implemented simulated Kafka, IBM MQ, and file-drop adapters behind committed outbox messages.
- Added seven API integration tests against a real PostgreSQL 17 container, including cross-tenant denial and concurrent posting.
- Added an Angular 22 standalone application with signals, reactive forms, lazy-loaded feature routes, and a responsive institutional-banking workspace.
- Added dashboard, drawdown, approvals, tenant customization, Parity Lab, and audit views backed by the ASP.NET Core APIs.
- Added a reusable metadata-driven form; switching from Bank A to Bank B replaces `deskCode` with `riskCategory` while retaining the same component and HTTP contracts.
- Added backend list, resolved-configuration, and legacy-modern parity endpoints needed by the shared frontend rather than introducing frontend mock data.
- Added a focused Angular behavior test for the Bank A/Bank B field transition.
- Added a health-checked Docker Compose stack for PostgreSQL 17, the ASP.NET Core API, and the Nginx-hosted Angular application.
- Added deterministic Bank C identity, facility, metadata, pricing, approval, and simulated file-drop configuration without changing the modern domain core.
- Added Windows PowerShell and Bash setup/demo scripts and a GitHub Actions CI workflow.
- Added a real-PostgreSQL integration test for the complete Bank C workflow.
- Added a Windows WPF legacy client with intentionally hard-coded Bank A/Bank B field branches, direct legacy business invocation, and in-memory legacy customer data.
- Split legacy business and data from the modern backend and added a modernization-owned anti-corruption adapter.
- Added a normalized parity engine and versioned migration router with `Legacy`, `Shadow`, and `Modern` modes.
- Configured Bank B as Legacy, Bank A as Shadow with legacy authoritative, and Bank C as Modern-only.
- Added authenticated migration policy/evaluation endpoints and four automated routing tests, including real API/PostgreSQL coverage.

## Verification

- `dotnet build LendCore.slnx --no-restore -m:1 -v minimal` — passed with 0 warnings and 0 errors.
- `dotnet test tests/LendCore.ArchitectureTests/LendCore.ArchitectureTests.csproj --no-build --no-restore -m:1 -v minimal` — passed: 1 total, 1 passed, 0 failed, 0 skipped.
- The sandboxed test host stalled during discovery; the identical test command completed outside the sandbox in 584 ms. This is an execution-environment limitation, not an application test failure.
- Phase 1 `dotnet build LendCore.slnx --no-restore -m:1 -v minimal` — passed with 0 warnings and 0 errors.
- Phase 1 `dotnet test LendCore.slnx --no-build --no-restore -m:1 -v minimal` — passed: 11 total, 11 passed, 0 failed, 0 skipped across architecture and characterization suites.
- Phase 2 `dotnet build LendCore.slnx --no-restore -m:1 -v minimal` — passed with 0 warnings and 0 errors.
- Phase 2 `dotnet test LendCore.slnx --no-build --no-restore -m:1 -v minimal` — passed: 21 total, 21 passed, 0 failed, 0 skipped across architecture, legacy characterization, and modernization suites.
- Phase 3 `dotnet build LendCore.slnx --no-restore -m:1 -v minimal` — passed with 0 warnings and 0 errors.
- Phase 3 `dotnet test LendCore.slnx --no-build --no-restore -m:1 -v minimal` — passed: 28 total, 28 passed, 0 failed, 0 skipped. Seven tests used PostgreSQL 17; the remaining 21 covered architecture, legacy characterization, and modernization parity.
- Phase 4 `npm run build` — passed; production bundle generated with six lazy feature chunks.
- Phase 4 `npm test -- --watch=false` — passed: 3 total, 3 passed, 0 failed across the application shell and metadata transition suites.
- Phase 4 `dotnet build LendCore.slnx --no-restore` — passed with 0 warnings and 0 errors after adding frontend-support endpoints.
- Phase 5 `docker compose config --quiet` — passed.
- Phase 5 `docker compose up --build --detach --wait` — passed after correcting the Nginx probe to use `127.0.0.1`; PostgreSQL, API, and web reported healthy.
- Phase 5 `dotnet build LendCore.slnx --no-restore -m:1 -p:UseSharedCompilation=false` — passed with 0 warnings and 0 errors.
- Phase 5 `dotnet test LendCore.slnx --no-build --no-restore -m:1` — passed: 29 total, 29 passed, 0 failed, 0 skipped. Eight tests used PostgreSQL 17.
- Phase 5 `npm test -- --watch=false` — passed: 3 total, 3 passed, 0 failed.
- Phase 5 `npm run build` — passed and also passed inside the frontend Docker image build.
- Phase 5 Bank C live demo — passed: `regionalReference`, GBP 315 final fee, 2 approvals, Posted, and 1 simulated file-drop dispatch.
- Frontend/proxy smoke test — HTTP 200, rendered LendCore shell, `bank-c-v1`, and `regionalReference` returned through Nginx.
- Phase 6 solution build — passed, including `net10.0-windows` WPF output. Restore emitted NU1900 vulnerability-feed warnings because sandbox network access to NuGet was unavailable; compilation produced no code errors.
- Clean WPF rebuild after visual inspection — passed with 0 warnings and 0 errors.
- Phase 6 `dotnet test LendCore.slnx --no-build --no-restore -m:1` — passed: 33 total, 33 passed, 0 failed, 0 skipped. Nine tests used PostgreSQL 17.
- WPF visual launch check — passed; the Bank A thick-client workspace rendered with Desk Code, facility data, calculation action, legacy characteristics, and redistribution warning.
- Container rebuild — passed; PostgreSQL, API, and web reported healthy.
- Live migration checks — Bank A `Shadow`/Legacy authoritative/GBP 270/parity true; Bank B `Legacy`/GBP 300; Bank C `Modern`/GBP 315.
- Added Swagger UI and OpenAPI generation with a global `X-Development-Identity` authorization field; verified the interactive page, migration endpoints, schemas, and generated API definition in the rebuilt healthy container.

## Not implemented

- No production deployment capability.
- Bank C is intentionally absent from the legacy processor.
- Authentication is a development-only header scheme, not production federation.
- Database schema creation currently uses EF Core `EnsureCreated`; versioned migrations are a production gap.
- Integration adapters are simulated and perform no external network delivery.

## Next phase

Optional hardening: persist shadow comparisons for operational analysis, add production federation and versioned migrations, replace simulated integrations, and automate legacy-route retirement evidence.

