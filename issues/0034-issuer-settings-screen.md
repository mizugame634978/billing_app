# #0034 発行者(Issuer)設定画面

- status: open
- created: 2026-06-24
- v0.4 テーマ: クライアント UX / 機能パリティ
- 由来: 実機フィードバック(印刷の前提・issuer をクライアントから作りたい)

## 目的 / 背景
`GET/PUT /issuer` はあるが画面が無く、クライアントから発行者を設定できない。そのため請求書印刷が
「発行者未設定」で失敗する。発行者(名称・住所・登録番号)を画面で設定/更新できるようにする。

## スコープ
やること:
- `IBillingApi`: `GetIssuerAsync()`(未設定=null を返す。404 はエラーにしない)/ `SaveIssuerAsync(dto)`。
- `IssuerDto`(name/address/registration_number)。
- `IssuerViewModel`(現在値の読込、編集、保存コマンド)。保存失敗(422=登録番号形式不正など)は
  既存のエラー表示(ViewModelBase)で見せる。保存成功でその旨表示。
- `IssuerView` + Shell に「発行者設定」ナビ。
やらないこと: 複数発行者、ロゴ、ダイアログ化(#0038)。

## テスト内容(完了条件)
- `BillingClient.Tests`:
  - 起動時 `GetIssuerAsync` が呼ばれ、未設定(null)でもエラーにならない。
  - 既存値があれば各フィールドに反映される。
  - 保存コマンドが必須未入力で実行不可、入力済みで `SaveIssuerAsync` を1回呼ぶ。
  - 保存失敗時に `HasError` が true。
- ui-smoke: `issuer` シナリオ(画面表示→入力→保存ボタン有効化を before/after PNG で確認)。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done:
- 要点:
- commits:
