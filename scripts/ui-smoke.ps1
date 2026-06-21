#!/usr/bin/env pwsh
# UI スモーク(別レーン): デスクトップ依存のため check.ps1 には入れない。
# WPF シェルを実起動 → 画面の操作シナリオ(入力→『追加』クリック)を流し込み、操作前後(before/after)を
# PNG に焼いて自動終了する。人手で GUI を触らなくても、PNG と exit code と内蔵 assert で
# 起動＋対話の健全性を裏取りできる。$PSScriptRoot 起点なのでどのカレントからでも動く。
#
# 使い方:
#   pwsh -File scripts/ui-smoke.ps1                       # 登録済み全シナリオを実行
#   pwsh -File scripts/ui-smoke.ps1 -Scenario new-line-item  # 触った画面だけ実行(デグレ確認)

param(
    [string]$Scenario = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
# 前回の PNG を消してから(古い成果物を新しい結果と取り違えない)。
Get-ChildItem -Path $artifacts -Filter '*.png' -ErrorAction SilentlyContinue | Remove-Item -Force

if ($Scenario) { Write-Host "=== client: UI smoke (scenario: $Scenario) ===" }
else { Write-Host '=== client: UI smoke (all scenarios) ===' }

$env:BILLING_UI_SMOKE = $artifacts
$env:BILLING_UI_SMOKE_SCENARIO = $Scenario
Push-Location (Join-Path $root 'client')
dotnet run --project BillingClient -c Debug
$code = $LASTEXITCODE
Pop-Location
Remove-Item Env:BILLING_UI_SMOKE -ErrorAction SilentlyContinue
Remove-Item Env:BILLING_UI_SMOKE_SCENARIO -ErrorAction SilentlyContinue

if ($code -ne 0) { Write-Host "UI-SMOKE: FAILED (exit $code)"; exit $code }

$pngs = Get-ChildItem -Path $artifacts -Filter '*-after.png' -ErrorAction SilentlyContinue
if (-not $pngs) { Write-Host 'UI-SMOKE: FAILED (no *-after.png produced)'; exit 1 }
Write-Host ('UI-SMOKE: OK -> ' + ($pngs.Name -join ', ') + " (in $artifacts)")
exit 0
