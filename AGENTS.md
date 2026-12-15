# LendCore project instructions

## Mission

Build an interview-ready modernization prototype demonstrating one product with tenant-specific behavior and no customer-specific forks. All names, transactions, policies, and financial data are fictional and illustrative.

## Non-negotiable architecture rules

- Keep `LendCore.Domain` deterministic, tenant-neutral, and free of Bank A, Bank B, or Bank C branches.
- Resolve tenant behavior before entering the domain processing pipeline through validated, versioned configuration and approved extension identifiers.
- Keep one Angular drawdown component and one stable API contract. Render tenant fields from metadata.
- When the active tenant changes from Bank A to Bank B, remove `deskCode` and add `riskCategory` automatically. Pricing, approval, and integration selections must change from the same resolved tenant snapshot.
- Treat configuration as data, not arbitrary executable code. Only implementations registered in the approved extension registry may be selected.
- Store and audit the applied tenant and configuration version for every evaluation and submission.
- Keep legacy behavior isolated behind an anti-corruption boundary. Do not reference it from the modern domain.
- Compare normalized business outcomes in the Parity Lab. Behavioral parity is required; source-code parity is not.
- Use `decimal` for money and rates. Make rounding rules explicit and test boundary values.
- Enforce tenant identity server-side. Never trust a tenant identifier supplied only by the browser.
- Simulated Kafka, IBM MQ, and file-drop integrations must be labeled as simulated.

## Dependency direction

`Api -> Application -> Domain`

`Infrastructure -> Application + Domain`

`Extensions -> Application + Domain`

`Legacy` is isolated and may be called only through an Application-owned parity port.

The Domain project must not reference ASP.NET Core, EF Core, messaging clients, tenant configuration files, or the Legacy project.

## Working practices

- Implement one phase at a time and update `IMPLEMENTATION_STATUS.md` with actual evidence.
- Build and test the affected projects after each phase. Never report an unexecuted check as passing.
- Prefer clear vertical slices over speculative frameworks.
- Record material decisions as ADRs before introducing a competing architectural pattern.
- Keep the mandatory demo working before adding optional infrastructure.

