#!/usr/bin/env pwsh
# UI スモーク(別レーン): デスクトップ依存のため check.ps1 には入れない。
# WPF シェルを実起動 → Prism の region に View が載った状態を PNG に焼いて自動終了する。
# 人手で GUI を見なくても、PNG とプロセスの exit code で起動健全性を裏取りできる。
# $PSScriptRoot 起点なので、どのカレントディレクトリから呼んでも動く。

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
$png = Join-Path $artifacts 'shell-smoke.png'
if (Test-Path $png) { Remove-Item $png -Force }

Write-Host '=== client: UI smoke (offscreen render) ==='
$env:BILLING_UI_SMOKE = $png
Push-Location (Join-Path $root 'client')
dotnet run --project BillingClient -c Debug
$code = $LASTEXITCODE
Pop-Location
Remove-Item Env:BILLING_UI_SMOKE -ErrorAction SilentlyContinue

if ($code -ne 0) { Write-Host "UI-SMOKE: FAILED (exit $code)"; exit $code }
if (-not (Test-Path $png)) { Write-Host 'UI-SMOKE: FAILED (no png produced)'; exit 1 }
Write-Host "UI-SMOKE: OK -> $png"
exit 0
