#!/usr/bin/env pwsh
# ヘッドレス View テスト(別レーン・#0042): WPF版 React Testing Library。
# アプリ(Prism)を起動せず・画面に出さず、xUnit ランナー内で個々の View をマウントして
# XAML バインド・CanExecute の UI 反映・双方向書き戻し・master-detail の結線を検証する高速レーン。
#
# ui-smoke との役割分担:
#   - view-tests(これ): 速い(秒)。画面ごとのバインド/操作の結線を細かく裏取り。画面をいじったら まず これ。
#   - ui-smoke        : 遅い(数十秒)。実 Prism 起動 + region/navigation + PNG 目視。起動と見た目の最終確認。
#
# WPF + Windows が要るので inner の check.ps1 には入れない(check-all 側で回す)。$PSScriptRoot 起点。

$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent

Write-Host '=== client: headless View tests ==='
Push-Location (Join-Path $root 'client')
dotnet test BillingClient.ViewTests
$code = $LASTEXITCODE
Pop-Location

if ($code -ne 0) { Write-Host 'VIEW-TESTS: FAILED'; exit $code }
Write-Host 'VIEW-TESTS: OK'
exit 0
