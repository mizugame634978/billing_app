# #0009 請求書を作る WPF 画面(取引先選択 → 明細入力 → 作成)

- status: done
- created: 2026-06-21

## 目的 / 背景
ペルソナ(田中みなと: フリーランス事業主)が **UI だけで請求書を発行**できるようにする。
サーバ側(取引先・請求書・合計・SQLite)は #0003 で完成しているが、WPF は雛形
(`NewLineItemView`)のみで、実際の業務(取引先を選び明細を積んで作成)が画面で回らない。
本 issue でコア体験を通す。WPF/Prism のナビゲーション(region への RequestNavigate)を
1概念として導入する(実装者は WPF 未経験に近いので最小構成で)。

## スコープ
やること:
- `BillingClient.Core` に `InvoiceCreateViewModel`(UI非依存ロジック):
  - 取引先一覧の保持と選択(API 経由・`System.Net.Http.Json`)。
  - 明細行(説明/数量/単価/税率)の追加・削除、税抜/税/税込のプレビュー(計算はサーバ値を正とし、
    送信前のプレビューは Core で簡易計算 or 作成後にサーバ合計を表示)。
  - 作成コマンド(`POST /invoices`)。未選択・明細0件では実行不可。
- WPF 側: `InvoiceCreateView` を作り、ContentRegion へ `RequestNavigate` で表示。
  Shell に画面切替の最小手段(ボタン or メニュー)を1つ。
- API クライアントは interface 化して Core テストでは NSubstitute で差し替え可能にする。
やらないこと: 請求書の編集/削除、PDF/印刷(#0013)、一覧・詳細閲覧(#0010)。

## テスト内容(完了条件)
- `BillingClient.Tests`(xUnit + NSubstitute):
  - 取引先未選択 or 明細0件のとき作成コマンドが実行不可。
  - 明細追加で税抜プレビュー合計が更新される。
  - 作成コマンドが API クライアントの `CreateInvoice` を正しい内容で1回呼ぶ。
- **ui-smoke に `invoice-create` シナリオを新規追加**(skill `ui-smoke` の手順どおり):
  取引先選択 → 明細入力 → 作成 → 結果(作成完了/合計)表示を before/after PNG + assert で確認。
  `pwsh -File scripts/ui-smoke.ps1 -Scenario invoice-create` が exit 0。
- `pwsh -File scripts/check.ps1` が緑(VM テストを含む。ui-smoke は別レーン)。

## 結果(完了時に追記)
- done: 2026-06-21
- 要点:
  - 実装はユーザ先行。`InvoiceCreateViewModel`(取引先選択・明細追加/削除・税抜プレビュー・作成)、
    `IBillingApi`/`HttpBillingApi`、DTO、`InvoiceCreateView`、Shell にナビゲーションボタン、
    ui-smoke `invoice-create` シナリオ。VM テスト7件追加(計10 passed)。
  - レビューで XAML の `Converter={x:Null}` 誤用を2件検出・修正(実機の診断ログで裏取り):
    - ComboBox の `IsEnabled` が `HasCreated` に誤バインドされ**起動時から無効**(取引先を選べず
      デッドロック)。`ComboBox.Resources` の暗黙 Style は自分自身に効かずデッドコードだった →
      バインドと Style を削除し常時有効に。
    - ResultBorder の `Visibility` が bool→Visibility 変換失敗で**常時表示** →
      `BooleanToVisibilityConverter` で作成後のみ表示に。
  - スモークが `SelectedIndex` をコード直接セットして無効状態を見逃していたため、シナリオに
    「ComboBox が有効」「未作成時に作成完了ボックス非表示」の assert を追加(再発防止)。
  - VM のハンドラ多重登録(行追加/削除のたびに全行再購読)を、追加行のみ1回購読に修正。
- 検証: `scripts/check.ps1` 緑(VM 10 passed)。`scripts/ui-smoke.ps1 -Scenario invoice-create`
  exit 0、before/after PNG をエージェントが目視確認。
- commits: (マージコミット参照)
- 補足(未対応・任意): API 失敗時の握り潰し(`catch {}`)はエラー表示を別 issue で検討。
