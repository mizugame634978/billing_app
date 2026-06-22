#!/usr/bin/env pwsh
# カバレッジ計測(#0025、別レーン)。品質シグナルとして率を表示するだけ(閾値で落とさない)。
# check.ps1 には入れない(inner は速いまま)。テストが失敗したときだけ非0。

$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent
$failed = $false

Write-Host '=== server coverage (pytest-cov) ==='
Push-Location (Join-Path $root 'server')
uv run pytest --cov=app --cov-report=term-missing -q
if ($LASTEXITCODE -ne 0) { $failed = $true }
Pop-Location

Write-Host ''
Write-Host '=== client coverage (coverlet) ==='
$results = Join-Path $root 'artifacts/coverage'
Remove-Item -Recurse -Force $results -ErrorAction SilentlyContinue
Push-Location (Join-Path $root 'client')
dotnet test BillingClient.Tests --collect:"XPlat Code Coverage" --results-directory $results
if ($LASTEXITCODE -ne 0) { $failed = $true }
Pop-Location

$report = Get-ChildItem -Path $results -Recurse -Filter 'coverage.cobertura.xml' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($report) {
    [xml]$doc = Get-Content $report.FullName
    $rate = [double]$doc.coverage.'line-rate'
    Write-Host ("client (Core) line coverage: {0:P1}" -f $rate)
}
else {
    Write-Host 'client coverage: レポートが見つかりません'
}

Write-Host ''
if ($failed) { Write-Host 'COVERAGE: tests failed'; exit 1 }
Write-Host 'COVERAGE: OK(警告のみ。閾値ゲートではない)'
exit 0
