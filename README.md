# LendCore

LendCore is an interview-ready institutional-lending modernization prototype. One Angular application, stable ASP.NET Core API, and tenant-neutral domain core support Bank A, Bank B, and Bank C through validated versioned configuration and an allowlisted extension registry.

All banks, users, transactions, and integration routes are fictional. Kafka, IBM MQ, and file-drop delivery are explicitly simulated.

## What this repository demonstrates

- A deliberately hard-coded Windows thick client for Bank A and Bank B.
- A stable authenticated API façade that lets desktop and web clients coexist.
- Legacy, shadow, and modern routing for controlled incremental cutover.
- Differential testing of normalized legacy and modern outcomes.
- A metadata-driven Angular UI with no tenant-specific component branches.
- Configuration-only Bank C onboarding without changing the domain core.
- Maker-checker approval, posting, audit, idempotency, and transactional outbox flows.

## Architecture and runtime flow

```mermaid
flowchart LR
    Desktop[Legacy WPF desktop] -->|Stable HTTP contract| API[ASP.NET Core API]
    Web[Angular workspace] -->|Stable HTTP contract| API
    Swagger[Swagger UI] --> API

    API --> Auth[Authenticated tenant context]
    Auth --> Router[Migration router]
    Router -->|Legacy| Adapter[Anti-corruption adapter]
    Router -->|Shadow| Adapter
    Router -->|Shadow / Modern| Pipeline[Modern application pipeline]
    Adapter --> Legacy[Hard-coded legacy processor]
    Adapter --> Parity[Parity engine]
    Pipeline --> Parity

    Pipeline --> Config[Versioned tenant configuration]
    Pipeline --> Domain[Tenant-neutral domain core]
    Pipeline --> Database[(PostgreSQL)]
    Database --> Outbox[Transactional outbox]
    Outbox --> Routes[Kafka / IBM MQ / file drop\nall simulated]
```

Tenant identity is resolved from authenticated claims. The router selects the migration mode, while the same API contracts and modern domain remain stable. In shadow mode, the legacy result stays authoritative and the modern result is compared without changing the user-visible outcome.

## Incremental modernization journey

| Stage | Demonstration evidence |
| --- | --- |
| 1. Legacy thick client | Hard-coded Bank A and Bank B presentation and policy branches |
| 2. API façade | Versioned REST endpoints and interactive Swagger documentation |
| 3. Behavioral parity | Legacy and modern outcomes compared field by field |
| 4. Incremental migration | `Legacy` → `Shadow` → `Modern` routing by policy |
| 5. Desktop and Angular coexistence | Both clients consume the same API contracts |
| 6. Customization modernization | Metadata-driven fields, pricing, approvals, and integrations |
| 7. Bank C onboarding | Modern-only tenant added through independent configuration |
| 8. Transaction lifecycle | Maker-checker, posting, audit, idempotency, and outbox |
| 9. Production readiness | Security checks, automated tests, health checks, CI, and Docker |

![Nine-stage modernization journey](docs/images/modernization-journey.png)

## Legacy thick-client demonstration

On Windows, launch the intentionally hard-coded WPF client:

```text
dotnet run --project src/legacy/LendCore.Legacy.Desktop
```

It shows separate Bank A and Bank B field branches, customer-specific desktop data, and the redistribution cost of policy changes. Bank C is intentionally unsupported. The modern API places this processor behind an anti-corruption adapter and supports `Legacy`, `Shadow`, and `Modern` routing modes from versioned policy. See [incremental modernization](docs/INCREMENTAL_MODERNIZATION.md).

![Legacy Windows thick client](docs/images/legacy-desktop.png)

## Run the complete application

Prerequisite: Docker Desktop with Docker Compose.

Windows PowerShell:

```powershell
./scripts/setup.ps1
```

Bash:

```bash
./scripts/setup.sh
```

Open <http://localhost:4200>. The API is available at <http://localhost:8080>; PostgreSQL is published on port `55432`. All three services have health checks and Compose waits for readiness.

Interactive API documentation is available at <http://localhost:8080/swagger>. Select **Authorize** and enter a fictional `X-Development-Identity`, such as `bank-b-maker`, before using **Try it out**.

![Swagger API documentation](docs/images/swagger-api.png)

To stop the application while preserving data, run `docker compose down`. To remove the deterministic demo database as well, run `docker compose down --volumes`.

## Run the Bank C demonstration

After startup, Windows users can execute `./scripts/demo.ps1`. Bash users need `curl` and `jq` and can execute `./scripts/demo.sh`.

The script resolves Bank C metadata, previews GBP 1,500,000, verifies a GBP 315 final fee, submits the drawdown, records two distinct approvals, posts it, and dispatches the simulated file-drop event.

Bank C was added without changing the modern domain or introducing a customer branch. Its configuration selects the already-approved metadata validator, percentage pricing strategy, configured approval policy, and integration resolver. Bank C remains intentionally absent from the legacy processor.

## Tenant behavior

| Tenant | Metadata field | Pricing | Approvals | Route |
| --- | --- | --- | --- | --- |
| Bank A | Desk Code | 10% fee discount | 2 at GBP 1m+ | Kafka (simulated) |
| Bank B | Risk Category | Standard fee | Amount/risk rules | IBM MQ (simulated) |
| Bank C | Regional Reference | 5% fee surcharge | 2 | File drop (simulated) |

Switching tenants changes these values without replacing the Angular component, API contract, or domain core.

### Angular workspace

The same drawdown component renders `Desk Code`, `Risk Category`, or `Regional Reference` from versioned metadata. Pricing, approval policy, and integration routing are returned by the same backend evaluation contract.

![Angular Bank C drawdown and deterministic evaluation](docs/images/angular-drawdown.png)

### Parity Lab

Bank A and Bank B compare normalized legacy and modern outcomes across validation, base fee, final fee, approvals, and integration routing. Bank C correctly has no legacy baseline because it is a modern-only tenant.

![Bank C modern-only result in the Parity Lab](docs/images/parity-bank-c.png)

## Demo walkthrough

1. Start the stack and show the legacy desktop Bank A/Bank B branches.
2. Open Swagger, authorize as `bank-b-maker`, and execute a versioned evaluation endpoint.
3. In Angular, switch from Bank A to Bank B and show `Desk Code` change to `Risk Category` without changing the page or API.
4. In Parity Lab, verify Bank A and Bank B legacy/modern parity.
5. Show the routing policy: Bank B is `Legacy`, Bank A is `Shadow`, and Bank C is `Modern`.
6. Switch to Bank C, enter `EMEA-001`, preview GBP 2,000,000, and verify GBP 400 base fee, GBP 20 surcharge, GBP 420 final fee, two approvals, and simulated file-drop routing.
7. Submit the drawdown, complete two distinct checker approvals, post it, and inspect the audit and outbox records.
8. Finish with Docker health, authentication/cross-tenant denial, automated tests, and CI evidence.

For the full presenter script, see [docs/DEMO_SCRIPT.md](docs/DEMO_SCRIPT.md).

## Local verification

With the Compose PostgreSQL service running:

```text
dotnet build LendCore.slnx --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test LendCore.slnx --no-build --no-restore -m:1
cd src/frontend/lendcore-web
npm test -- --watch=false
npm run build
```

CI runs the equivalent backend and frontend checks with PostgreSQL 17. See [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md) for recorded results and [docs/DEMO_SCRIPT.md](docs/DEMO_SCRIPT.md) for the presentation flow.

## Structure

- `src/backend/LendCore.Domain` — deterministic tenant-neutral financial model.
- `src/backend/LendCore.Application` — use cases, ports, pipeline, and extension contracts.
- `src/backend/LendCore.Extensions` — approved generic strategies and policies.
- `src/backend/LendCore.Infrastructure` — PostgreSQL, configuration, outbox, and simulated adapters.
- `src/legacy` — WPF thick client plus hard-coded legacy business and data assemblies.
- `src/modernization` — legacy adapter, migration router, and normalized parity engine.
- `src/backend/LendCore.Api` — stable authenticated HTTP boundary.
- `src/frontend/lendcore-web` — Angular 22 standalone metadata-driven workspace.
- `tests` — architecture, characterization, differential, and PostgreSQL integration tests.
