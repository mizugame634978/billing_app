# #0020 請求書印刷の画面導線(印刷ボタン)

- status: open
- created: 2026-06-21
- 関連: #0015(印刷用 HTML `GET /invoices/{id}/print` は実装済み)、#0010(詳細画面)

## 目的 / 背景
#0015 で印刷用 HTML を返す API は揃ったが、画面から開く導線が無い。田中さん(ペルソナ)が
請求書詳細から**「印刷」ボタン1つで請求書 HTML をブラウザに開き**、ブラウザ印刷で PDF 化できる
ようにする。

## スコープ
やること:
- 請求書詳細(InvoiceDetailView, #0010)に「印刷」ボタンを追加。
- 押下で `/invoices/{id}/print` を**既定ブラウザで開く**。ブラウザを開く副作用は Core を UI 非依存に
  保つため、インターフェース(例 `IUrlLauncher`)に逃がし、WPF 側で `Process.Start` 実装を注入する。
- VM は印刷 URL を組み立てて `IUrlLauncher.Open(url)` を呼ぶ。
やらないこと: PDF 直生成、サーバ側の様式変更(#0015 済み)、メール送付。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 印刷コマンドが、選択中の請求書 id から正しい URL(`.../invoices/{id}/print`)を組み立てて
    `IUrlLauncher.Open` を1回呼ぶ。
  - 請求書が未選択のときは印刷不可。
- ui-smoke: 詳細画面に印刷ボタンが存在し、請求書選択時に有効になることを assert
  (no-op の `IUrlLauncher` をシームで注入し、実ブラウザは起動しない)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
