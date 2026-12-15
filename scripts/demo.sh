#!/usr/bin/env bash
set -euo pipefail
api="${LENDCORE_API_URL:-http://localhost:8080/api/v1}"
identity='X-Development-Identity: bank-c-maker'
facility_id="$(curl -fsS -H "$identity" "$api/facilities" | jq -r '.[0].id')"
version="$(curl -fsS -H "$identity" "$api/drawdown-form" | jq -r '.configurationVersion')"
body="$(jq -nc --arg facility "$facility_id" --arg version "$version" '{facilityId:$facility,amount:1500000,currency:"GBP",customFields:{regionalReference:"EMEA-42"},configurationVersion:$version}')"
preview="$(curl -fsS -H "$identity" -H 'Content-Type: application/json' -d "$body" "$api/drawdowns/preview")"
jq -e '.finalFee == 315 and .requiredApprovals == 2 and .integrationRoute == "File drop (simulated)"' <<<"$preview" >/dev/null
idempotency_key="bank-c-demo-$(date +%s)-$$"
drawdown_id="$(curl -fsS -H "$identity" -H "Idempotency-Key: $idempotency_key" -H 'Content-Type: application/json' -d "$body" "$api/drawdowns" | jq -r '.id')"
for index in 1 2; do curl -fsS -H "X-Development-Identity: bank-c-approver-$index" -H 'Content-Type: application/json' -d '{}' "$api/drawdowns/$drawdown_id/approvals" >/dev/null; done
curl -fsS -H 'X-Development-Identity: bank-c-poster' -H 'Content-Type: application/json' -d '{}' "$api/drawdowns/$drawdown_id/post" >/dev/null
curl -fsS -H 'X-Development-Identity: bank-c-poster' -H 'Content-Type: application/json' -d '{}' "$api/outbox/dispatch" | jq .
printf 'Bank C workflow completed for %s\n' "$drawdown_id"
