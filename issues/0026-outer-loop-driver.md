# #0026 外側ループの自動駆動(issue-picker + 運用 + ガードレール)

- status: done
- created: 2026-06-22
- v0.2 テーマ: 自走ハーネスの深化
- 依存: #0024(マージ前ゲート check-all)

## 目的 / 背景
「issue を1つ片付け→検証→マージ→次」を `/loop` で連続実行できるようにする足場を作る。暴走を防ぐ
ガードレール(受け入れテスト必須・マージ前 check-all 緑・不可逆/外向き操作は人間)を明文化する。

## スコープ
やること:
- `scripts/next-issue.ps1`: `issues/*.md` のうち `status: open` かつ「## テスト内容」見出しを持つ最小番号を
  1件出力(無ければ「なし」)。受け入れテスト未定義の issue は対象外(autonomy-harness §4.5 と整合)。
- docs(autonomy-harness): 外側ループの運用手順(`/loop` で next-issue → 実装 → `check-all` → `--no-ff`
  マージ → issue 締め)とガードレールを明記。
- (任意)自走実験ログ `docs/autonomy-experiments.md` の雛形(試行・結果・知見)。
やらないこと: `/loop`・cron の起動そのもの(人間がトリガ。私からは起動しない)。リモート push。

## テスト内容(完了条件)
- `pwsh -File scripts/next-issue.ps1` が、受け入れテスト付き open issue の最小番号を返す
  (テスト見出しの無い open issue・done issue は返さない)。簡易ケースで確認。
- docs に外側ループ手順とガードレール(check-all 緑必須・不可逆操作は人間ゲート)が記載される。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done: 2026-06-22
- 要点:
  - `scripts/next-issue.ps1`: `NNNN-*.md` のうち `status: open` かつ「## テスト内容」見出しを持つ最小番号を
    1件返す(done・テスト無し・_TEMPLATE は除外)。該当なしは「なし」。
  - docs(autonomy-harness §5.5)に外側ループ手順(next-issue → ブランチ → 実装 → **check-all 緑** →
    `--no-ff` マージ → 締め)とガードレール(受け入れテスト必須/check-all 緑必須/不可逆・外向き操作と
    `/loop`・cron 起動は人間ゲート)を明記。CLAUDE.md / README にも反映。
  - 自走実験ログの雛形 `docs/autonomy-experiments.md` を追加。
- 検証: `next-issue.ps1` が実装中は #0026 を返し(done 24件・_TEMPLATE を除外)、本 issue を done 後は
  「なし」を返すことを確認。`pwsh -File scripts/check.ps1` 緑。
- 補足: `/loop`・cron の起動は人間トリガ(私からは起動しない=外向き操作の人間ゲート)。
- commits: (マージコミット参照)
