$ErrorActionPreference = 'Stop'
$api = if ($env:LENDCORE_API_URL) { $env:LENDCORE_API_URL } else { 'http://localhost:8080/api/v1' }
$headers = @{ 'X-Development-Identity' = 'bank-c-maker' }

$facility = (Invoke-RestMethod "$api/facilities" -Headers $headers)[0]
$metadata = Invoke-RestMethod "$api/drawdown-form" -Headers $headers
$body = @{
    facilityId = $facility.id
    amount = 1500000
    currency = 'GBP'
    customFields = @{ regionalReference = 'EMEA-42' }
    configurationVersion = $metadata.configurationVersion
} | ConvertTo-Json -Depth 4

$preview = Invoke-RestMethod "$api/drawdowns/preview" -Method Post -Headers $headers -ContentType 'application/json' -Body $body
if ($preview.finalFee -ne 315 -or $preview.requiredApprovals -ne 2 -or $preview.integrationRoute -ne 'File drop (simulated)') {
    throw 'Bank C preview did not match the configured outcome.'
}

$headers['Idempotency-Key'] = "bank-c-demo-$([guid]::NewGuid().ToString('N'))"
$drawdown = Invoke-RestMethod "$api/drawdowns" -Method Post -Headers $headers -ContentType 'application/json' -Body $body
for ($index = 1; $index -le 2; $index++) {
    Invoke-RestMethod "$api/drawdowns/$($drawdown.id)/approvals" -Method Post -Headers @{ 'X-Development-Identity' = "bank-c-approver-$index" } -ContentType 'application/json' -Body '{}' | Out-Null
}
$posted = Invoke-RestMethod "$api/drawdowns/$($drawdown.id)/post" -Method Post -Headers @{ 'X-Development-Identity' = 'bank-c-poster' } -ContentType 'application/json' -Body '{}'
$dispatch = Invoke-RestMethod "$api/outbox/dispatch" -Method Post -Headers @{ 'X-Development-Identity' = 'bank-c-poster' } -ContentType 'application/json' -Body '{}'

[pscustomobject]@{
    tenant = 'BANK_C'
    field = $metadata.fields[0].key
    finalFee = $preview.finalFee
    approvals = $preview.requiredApprovals
    integration = $preview.integrationRoute
    status = $posted.status
    dispatched = $dispatch.dispatched
} | Format-List
