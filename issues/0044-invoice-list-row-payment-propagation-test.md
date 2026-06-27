# #0044 一覧行への入金伝播テスト(OnPaymentRegistered の受け側を裏取り)

- status: open
- created: 2026-06-28
- 出所: 姉妹リポジトリ `billing_app_web`(WPF→React 移植)のテスト実装を通じて発見した穴。

## 目的 / 背景
詳細(`InvoiceDetailViewModel`)で入金登録/取消すると `PaymentRegistered` イベントが発火し、
一覧(`InvoiceListViewModel.OnPaymentRegistered`, `InvoiceListViewModel.cs:138`)が該当行(summary)の
Status/未収残高を書き換える、という master-detail 伝播がある。

現状テストは **イベントを「出す側」だけ**を裏取りしている:
- `InvoiceDetailViewModelTests.Delete_payment_updates_invoice_and_notifies` は `PaymentRegistered` の
  発火(`notified?.Balance`)まで確認する。
- 一方 `InvoiceListViewModelTests` は Load 系6本のみで、**「受けて行を書き換える側」(`OnPaymentRegistered`)を
  検証するテストが無い**。`ViewTests.Selecting_a_row_loads_and_renders_detail_view` も選択描画までで、
  入金後の行更新は見ていない。

## 思想 / 意図
- **配線は「出す側」と「受ける側」の両端を別々に裏取りして初めて結線が保証される。** 片端(発火)だけ緑でも、
  受け側ハンドラの購読漏れ・更新対象の取り違え・PropertyChanged 未発火で「一覧だけ古い表示のまま」という
  master-detail 特有のデグレが起こりうる。これは画面間にまたがるため最も壊れやすく、ビルドや単体の
  VM 計算テストでは拾えない。
- React 移植で同じ動線を端到端(「入金登録で詳細と一覧行の状態が更新される」)で書いたとき、ここが
  WPF 側の VM テストの穴だと逆照射された。**移植は仕様の再確認装置として機能する** — 別スタックで
  「これはテストすべき配線だ」と気付いたものは、元実装にも欠けていることが多い。
- 本プロジェクトの原則「**client テスト=配線の裏取り / ドメインの正=server**」に忠実に、
  ここで足すのは計算の正しさではなく**結線(イベント→行更新)**である点を明確にする。

## スコープ
- やること: `InvoiceListViewModelTests` に「行選択 → 詳細で入金登録 → **一覧の該当行の Status/未収残高が
  更新される**」テストを追加(取消で戻ることも併せて)。`_api` は NSubstitute で
  入金後 DTO(partial/paid)を返すよう仕込む。
- 受け入れ徹底(#0040 の鉄則): `OnPaymentRegistered` の購読(`detail.PaymentRegistered += ...`)を一時的に
  外すと**追加テストが赤になる**ことを確認し、退行検知が効いていることを示す。
- やらないこと: 税・残高計算そのものの正しさ(server + IntegrationTests の責務)。UI 目視(ui-smoke の責務)。

## テスト内容(完了条件)
- `BillingClient.Tests/InvoiceListViewModelTests.cs` に追加した
  「入金登録で一覧行が更新される」「入金取消で一覧行が戻る」テストが緑。
- 上記の購読を外すと当該テストが赤(歯の確認)。
- `pwsh -File scripts/check.ps1` が exit 0(リグレッション無し)。

## 結果(完了時に追記)
- done: YYYY-MM-DD
- 要点:
- commits:
