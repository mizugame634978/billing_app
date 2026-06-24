using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using Prism.Regions;

namespace BillingClient;

/// <summary>
/// 自走 UI スモーク。環境変数 BILLING_UI_SMOKE(成果物ディレクトリ)が設定されているときだけ動く。
/// 実際の Prism 起動パスを通したうえで、各画面の操作シナリオ(入力→クリック→結果表示)を流し込み、
/// 操作前後を PNG に焼いて結線を assert し自動終了する。人が GUI を触らなくても「起動 + 対話」の
/// 健全性を裏取りできる(PNG を読む + exit code + assert)。
///
/// シナリオはレジストリ(<see cref="AllScenarios"/>)で管理する。BILLING_UI_SMOKE_SCENARIO に
/// 名前を渡すと**その1つだけ**実行できる(触った画面だけ回してデグレ確認する運用 — #0008)。
/// 未指定なら登録済み全シナリオを実行する。デスクトップ依存なので check.ps1 には入れない別レーン。
/// 画面を追加したら: View に x:Name を付け、ここに Scenario を1件足す(docs / skill `ui-smoke`)。
/// </summary>
internal static class UiSmoke
{
    public const string EnvVar = "BILLING_UI_SMOKE";                   // 成果物ディレクトリ
    public const string ScenarioEnvVar = "BILLING_UI_SMOKE_SCENARIO"; // 任意: 実行する1シナリオ名

    // 操作シナリオの入力値と期待結果。
    private const string ScenarioDescription = "テスト商品 A";
    private const int ScenarioQuantity = 3;
    private const int ScenarioUnitPrice = 100;
    private const int ExpectedAmount = ScenarioQuantity * ScenarioUnitPrice; // 300

    private sealed record Scenario(string Name, Action<Window, IRegionManager> Run);

    // 画面ごとのシナリオ。画面を増やしたらここに1件追加する(単一の真実の場所)。
    private static readonly IReadOnlyList<Scenario> AllScenarios = new[]
    {
        new Scenario("new-line-item", RunNewLineItemScenario),
        new Scenario("invoice-create", RunInvoiceCreateScenario),
        new Scenario("invoice-create-error", RunInvoiceCreateErrorScenario),
        new Scenario("invoice-list", RunInvoiceListScenario),
        new Scenario("invoice-list-filter", RunInvoiceListFilterScenario),
        new Scenario("payment", RunPaymentScenario),
        new Scenario("monthly-report", RunMonthlyReportScenario),
        new Scenario("csv-import", RunCsvImportScenario),
        new Scenario("issuer", RunIssuerScenario),
        new Scenario("customers", RunCustomersScenario),
    };

    /// <summary>環境変数があればスモークを仕掛ける。無ければ通常起動のまま何もしない。</summary>
    public static void MaybeArm(Application app, IRegionManager regionManager)
    {
        var outDir = Environment.GetEnvironmentVariable(EnvVar);
        if (string.IsNullOrWhiteSpace(outDir)) return;

        var only = Environment.GetEnvironmentVariable(ScenarioEnvVar);

        var window = app.MainWindow;
        if (window is null)
        {
            Console.Error.WriteLine("UI-SMOKE: FAILED MainWindow is null");
            app.Shutdown(3);
            return;
        }

        var done = false;
        void Run(string reason)
        {
            if (done) return;
            done = true;
            try
            {
                var scenarios = Select(only);
                foreach (var sc in scenarios)
                {
                    SavePng(window, Path.Combine(outDir!, $"{sc.Name}-before.png"));
                    sc.Run(window, regionManager);
                    SavePng(window, Path.Combine(outDir!, $"{sc.Name}-after.png"));
                    Console.WriteLine($"UI-SMOKE: scenario '{sc.Name}' OK");
                }
                Console.WriteLine($"UI-SMOKE: OK ({reason}) {scenarios.Count} scenario(s) -> {outDir}");
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UI-SMOKE: FAILED {ex.GetType().Name}: {ex.Message}");
                app.Shutdown(4);
            }
        }

        window.ContentRendered += (_, _) => Run("ContentRendered");

        // 自走の鉄則: 必ず終わる。ContentRendered が来ない環境でもハングしない保険。
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timer.Tick += (_, _) => { timer.Stop(); Run("timeout"); };
        timer.Start();
    }

    /// <summary>実行するシナリオを選ぶ。名前指定があればその1つ、無ければ全部。</summary>
    private static IReadOnlyList<Scenario> Select(string? only)
    {
        if (string.IsNullOrWhiteSpace(only)) return AllScenarios;
        var picked = AllScenarios.FirstOrDefault(
            s => string.Equals(s.Name, only, StringComparison.OrdinalIgnoreCase));
        if (picked is null)
            throw new InvalidOperationException(
                $"不明なシナリオ '{only}'。既知: {string.Join(", ", AllScenarios.Select(s => s.Name))}");
        return new[] { picked };
    }

    // --- シナリオ: 請求明細1行の入力画面 -----------------------------------

    /// <summary>
    /// 実コントロールを操作して結線を端から端まで検証する:
    /// region/VM 結線、コントロール→VM(入力反映)、CanExecute の UI 反映、Command 結線(クリック)、
    /// VM→コントロール(表示更新)。
    /// </summary>
    private static void RunNewLineItemScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "NewLineItemView");
        Pump();
        var view = ResolveView<NewLineItemView, NewLineItemViewModel>(regionManager, "ContentRegion");
        var descBox = Named<TextBox>(view, "DescriptionBox");
        var qtyBox = Named<TextBox>(view, "QuantityBox");
        var priceBox = Named<TextBox>(view, "UnitPriceBox");
        var addButton = Named<Button>(view, "AddButton");
        var amountRun = Named<Run>(view, "AmountRun");
        var vm = (NewLineItemViewModel)view.DataContext;

        // 初期状態は『追加』が無効(CanAdd の UI 反映)。
        Pump();
        if (addButton.IsEnabled)
            throw new InvalidOperationException("初期状態で『追加』が有効(CanAdd が効いていない)");

        // ユーザ入力をシミュレート(TextBox.Text 設定 → PropertyChanged バインドで VM へ)。
        descBox.Text = ScenarioDescription;
        qtyBox.Text = ScenarioQuantity.ToString();
        priceBox.Text = ScenarioUnitPrice.ToString();
        Pump();

        if (vm.Description != ScenarioDescription || vm.Quantity != ScenarioQuantity || vm.UnitPrice != ScenarioUnitPrice)
            throw new InvalidOperationException(
                $"入力が VM に伝わっていない: desc='{vm.Description}' qty={vm.Quantity} price={vm.UnitPrice}");

        if (!addButton.IsEnabled)
            throw new InvalidOperationException("入力後も『追加』が無効(CanExecuteChanged が UI に反映されていない)");

        Invoke(addButton);
        Pump();

        if (vm.Amount != ExpectedAmount)
            throw new InvalidOperationException($"Amount 期待 {ExpectedAmount} だが {vm.Amount}");

        var shown = amountRun.Text?.Trim();
        if (shown != ExpectedAmount.ToString())
            throw new InvalidOperationException($"表示金額 期待 '{ExpectedAmount}' だが '{shown}'");
    }

    // --- シナリオ: 請求書作成画面(#0009) -----------------------------------

    private static void RunInvoiceCreateScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "InvoiceCreateView");
        Pump();

        var view = ResolveView<InvoiceCreateView, InvoiceCreateViewModel>(regionManager, "ContentRegion");
        var customerCombo = Named<ComboBox>(view, "CustomerCombo");
        var addLineButton = Named<Button>(view, "AddLineButton");
        var createButton = Named<Button>(view, "CreateButton");
        var previewRun = Named<Run>(view, "PreviewRun");
        var resultBorder = Named<FrameworkElement>(view, "ResultBorder");
        var vm = (InvoiceCreateViewModel)view.DataContext;

        // レイアウト完了を待つ
        Pump();

        // 初期状態: 顧客未選択 → Create/AddLine 不可
        if (createButton.IsEnabled)
            throw new InvalidOperationException("初期状態で作成ボタンが有効");

        // 取引先 ComboBox はユーザが選べる(=有効)必要がある。無効だと選択不能で作成不能になる。
        // 過去に IsEnable を HasCreated に誤バインドして無効化するバグがあった(#0009 レビュー)。
        if (!customerCombo.IsEnabled)
            throw new InvalidOperationException("取引先 ComboBox が無効(ユーザが選択できない)");

        // 未作成のうちは「作成完了」ボックスは隠れているべき。
        if (resultBorder.Visibility == Visibility.Visible)
            throw new InvalidOperationException("未作成なのに作成完了ボックスが表示されている");

        // 取引先リストを VM に直接セット(API 無し環境用) → ComboBox に項目が出る
        vm.SetCustomersForTesting(
        [
            new CustomerDto { Id = 1, Name = "スモークテストA" },
            new CustomerDto { Id = 2, Name = "スモークテストB" },
        ]);
        Pump();

        // ComboBox で選択(取引先取得は API 依存のため、このシナリオではシーム注入で代替。
        // Load ボタン押下→失敗→エラー表示の検証は invoice-create-error シナリオで行う)
        customerCombo.SelectedIndex = 0;
        Pump();

        // 明細追加が有効になる
        if (!addLineButton.IsEnabled)
            throw new InvalidOperationException("顧客選択後も明細追加が無効");

        // 明細を2行追加 (ボタンを実クリック)
        Invoke(addLineButton);
        Pump();
        Invoke(addLineButton);
        Pump();

        if (vm.LineCount != 2)
            throw new InvalidOperationException($"明細行数 期待 2 だが {vm.LineCount}");

        vm.Lines[0].Description = "商品X";
        vm.Lines[0].Quantity = 3;
        vm.Lines[0].UnitPrice = 1000;
        Pump();

        if (vm.PreviewSubtotal != 3000)
            throw new InvalidOperationException($"プレビュー 期待 3000 だが {vm.PreviewSubtotal}");

        vm.Lines[1].Description = "商品Y";
        vm.Lines[1].Quantity = 2;
        vm.Lines[1].UnitPrice = 500;
        Pump();

        if (vm.PreviewSubtotal != 4000)
            throw new InvalidOperationException($"プレビュー 期待 4000 だが {vm.PreviewSubtotal}");

        // 2行目を削除
        vm.RemoveLineCommand.Execute(vm.Lines[1]);
        Pump();

        if (vm.LineCount != 1)
            throw new InvalidOperationException($"削除後 期待 1 行だが {vm.LineCount}");

        if (vm.PreviewSubtotal != 3000)
            throw new InvalidOperationException($"削除後プレビュー 期待 3000 だが {vm.PreviewSubtotal}");

        // 作成ボタンが有効
        if (!createButton.IsEnabled)
            throw new InvalidOperationException("準備完了状態で作成ボタンが無効");

        var shown = previewRun.Text?.Trim();
        if (shown != "3000")
            throw new InvalidOperationException($"プレビュー表示 期待 '3000' だが '{shown}'");

        // ComboBox が選択済みで表示されているか確認
        if (customerCombo.SelectedIndex != 0)
            throw new InvalidOperationException("ComboBox が選択状態になっていない");
        var comboText = customerCombo.Text;
        if (!comboText.Contains("スモークテストA"))
            throw new InvalidOperationException($"ComboBox 表示期待 'スモークテストA' だが '{comboText}'");
    }

    // --- シナリオ: API 失敗のエラー表示(#0012) -----------------------------
    // 前提: スモークはサーバ未起動の desktop レーン。取引先読込が失敗し、エラーが画面に出ることを見る。

    private static void RunInvoiceCreateErrorScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "InvoiceCreateView");
        Pump();

        var view = ResolveView<InvoiceCreateView, InvoiceCreateViewModel>(regionManager, "ContentRegion");
        var loadButton = Named<Button>(view, "LoadButton");
        var errorBorder = Named<FrameworkElement>(view, "ErrorBorder");
        var errorText = Named<TextBlock>(view, "ErrorText");
        var vm = (InvoiceCreateViewModel)view.DataContext;

        // 初期はエラー非表示。
        if (vm.HasError || errorBorder.Visibility == Visibility.Visible)
            throw new InvalidOperationException("初期状態でエラーが表示されている");

        // 取引先読込を実クリック → サーバ未起動なので失敗し、エラーが表示されるはず。
        Invoke(loadButton);
        PumpUntil(() => vm.HasError);

        if (!vm.HasError)
            throw new InvalidOperationException("API 失敗なのにエラー状態にならない(無言握り潰しの疑い)");
        if (errorBorder.Visibility != Visibility.Visible)
            throw new InvalidOperationException("HasError なのにエラー表示が出ていない");
        if (string.IsNullOrWhiteSpace(errorText.Text))
            throw new InvalidOperationException("エラーメッセージが空");
    }


    // --- シナリオ: 請求書一覧・詳細画面(#0010) -----------------------------

    private static void RunInvoiceListScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "InvoiceListView");
        Pump();

        var view = ResolveView<InvoiceListView, InvoiceListViewModel>(regionManager, "ContentRegion");
        var loadButton = Named<Button>(view, "LoadButton");
        var list = Named<ListView>(view, "InvoiceList");
        var vm = (InvoiceListViewModel)view.DataContext;
        Pump();

        // 一覧データを注入(サーバ非依存の desktop レーン。選択→取得の結線は単体テストで担保)。
        vm.SetSummariesForTesting(
        [
            new InvoiceSummary { Id = 1, CustomerName = "スモーク商事", IssueDate = "2026-06-21", Total = 3300, Balance = 3300, Status = "unpaid" },
            new InvoiceSummary { Id = 2, CustomerName = "テスト工業", IssueDate = "2026-06-20", Total = 1100, Balance = 0, Status = "paid" },
        ]);
        Pump();

        if (list.Items.Count != 2)
            throw new InvalidOperationException($"一覧の行数 期待 2 だが {list.Items.Count}");

        // 1件選択 → 詳細を注入し、master-detail がレンダリングされることを確認。
        list.SelectedIndex = 0;
        Pump();

        vm.SetDetailForTesting(SampleInvoice(), "スモーク商事");
        Pump();

        if (vm.SelectedDetail is null || vm.SelectedDetail.Totals.Total != 3300)
            throw new InvalidOperationException("詳細 VM が想定どおりに設定されていない");

        // 詳細 View が実際に視覚ツリーに現れているか(master-detail のテンプレート結線)。
        var detailView = FindVisualChild<InvoiceDetailView>(view)
            ?? throw new InvalidOperationException("InvoiceDetailView が描画されていない");
        _ = Named<TextBlock>(detailView, "DetailTotalText");  // 合計表示が存在する
        // 印刷ボタンが存在する(#0020)。実クリックはブラウザを開くのでスモークでは押さない。
        _ = Named<Button>(detailView, "PrintButton");
    }

    // --- シナリオ: 請求書一覧の絞り込み(#0040 退行防止) -------------------
    // 狙い: 「実 ComboBox 選択 + 実 LoadAsync(Customers 貼り替え)」を同時に通す。
    // この組合せは invoice-list(シーム注入で Load を迂回)でも単体テスト(実 ComboBox 無し)でも
    // 再現せず、取引先絞り込みが黙って外れる退行を取り逃がしていた。フェイク API を注入して
    // サーバ無しで Load 経路を流し、選択した取引先 id が ListInvoices に渡ることを裏取りする。
    private static void RunInvoiceListFilterScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "InvoiceListView");
        Pump();

        var view = ResolveView<InvoiceListView, InvoiceListViewModel>(regionManager, "ContentRegion");
        var combo = Named<ComboBox>(view, "FilterCustomerCombo");
        var loadButton = Named<Button>(view, "LoadButton");
        var vm = (InvoiceListViewModel)view.DataContext;

        // 実 API をフェイクに差し替え(GetCustomers は毎回新インスタンス = 実サーバ相当)。
        var fake = new FilterFakeApi();
        vm.SetApiForTesting(fake);
        Pump();

        // 1回目の読込: 取引先リストが ComboBox に載る(まだ未選択 → 絞り込み無し)。
        Invoke(loadButton);
        PumpUntil(() => vm.Customers.Count > 0);
        if (combo.Items.Count < 2)
            throw new InvalidOperationException($"取引先 ComboBox の項目数 期待 2 以上だが {combo.Items.Count}");
        if (fake.LastCustomerId is not null)
            throw new InvalidOperationException($"未選択なのに customerId={fake.LastCustomerId} で絞り込まれた");

        // 実 ComboBox で取引先を選択(双方向バインドで FilterCustomer に書き戻る)。
        combo.SelectedIndex = 0;
        Pump();
        var selectedId = vm.FilterCustomer?.Id
            ?? throw new InvalidOperationException("ComboBox 選択が FilterCustomer に伝わっていない");

        // 2回目の読込: ここで Customers 貼り替えが起きる。退行時は選択が外れ customerId=null になる。
        fake.LastCustomerId = null;
        fake.ListInvoicesCalled = false;
        Invoke(loadButton);
        PumpUntil(() => fake.ListInvoicesCalled);

        // 核心の assert: 選択した取引先で絞り込まれている(貼り替えで選択が消えていない)。
        if (fake.LastCustomerId != selectedId)
            throw new InvalidOperationException(
                $"絞り込みが効いていない: 期待 customerId={selectedId} だが {fake.LastCustomerId?.ToString() ?? "null"}");
        // 選択表示も維持(貼り替え後に新リスト内の同一取引先へ復元されている)。
        if (vm.FilterCustomer is null || combo.SelectedItem is null)
            throw new InvalidOperationException("読込後に取引先の選択表示が失われている");
    }

    /// <summary>
    /// 絞り込みスモーク用の最小フェイク。実サーバを模して GetCustomers は呼ぶたびに新インスタンスを
    /// 返す(参照等価では前回選択と一致しない)。ListInvoices に渡った customerId を記録する。
    /// 一覧の絞り込みに使うメソッド以外は呼ばれない前提で未実装。
    /// </summary>
    private sealed class FilterFakeApi : IBillingApi
    {
        public int? LastCustomerId;
        public bool ListInvoicesCalled;

        public Task<List<CustomerDto>> GetCustomersAsync() => Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 1, Name = "絞り込みA" },
            new() { Id = 2, Name = "絞り込みB" },
        });

        public Task<List<InvoiceDto>> ListInvoicesAsync(int? customerId = null, string? from = null, string? to = null)
        {
            LastCustomerId = customerId;
            ListInvoicesCalled = true;
            return Task.FromResult(new List<InvoiceDto>());
        }

        public Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request) => throw new NotImplementedException();
        public Task<InvoiceDto> GetInvoiceAsync(int id) => throw new NotImplementedException();
        public Task<TaxRatesDto> GetTaxRatesAsync() => throw new NotImplementedException();
        public Task<InvoiceDto> AddPaymentAsync(int invoiceId, int amount, string paidAt) => throw new NotImplementedException();
        public Task<InvoiceDto> DeletePaymentAsync(int invoiceId, int paymentId) => throw new NotImplementedException();
        public Task<List<MonthlyRowDto>> GetMonthlyReportAsync(string from, string to) => throw new NotImplementedException();
        public string BuildInvoicePrintUrl(int invoiceId) => throw new NotImplementedException();
        public Task<InvoiceImportResult> ImportInvoiceAsync(int customerId, string issueDate, byte[] csv) => throw new NotImplementedException();
        public Task<IssuerDto?> GetIssuerAsync() => throw new NotImplementedException();
        public Task SaveIssuerAsync(IssuerDto issuer) => throw new NotImplementedException();
        public Task<CustomerDto> CreateCustomerAsync(string name) => throw new NotImplementedException();
        public Task<CustomerDto> UpdateCustomerAsync(int id, string name) => throw new NotImplementedException();
        public Task DeleteCustomerAsync(int id) => throw new NotImplementedException();
        public Task<CustomerSummaryDto> GetCustomerSummaryAsync(int id) => throw new NotImplementedException();
        public Task<CustomerImportResult> ImportCustomersAsync(byte[] csv) => throw new NotImplementedException();
    }

    // --- シナリオ: 入金画面(#0018) ----------------------------------------

    private static void RunPaymentScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "InvoiceListView");
        Pump();

        var view = ResolveView<InvoiceListView, InvoiceListViewModel>(regionManager, "ContentRegion");
        var list = Named<ListView>(view, "InvoiceList");
        var vm = (InvoiceListViewModel)view.DataContext;
        Pump();

        vm.SetSummariesForTesting(
        [
            new InvoiceSummary { Id = 1, CustomerName = "スモーク商事", IssueDate = "2026-06-21", Total = 3300, Balance = 3300, Status = "unpaid" },
        ]);
        Pump();
        list.SelectedIndex = 0;
        Pump();

        // 未収の請求書を詳細に出す。
        vm.SetDetailForTesting(SampleInvoice(), "スモーク商事");
        Pump();

        var detailView = FindVisualChild<InvoiceDetailView>(view)
            ?? throw new InvalidOperationException("InvoiceDetailView が描画されていない");
        var amountBox = Named<TextBox>(detailView, "AmountBox");
        var registerButton = Named<Button>(detailView, "RegisterPaymentButton");
        _ = Named<TextBlock>(detailView, "PaymentStatusText");  // 状態/残高表示がある
        _ = Named<ItemsControl>(detailView, "PaymentList");     // 入金履歴(取消 UI、#0039)が存在する

        // 入金額未入力なら登録不可。
        Pump();
        if (registerButton.IsEnabled)
            throw new InvalidOperationException("入金額未入力で登録ボタンが有効");

        // 金額を入力すると登録が有効になる(コントロール→VM→CanExecute の UI 反映)。
        amountBox.Text = "1000";
        Pump();
        if (!registerButton.IsEnabled)
            throw new InvalidOperationException("入金額入力後も登録ボタンが無効");
    }

    // --- シナリオ: 月次集計ダッシュボード(#0019) --------------------------

    private static void RunMonthlyReportScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "MonthlyReportView");
        Pump();

        var view = ResolveView<MonthlyReportView, MonthlyReportViewModel>(regionManager, "ContentRegion");
        var fromBox = Named<TextBox>(view, "FromBox");
        var toBox = Named<TextBox>(view, "ToBox");
        var loadButton = Named<Button>(view, "LoadButton");
        var reportList = Named<ListView>(view, "ReportList");
        var vm = (MonthlyReportViewModel)view.DataContext;
        Pump();

        // 既定期間が入っていて集計ボタンが有効。
        if (string.IsNullOrWhiteSpace(fromBox.Text) || string.IsNullOrWhiteSpace(toBox.Text))
            throw new InvalidOperationException("既定期間が入力されていない");
        if (!loadButton.IsEnabled)
            throw new InvalidOperationException("期間入力済みなのに集計ボタンが無効");

        // 月別データを注入(サーバ非依存。取得結線は単体テストで担保)。
        vm.SetRowsForTesting(
        [
            new MonthlyRowDto { Month = "2026-05", Subtotal = 1000, Tax = 100, Total = 1100 },
            new MonthlyRowDto { Month = "2026-06", Subtotal = 3000, Tax = 280, Total = 3280 },
        ]);
        Pump();

        if (reportList.Items.Count != 2)
            throw new InvalidOperationException($"月別行数 期待 2 だが {reportList.Items.Count}");
    }

    // --- シナリオ: CSV 取込画面(#0023) ------------------------------------

    private static void RunCsvImportScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "CsvImportView");
        Pump();

        var view = ResolveView<CsvImportView, CsvImportViewModel>(regionManager, "ContentRegion");
        var pickButton = Named<Button>(view, "PickFileButton");
        var importButton = Named<Button>(view, "ImportButton");
        var rowErrorList = Named<ItemsControl>(view, "RowErrorList");
        var vm = (CsvImportViewModel)view.DataContext;
        Pump();

        // 初期は取込不可(取引先・ファイル未選択)。
        if (importButton.IsEnabled)
            throw new InvalidOperationException("初期状態で取込ボタンが有効");

        // 取引先選択 + ファイル選択(シーム)→ 取込が有効化。
        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "スモーク商事" }]);
        vm.SelectedCustomer = vm.Customers[0];
        vm.SetPickedFileForTesting("sample.csv", new byte[] { 1, 2, 3 });
        Pump();
        if (!importButton.IsEnabled)
            throw new InvalidOperationException("取引先+ファイル選択後も取込ボタンが無効");
        _ = pickButton;  // 参照(ボタン存在確認)

        // 行番号付きエラー表示(取込の核)をシームで描画して確認。
        vm.SetRowErrorsForTesting(
        [
            new CsvImportError { Row = 3, Message = "description は必須です" },
            new CsvImportError { Row = 5, Message = "未対応の税率: 0.05" },
        ]);
        Pump();
        if (!vm.HasRowErrors || rowErrorList.Items.Count != 2)
            throw new InvalidOperationException("エラー行一覧が表示されていない");
    }

    /// <summary>スモーク用の未収サンプル請求書(税込3300・残高3300)。</summary>
    private static InvoiceDto SampleInvoice() => new()
    {
        Id = 1,
        CustomerId = 9,
        IssueDate = "2026-06-21",
        Lines = [new InvoiceLineDetail { Description = "商品X", Quantity = 3, UnitPrice = 1000, TaxRate = 0.1, Amount = 3000 }],
        Totals = new InvoiceTotalsDto { Subtotal = 3000, Tax = 300, Total = 3300 },
        TaxBreakdown = [new TaxBreakdownDto { TaxRate = 0.1, Taxable = 3000, Tax = 300 }],
        Paid = 0,
        Balance = 3300,
        Status = "unpaid",
    };

    // --- シナリオ: 発行者設定画面(#0034) ----------------------------------

    private static void RunIssuerScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "IssuerView");
        Pump();

        var view = ResolveView<IssuerView, IssuerViewModel>(regionManager, "ContentRegion");
        var nameBox = Named<TextBox>(view, "NameBox");
        var addressBox = Named<TextBox>(view, "AddressBox");
        var regBox = Named<TextBox>(view, "RegNumberBox");
        var saveButton = Named<Button>(view, "SaveButton");
        Pump();

        // 必須未入力では保存不可。
        if (saveButton.IsEnabled)
            throw new InvalidOperationException("未入力で保存ボタンが有効");

        nameBox.Text = "結合株式会社";
        addressBox.Text = "東京都港区1-2-3";
        regBox.Text = "T1234567890123";
        Pump();

        if (!saveButton.IsEnabled)
            throw new InvalidOperationException("入力済みなのに保存ボタンが無効");
    }

    // --- シナリオ: 取引先 管理画面(#0035) ---------------------------------

    private static void RunCustomersScenario(Window window, IRegionManager regionManager)
    {
        regionManager.RequestNavigate("ContentRegion", "CustomerManagementView");
        Pump();

        var view = ResolveView<CustomerManagementView, CustomerManagementViewModel>(regionManager, "ContentRegion");
        var list = Named<ListView>(view, "CustomerList");
        var newNameBox = Named<TextBox>(view, "NewNameBox");
        var createButton = Named<Button>(view, "CreateButton");
        var vm = (CustomerManagementViewModel)view.DataContext;
        Pump();

        // 一覧を注入(サーバ非依存)。
        vm.SetCustomersForTesting(
        [
            new CustomerDto { Id = 1, Name = "スモーク商事" },
            new CustomerDto { Id = 2, Name = "テスト工業" },
        ]);
        Pump();
        if (list.Items.Count != 2)
            throw new InvalidOperationException($"一覧行数 期待 2 だが {list.Items.Count}");

        // 新規名 未入力では登録不可 → 入力で有効化。
        if (createButton.IsEnabled)
            throw new InvalidOperationException("新規名 未入力で登録ボタンが有効");
        newNameBox.Text = "新規取引先";
        Pump();
        if (!createButton.IsEnabled)
            throw new InvalidOperationException("新規名 入力後も登録ボタンが無効");
    }

    // --- 共通ヘルパ -----------------------------------------------------------

    /// <summary>視覚ツリーを深さ優先で辿って最初の T を返す(DataTemplate 内の要素探索用)。</summary>
    private static T? FindVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T hit) return hit;
            var nested = FindVisualChild<T>(child);
            if (nested is not null) return nested;
        }
        return null;
    }

    /// <summary>region に期待の View が載り、その DataContext が期待の VM か(疎結合配線の健全性)。</summary>
    private static TView ResolveView<TView, TViewModel>(IRegionManager regionManager, string regionName)
        where TView : FrameworkElement
    {
        var region = regionManager.Regions[regionName];
        var view = region.Views.OfType<TView>().FirstOrDefault()
            ?? throw new InvalidOperationException($"{regionName} に {typeof(TView).Name} が無い");
        if (view.DataContext is not TViewModel)
            throw new InvalidOperationException(
                $"DataContext が {typeof(TViewModel).Name} でない: {view.DataContext?.GetType().Name ?? "null"}");
        return view;
    }

    private static T Named<T>(FrameworkElement root, string name) where T : class
    {
        if (root.FindName(name) is T t) return t;
        throw new InvalidOperationException($"名前付き要素が見つからない: {name} ({typeof(T).Name})");
    }

    /// <summary>ボタンを UI Automation の Invoke パターンで押す(実クリック相当)。</summary>
    private static void Invoke(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        var provider = (IInvokeProvider?)peer.GetPattern(PatternInterface.Invoke)
            ?? throw new InvalidOperationException("Button が Invoke パターンを公開していない");
        provider.Invoke();
    }

    /// <summary>保留中のディスパッチャ処理(バインド更新・CanExecute 再評価)を同期的に流し切る。</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>条件が満たされるまでディスパッチャを回す(非同期 API の継続が UI スレッドに戻るのを待つ)。</summary>
    private static void PumpUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = Environment.TickCount + timeoutMs;
        while (!condition() && Environment.TickCount < deadline)
        {
            Pump();
            System.Threading.Thread.Sleep(20);
        }
    }

    /// <summary>Shell の視覚ツリーをオフスクリーンで PNG に焼く(画面表示の有無に依存しない)。</summary>
    private static void SavePng(Window window, string path)
    {
        var w = (int)Math.Ceiling(window.ActualWidth > 0 ? window.ActualWidth : window.Width);
        var h = (int)Math.Ceiling(window.ActualHeight > 0 ? window.ActualHeight : window.Height);
        var rtb = new RenderTargetBitmap(Math.Max(w, 1), Math.Max(h, 1), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(window);

        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(full);
        encoder.Save(fs);
    }
}
