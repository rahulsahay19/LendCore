# API design

## Contract principles

- Base path: `/api/v1`.
- Tenant context is derived from authentication; it is not a client-selected route parameter.
- Every error uses RFC 9457 Problem Details with stable application error codes.
- Mutation endpoints accept an `Idempotency-Key` header.
- Configuration version is an explicit concurrency input on preview and submission.
- The request/response envelope is identical for every tenant; only metadata and policy outcomes differ.

## Planned endpoints

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `/session` | Current fictional user, tenant, and capabilities |
| GET | `/drawdown-form` | Resolved versioned field metadata and policy display hints |
| POST | `/drawdowns/preview` | Validate and evaluate without persistence |
| POST | `/drawdowns` | Submit using the same request shape as preview |
| GET | `/drawdowns/{id}` | Tenant-scoped transaction details |
| GET | `/approvals` | Tenant-scoped approval queue |
| POST | `/drawdowns/{id}/approvals` | Record an approval decision |
| POST | `/drawdowns/{id}/post` | Idempotently post after approval completion |
| GET | `/configuration` | Sanitized active configuration summary |
| POST | `/parity/evaluations` | Compare legacy and modern normalized outcomes |
| GET | `/audit` | Filtered tenant-scoped audit events |

## Metadata example

```json
{
  "configurationVersion": "bank-b-1",
  "fields": [
    {
      "key": "riskCategory",
      "label": "Risk Category",
      "type": "select",
      "required": true,
      "options": ["Low", "Medium", "High"]
    }
  ]
}
```

Bank A returns `deskCode` instead. The Angular renderer tracks fields by `key`; changing the session invalidates tenant-scoped metadata and form state before fetching the new snapshot.

## Preview request

```json
{
  "facilityId": "FAC-001",
  "amount": { "currency": "GBP", "value": 1500000.00 },
  "configurationVersion": "bank-b-1",
  "customFields": { "riskCategory": "Medium" }
}
```

Unknown fields are rejected. A request using Bank A's `deskCode` while authenticated as Bank B fails validation rather than being silently ignored.

## Parity response

The response contains the legacy outcome, modern outcome, a list of field-level comparisons, and `parityAchieved`. Technical timestamps, generated IDs, and tracing values are excluded from normalization.

