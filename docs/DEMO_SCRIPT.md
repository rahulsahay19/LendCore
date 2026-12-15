# Demonstration script

Target duration: 12–15 minutes.

1. Run `./scripts/setup.ps1` (or `./scripts/setup.sh`) and show all three healthy services.
2. Show the isolated hard-coded legacy Bank A/Bank B processor and explain why customer forks increase change cost.
3. Open <http://localhost:4200>. As Bank A, show `Desk Code`; preview GBP 1,500,000 and call out GBP 300 base fee, GBP 270 final fee, two approvals, and Kafka (simulated).
4. Switch to Bank B without changing route or component. Show `Desk Code` disappear and `Risk Category` appear; call out standard pricing, risk/amount approval rules, and IBM MQ (simulated).
5. Open Parity Lab and compare every normalized legacy/modern outcome field. Bank C is excluded because it was never added to the legacy processor.
6. Switch to Bank C. Show `Regional Reference`, 5% surcharge, two approvals, and file drop (simulated). Explain that configuration selects existing approved extensions and the domain core did not change.
7. Run `./scripts/demo.ps1`. Show the verified Posted result and one dispatched outbox message.
8. Show configuration version, audit history, approval history, and the tenant-scoped outbox. Mention the automated cross-tenant denial test.
9. Run the backend and frontend tests or show the CI workflow and recorded results in `IMPLEMENTATION_STATUS.md`.
10. Close with prototype limitations: development-only header identity, `EnsureCreated` instead of migrations, and simulated integrations.

The presenter must distinguish a configuration-only tenant onboarding from adding a new extension implementation that would require review and registration.
