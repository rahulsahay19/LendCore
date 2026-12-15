# Incremental modernization

## Demonstration topology

```text
Legacy WPF client -> Legacy Business -> Legacy Data
                           |
API -> Migration Router -> Legacy Adapter
          |        |             |
          |        +-------- Parity Engine
          |                      |
          +-------------- Modern Application Pipeline
```

The WPF application is an illustrative Windows-only thick client. It deliberately contains customer-specific Bank A and Bank B presentation branches, in-memory customer records, and a direct call to the hard-coded legacy processor. Bank C is unsupported there.

The API never references the desktop or legacy business assembly directly. `LendCore.LegacyAdapter` implements an Application-owned port and translates the stable request into the legacy request shape. This is the anti-corruption boundary.

## Routing modes

- `Legacy`: execute and return only the legacy outcome.
- `Shadow`: return the legacy outcome while also executing modern processing and recording normalized parity.
- `Modern`: execute only the modern pipeline; the legacy processor is not called.

The checked-in policy demonstrates an incremental cutover:

| Tenant | Mode | Meaning |
| --- | --- | --- |
| Bank B | Legacy | Not migrated yet |
| Bank A | Shadow | Modern behavior is observed but legacy remains authoritative |
| Bank C | Modern | New tenant exists only on the modern platform |

Policies live in `configurations/migration-policies/routes.json`. They are embedded and versioned with the deployment so a missing mutable file cannot silently alter routing.

## Safe cutover sequence

1. Freeze legacy behavior with characterization tests.
2. Introduce the adapter without changing legacy behavior.
3. Enable `Shadow` and compare validation, fees, approvals, and routing.
4. Investigate every mismatch; matching totals alone are insufficient.
5. Change the policy to `Modern` only after sustained parity evidence.
6. Retain rollback by changing the versioned policy while the legacy capability remains supported.
7. Retire the legacy route and desktop deployment after operational evidence and obligation review.

The routing endpoint resolves tenant identity from authenticated claims. The browser cannot select another tenant by changing the request body.
