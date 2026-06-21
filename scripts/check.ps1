#!/usr/bin/env pwsh
# 自走ハーネスの統一オラクル: ヘッドレスで決定的・高速なテストだけを1コマンドで実行し、失敗で非0を返す。
# UIテスト(WPF Window の Show() 依存)や重い統合テストはここに入れない(無人ループだと不安定になるため)。
# $PSScriptRoot 起点なので、どのカレントディレクトリから呼んでも動く。

$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent
$failed = $false

Write-Host '=== server: pytest ==='
Push-Location (Join-Path $root 'server')
uv run pytest -q
if ($LASTEXITCODE -ne 0) { $failed = $true }
Pop-Location

Write-Host '=== client: ViewModel tests ==='
Push-Location (Join-Path $root 'client')
dotnet test BillingClient.Tests
if ($LASTEXITCODE -ne 0) { $failed = $true }
Pop-Location

if ($failed) {
    Write-Host 'CHECK: FAILED'
    exit 1
}
Write-Host 'CHECK: OK'
exit 0
