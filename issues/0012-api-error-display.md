# #0012 API 失敗を無言にせずエラー表示する

- status: open
- created: 2026-06-21

## 目的 / 背景
#0009 / #0010 のクライアント VM は API 例外を `catch {}` で握り潰しており、サーバ停止・通信失敗・
HTTP エラー時に**ユーザに何も伝わらない**(一覧が空・作成が無反応に見える)。これは実運用で致命的なので、
エラーをユーザに見える形にする。

## スコープ
やること:
- VM 共通のエラー状態(例: `ErrorMessage` / `HasError`)を用意し、API 呼び出しの例外を捕捉して設定。
  成功時はクリアする。対象: `InvoiceCreateViewModel`, `InvoiceListViewModel`。
- View にエラー表示領域(目立つ色のテキスト等)を追加。`HasError` で表示制御。
- 例外を意味あるメッセージに整える(接続失敗 / HTTP ステータス異常 を区別)。HttpBillingApi 側で
  握れる情報は握る。
やらないこと: リトライ、トースト/ダイアログ等の凝った UI、ロギング基盤。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - API が例外を投げたとき、対象 VM の `HasError` が true、`ErrorMessage` が非空になる。
  - 直後に成功操作をすると `HasError` が false に戻る。
- ui-smoke: `invoice-create`(または専用シナリオ)で、API 未到達時にエラー表示が出ることを
  before/after PNG で確認(任意。最低限 VM テストで担保)。
- `pwsh -File scripts/check.ps1` が緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
