[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$AdminConnectionString
)

$ErrorActionPreference = 'Stop'
$runId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$results = Join-Path $PSScriptRoot "..\TestResults\Runs\$runId"
New-Item -ItemType Directory -Path $results -Force | Out-Null
$env:DIVEMARKETPLACE_TEST_ADMIN_CONNECTION = $AdminConnectionString
try {
    dotnet test (Join-Path $PSScriptRoot 'DiveMarketplace.Tests.csproj') -c Release --no-restore `
        --results-directory $results --logger "trx;LogFileName=results.trx" `
        --collect "XPlat Code Coverage"
    if ($LASTEXITCODE -ne 0) { throw "Tests failed with exit code $LASTEXITCODE. Results: $results" }
    Write-Host "Tests passed. Results: $results"
}
finally {
    Remove-Item Env:DIVEMARKETPLACE_TEST_ADMIN_CONNECTION -ErrorAction SilentlyContinue
}
