using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 請求書一覧・詳細(master-detail)画面のヘッドレス View テスト。
/// ui-smoke の invoice-list / invoice-list-filter / payment シナリオ相当(#0010/#0040/#0018)を
/// [WpfFact] に分解。一覧選択 → 詳細ロード → DataTemplate 展開、ComboBox 選択の双方向書き戻し、
/// 入金額入力による CanExecute の UI 反映を、アプリ起動なしで裏取りする。
/// </summary>
public class InvoiceListViewTests
{
    private static InvoiceListViewModel NewVm(IBillingApi api) =>
        new(api, Substitute.For<IUrlLauncher>(), Substitute.For<INotificationService>());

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

    [WpfFact]
    public void Selecting_a_row_loads_and_renders_detail_view()
    {
        var api = Substitute.For<IBillingApi>();
        api.GetInvoiceAsync(Arg.Any<int>()).Returns(_ => Task.FromResult(SampleInvoice()));
        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceListView>(vm);
        var list = ui.Find<ListView>("InvoiceList");

        vm.SetSummariesForTesting(
        [
            new InvoiceSummary { Id = 1, CustomerName = "スモーク商事", IssueDate = "2026-06-21", Total = 3300, Balance = 3300, Status = "unpaid" },
            new InvoiceSummary { Id = 2, CustomerName = "テスト工業", IssueDate = "2026-06-20", Total = 1100, Balance = 0, Status = "paid" },
        ]);
        ui.Pump();
        Assert.Equal(2, list.Items.Count);

        // 1件選択 → SelectedSummary 経由で詳細をロード(実 SelectedItem→VM→API 経路)。
        list.SelectedIndex = 0;
        ui.PumpUntil(() => vm.SelectedDetail is not null);
        Assert.NotNull(vm.SelectedDetail);
        Assert.Equal(3300, vm.SelectedDetail!.Totals.Total);

        // 詳細 View が master-detail の DataTemplate で実際に描画されている(再 Realize で展開)。
        ui.Realize();
        var detailView = ui.FindChild<InvoiceDetailView>();
        Assert.NotNull(detailView);
        Assert.NotNull(detailView!.FindName("DetailTotalText"));
        Assert.NotNull(detailView.FindName("PrintButton"));
    }

    [WpfFact]
    public void Payment_amount_input_enables_register_button()
    {
        var api = Substitute.For<IBillingApi>();
        api.GetInvoiceAsync(Arg.Any<int>()).Returns(_ => Task.FromResult(SampleInvoice()));
        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceListView>(vm);
        var list = ui.Find<ListView>("InvoiceList");

        vm.SetSummariesForTesting(
        [
            new InvoiceSummary { Id = 1, CustomerName = "スモーク商事", IssueDate = "2026-06-21", Total = 3300, Balance = 3300, Status = "unpaid" },
        ]);
        ui.Pump();
        list.SelectedIndex = 0;
        ui.PumpUntil(() => vm.SelectedDetail is not null);
        ui.Realize();

        var detailView = ui.FindChild<InvoiceDetailView>()!;
        var amountBox = (TextBox)detailView.FindName("AmountBox");
        var registerButton = (Button)detailView.FindName("RegisterPaymentButton");

        // 入金額未入力では登録不可。
        Assert.False(registerButton.IsEnabled);

        // 金額入力 → VM → CanExecute の UI 反映で登録が有効化。
        amountBox.Text = "1000";
        ui.Pump();
        Assert.True(registerButton.IsEnabled);
    }

    // invoice-list-filter(#0040): 「実 ComboBox 選択 × 実 LoadAsync(Customers 貼り替え)」を同時に通し、
    // 選択した取引先 id が ListInvoicesAsync に渡る(絞り込みが黙って外れない)ことを裏取りする。
    [WpfFact]
    public void Filter_customer_selection_survives_reload_and_reaches_api()
    {
        int? lastCustomerId = null;
        var listInvoicesCalled = false;
        var api = Substitute.For<IBillingApi>();
        // 実サーバ相当: 呼ぶたびに新インスタンスを返す(参照等価では前回選択と一致しない)。
        api.GetCustomersAsync().Returns(_ => Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 1, Name = "絞り込みA" },
            new() { Id = 2, Name = "絞り込みB" },
        }));
        api.ListInvoicesAsync(Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<string?>())
            .Returns(ci =>
            {
                lastCustomerId = ci.ArgAt<int?>(0);
                listInvoicesCalled = true;
                return Task.FromResult(new List<InvoiceDto>());
            });

        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceListView>(vm);
        var combo = ui.Find<ComboBox>("FilterCustomerCombo");

        // 1回目の読込: 取引先が ComboBox に載る(未選択 → 絞り込み無し)。
        ui.Click(ui.Find<Button>("LoadButton"));
        ui.PumpUntil(() => vm.Customers.Count > 0);
        Assert.True(combo.Items.Count >= 2);
        Assert.Null(lastCustomerId);

        // 実 ComboBox で取引先を選択(双方向バインドで FilterCustomer に書き戻る)。
        combo.SelectedIndex = 0;
        ui.Pump();
        var selectedId = vm.FilterCustomer?.Id;
        Assert.NotNull(selectedId);

        // 2回目の読込: ここで Customers 貼り替えが起きる。退行時は選択が外れ customerId=null になる。
        lastCustomerId = null;
        listInvoicesCalled = false;
        ui.Click(ui.Find<Button>("LoadButton"));
        ui.PumpUntil(() => listInvoicesCalled);

        // 核心: 選択した取引先で絞り込まれている(貼り替えで選択が消えていない)。
        Assert.Equal(selectedId, lastCustomerId);
        Assert.NotNull(vm.FilterCustomer);
        Assert.NotNull(combo.SelectedItem);
    }
}
