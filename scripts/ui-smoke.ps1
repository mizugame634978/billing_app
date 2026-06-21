#!/usr/bin/env pwsh
# UI スモーク(別レーン): デスクトップ依存のため check.ps1 には入れない。
# WPF シェルを実起動 → Prism の region に View が載った状態で操作シナリオ(入力→『追加』クリック)を
# 流し込み、操作前後(before/after)を PNG に焼いて自動終了する。
# 人手で GUI を触らなくても、PNG と exit code と内蔵 assert で起動＋対話の健全性を裏取りできる。
# $PSScriptRoot 起点なので、どのカレントディレクトリから呼んでも動く。

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
$after = Join-Path $artifacts 'shell-after.png'
$before = Join-Path $artifacts 'shell-before.png'
foreach ($p in @($after, $before)) { if (Test-Path $p) { Remove-Item $p -Force } }

Write-Host '=== client: UI smoke (offscreen render + interaction) ==='
$env:BILLING_UI_SMOKE = $after
Push-Location (Join-Path $root 'client')
dotnet run --project BillingClient -c Debug
$code = $LASTEXITCODE
Pop-Location
Remove-Item Env:BILLING_UI_SMOKE -ErrorAction SilentlyContinue

if ($code -ne 0) { Write-Host "UI-SMOKE: FAILED (exit $code)"; exit $code }
foreach ($p in @($before, $after)) {
    if (-not (Test-Path $p)) { Write-Host "UI-SMOKE: FAILED (no png: $p)"; exit 1 }
}
Write-Host "UI-SMOKE: OK -> $before , $after"
exit 0
