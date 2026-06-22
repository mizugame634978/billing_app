#!/usr/bin/env pwsh
# 外側ループの issue-picker(#0026)。次に着手すべき issue を1件選ぶ。
# 条件: status: open かつ「## テスト内容」見出しを持つ(受け入れテスト必須ルール。autonomy-harness §4.5)。
# 最小番号を返す。該当が無ければ「なし」。受け入れテスト未定義の open issue・done issue は返さない。

$root = Split-Path $PSScriptRoot -Parent
$issuesDir = Join-Path $root 'issues'

$candidates =
    Get-ChildItem $issuesDir -Filter '*.md' |
    Where-Object { $_.Name -match '^\d{4}-' } |   # NNNN-*.md のみ(_TEMPLATE 等は除外)
    Sort-Object Name

foreach ($f in $candidates) {
    $content = Get-Content $f.FullName -Raw
    $isOpen = $content -match '(?m)^- status:\s*open\s*$'
    $hasTest = $content -match '(?m)^#{2,}\s*.*テスト内容'
    if ($isOpen -and $hasTest) {
        $title = ((Get-Content $f.FullName -TotalCount 1) -replace '^#\s*', '').Trim()
        Write-Host "NEXT: $($f.Name)"
        Write-Host "  $title"
        exit 0
    }
}

Write-Host 'NEXT: なし(受け入れテスト付きの open issue はありません)'
exit 0
