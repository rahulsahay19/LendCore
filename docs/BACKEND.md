# Phase 3 backend

## Scope

The backend is an illustrative financial-services prototype. It uses fictional tenants and development identities. Kafka, IBM MQ, and file-drop adapters are simulated.

## Packages

- .NET 10 and ASP.NET Core 10.
- Npgsql Entity Framework Core provider 10.0.4.
- Entity Framework Core design package 10.0.15, aligned with the provider's resolved EF Core dependency.
- ASP.NET Core MVC testing 10.0.12.

## Local PostgreSQL

The default API connection expects PostgreSQL on `localhost:5432` with database, user, and password `lendcore`. Schema creation uses `EnsureCreated` for this prototype; production should use reviewed migrations.

The integration suite uses a dedicated PostgreSQL 17 container on port 55432:

```powershell
docker run -d --name lendcore-phase3-postgres `
  -e POSTGRES_USER=lendcore `
  -e POSTGRES_PASSWORD=lendcore `
  -e POSTGRES_DB=lendcore_tests `
  -p 55432:5432 postgres:17-alpine

dotnet test tests/LendCore.Api.IntegrationTests/LendCore.Api.IntegrationTests.csproj -m:1
```

## Development identities

Pass one fictional identity in the `X-Development-Identity` header:

| Tenant | Maker | Approvers | Poster |
| --- | --- | --- | --- |
| Bank A | `bank-a-maker` | `bank-a-approver-1`, `bank-a-approver-2` | `bank-a-poster` |
| Bank B | `bank-b-maker` | `bank-b-approver-1`, `bank-b-approver-2`, `bank-b-approver-3` | `bank-b-poster` |

The server derives `tenant_code`, subject, and roles from authenticated claims. API request bodies do not accept a tenant selector.

## Important protections

- Every facility, drawdown, approval, audit, and outbox query includes the claims-derived tenant.
- Submission requires `Idempotency-Key` and has a database uniqueness constraint per tenant.
- Configuration version is evaluated and stored at submission; stale versions are rejected.
- The same subject cannot approve the same drawdown twice.
- Posting requires all approvals and sufficient facility availability.
- Facility deduction, posted status, audit, and outbox creation commit in one transaction.
- Optimistic concurrency and unique outbox constraints make concurrent posting idempotent.
- Integration dispatch processes only committed tenant-scoped outbox rows through approved simulated adapters.

