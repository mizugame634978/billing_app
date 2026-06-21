#!/usr/bin/env pwsh
# クライアント↔実サーバ 結合スモーク(別レーン、#0021)。check.ps1 には入れない。
# BillingClient.IntegrationTests が FastAPI を一時ポート・一時 DB で起動し、HttpBillingApi を
# 実 HTTP で叩く。前提: uv が PATH にあること(サーバ依存は uv が解決する)。

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

Write-Host '=== client <-> server integration ==='
Push-Location (Join-Path $root 'client')
dotnet test BillingClient.IntegrationTests
$code = $LASTEXITCODE
Pop-Location

if ($code -ne 0) { Write-Host "INTEGRATION: FAILED (exit $code)"; exit $code }
Write-Host 'INTEGRATION: OK'
exit 0
