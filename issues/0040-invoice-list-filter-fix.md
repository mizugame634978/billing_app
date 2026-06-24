# #0040 請求書一覧の取引先絞り込みが効かないバグ修正 + UI スモークの盲点塞ぎ

- status: done
- created: 2026-06-24
- 関連: #0017(取引先・期間の絞り込み)、#0010(請求書一覧・詳細)、#0006/#0007/#0008(UI スモーク)

## 目的 / 背景
請求書一覧タブで取引先を選んで「絞り込み / 読込」を押しても、フィルターが効かず全件が返る。

原因: `InvoiceListViewModel.LoadAsync()` が `FilterCustomer?.Id` を読む **前** に
`Customers`(ComboBox の `ItemsSource`)を API 由来の新リストへ貼り替えていた。`CustomerDto` は
record でなく **参照等価の普通のクラス** なので、新リストに同一参照が無く、WPF が ComboBox の選択を
解除 → 双方向バインドで `FilterCustomer = null` を書き戻す。直後に `FilterCustomer?.Id` を読むため
`customer_id` が null になり絞り込みが黙って外れていた。(From/To は TextBox 由来で影響なし。
サーバ `routers/invoices.py` / `repository.list_invoices` と `HttpBillingApi` は元から正しい。)

なぜ既存テストで検知できなかったか(盲点):
- ユニットテスト: 実 `LoadAsync` は走るが **実 ComboBox が無い** → 貼り替えても書き戻しが起きない。
- UI スモーク `invoice-list`: 実 ComboBox はあるが `SetSummariesForTesting` で `LoadAsync` を迂回。
- 「実 ComboBox 選択」と「実 LoadAsync(Customers 貼り替え)」を **同時に** 通すケースが無かった。

## スコープ
やること:
- `InvoiceListViewModel.LoadAsync()`: 絞り込み条件を貼り替え **前** に退避し、貼り替え **後** に
  新リスト内の同一取引先へ選択を復元(モデルと ComboBox 表示の両方を維持)。
- `InvoiceListViewModel.SetApiForTesting(IBillingApi)` シーム追加(サーバ無しレーンで実 Load を通す)。
- 退行テスト(ユニット)+ UI スモーク新シナリオで「実 ComboBox 選択 × 実 LoadAsync」を塞ぐ。
やらないこと: 絞り込み条件の永続化、From/To の書式バリデーション、`CustomerDto` の record 化。

## テスト内容(完了条件)
- `BillingClient.Tests`: `Load_keeps_customer_filter_even_when_customers_reload_with_new_instances`
  — API が毎回別インスタンスを返しても、リロード後に `ListInvoicesAsync(customerId,...)` へ id が渡り、
  `FilterCustomer` が新リスト内インスタンスを指す。
- ui-smoke `invoice-list-filter`: 実 `FilterCustomerCombo` 選択 → 実 `LoadButton` クリック後も
  選択した取引先 id が `ListInvoices` に渡る(フェイク API で裏取り)。修正を撤回すると赤になる。
- `pwsh -File scripts/check.ps1` 緑。

## 結果(完了時に追記)
- done: 2026-06-24
- 要点:
  - 修正: `LoadAsync` で `filterCustomerId`/from/to を貼り替え前に退避 → 貼り替え後に
    `customers.FirstOrDefault(c => c.Id == filterCustomerId)` で選択を復元 → 退避値で `ListInvoicesAsync`。
  - シーム: `_api` の readonly 解除 + `SetApiForTesting`。
  - 退行テスト追加(ユニット)。UI スモークに `invoice-list-filter` + 最小フェイク `FilterFakeApi` を追加。
  - 修正を一時撤回したスモークが赤(`期待 customerId=1 だが null`)になることを確認し、歯があることを実証。
- 検証: client 53 件緑、ui-smoke `invoice-list-filter` OK(PNG で選択維持を確認)、
  `scripts/check.ps1` 緑(server pytest 88 / client 53)。
- commits: (マージコミット参照)
