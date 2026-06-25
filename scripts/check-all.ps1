#!/usr/bin/env pwsh
# フルチェック・ゲート(#0024): マージ前の包括ゲート。
# inner の高速 check に加えて、UI スモーク(デスクトップ依存)と結合(要 uv)まで順に回す。
# 自走の外側ループはマージ前にこれを緑にする。inner(check.ps1)は速いまま変えない。
#
# 使い分け: 内側ループ=scripts/check.ps1(常時・高速) / マージ前=scripts/check-all.ps1(包括)

$root = Split-Path $PSScriptRoot -Parent
$failed = @()

function Invoke-Lane([string]$name, [string]$script) {
    Write-Host ""
    Write-Host "########## LANE: $name ##########"
    & pwsh -File (Join-Path $root $script)
    if ($LASTEXITCODE -ne 0) { $script:failed += $name }
}

# check は server pytest + client VM + client View テストを内包する(#0043)。
# view-tests を別レーンで重ねると二重実行になるので、ここでは check に任せる。
Invoke-Lane 'check'       'scripts/check.ps1'
Invoke-Lane 'ui-smoke'    'scripts/ui-smoke.ps1'
Invoke-Lane 'integration' 'scripts/integration.ps1'

Write-Host ""
if ($failed.Count -gt 0) {
    Write-Host ("CHECK-ALL: FAILED -> " + ($failed -join ', '))
    exit 1
}
Write-Host 'CHECK-ALL: OK (check[+view-tests] + ui-smoke + integration)'
exit 0
