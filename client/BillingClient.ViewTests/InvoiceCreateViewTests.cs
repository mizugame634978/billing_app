using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 請求書作成画面(InvoiceCreateView)のヘッドレス View テスト。
/// ui-smoke の invoice-create / invoice-create-error シナリオ相当(#0009/#0012)を [WpfFact] に分解。
/// ComboBox の選択 → SelectedCustomer への双方向書き戻し、CanExecute の UI 反映、HasError の表示切替など、
/// 「実コントロール上で初めて出る」結線を、アプリ起動なしで裏取りする。
/// </summary>
public class InvoiceCreateViewTests
{
    private static InvoiceCreateViewModel NewVm(IBillingApi api) => new(api);

    [WpfFact]
    public void Initial_state_disables_create_keeps_combo_enabled_hides_result()
    {
        var api = Substitute.For<IBillingApi>();
        using var ui = ViewHarness.Mount<InvoiceCreateView>(NewVm(api));

        // 顧客未選択 → 作成不可。
        Assert.False(ui.Find<Button>("CreateButton").IsEnabled);
        // 取引先 ComboBox はユーザが選べる必要がある(過去に IsEnabled を誤バインドして無効化したバグ #0009)。
        Assert.True(ui.Find<ComboBox>("CustomerCombo").IsEnabled);
        // 未作成のうちは作成完了ボックスは隠れている。
        Assert.NotEqual(Visibility.Visible, ui.Find<FrameworkElement>("ResultBorder").Visibility);
    }

    [WpfFact]
    public void Selecting_customer_in_combo_writes_back_and_enables_add_line()
    {
        var api = Substitute.For<IBillingApi>();
        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceCreateView>(vm);
        var combo = ui.Find<ComboBox>("CustomerCombo");

        // 取引先リストを VM に注入(API 無し) → ComboBox に項目が出る。
        vm.SetCustomersForTesting(
        [
            new CustomerDto { Id = 1, Name = "スモークテストA" },
            new CustomerDto { Id = 2, Name = "スモークテストB" },
        ]);
        ui.Pump();
        Assert.Equal(2, combo.Items.Count);

        // 実 ComboBox で選択 → 双方向バインドで SelectedCustomer に書き戻る。
        combo.SelectedIndex = 0;
        ui.Pump();
        Assert.NotNull(vm.SelectedCustomer);
        Assert.Equal(1, vm.SelectedCustomer!.Id);

        // 顧客選択後に明細追加が有効化(CanAddLine の UI 反映)。
        Assert.True(ui.Find<Button>("AddLineButton").IsEnabled);
    }

    [WpfFact]
    public void Preview_subtotal_display_updates_as_lines_change()
    {
        var api = Substitute.For<IBillingApi>();
        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceCreateView>(vm);
        var combo = ui.Find<ComboBox>("CustomerCombo");

        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "スモークテストA" }]);
        ui.Pump();
        combo.SelectedIndex = 0;
        ui.Pump();

        // 明細を実クリックで2行追加。
        ui.Click(ui.Find<Button>("AddLineButton"));
        ui.Pump();
        ui.Click(ui.Find<Button>("AddLineButton"));
        ui.Pump();
        Assert.Equal(2, vm.LineCount);

        vm.Lines[0].Description = "商品X";
        vm.Lines[0].Quantity = 3;
        vm.Lines[0].UnitPrice = 1000;
        ui.Pump();
        Assert.Equal(3000, vm.PreviewSubtotal);

        // VM → 表示(OneWay)。プレビュー金額が画面に出ている。
        Assert.Equal("3000", ui.Find<Run>("PreviewRun").Text?.Trim());

        // 準備完了で作成ボタンが有効。
        Assert.True(ui.Find<Button>("CreateButton").IsEnabled);
    }

    [WpfFact]
    public void Load_failure_shows_error_border_and_message()
    {
        var api = Substitute.For<IBillingApi>();
        // サーバ未起動を模して取引先取得を失敗させる。
        api.GetCustomersAsync().Returns<List<CustomerDto>>(_ => throw new HttpRequestException("接続できない"));
        var vm = NewVm(api);
        using var ui = ViewHarness.Mount<InvoiceCreateView>(vm);
        var errorBorder = ui.Find<FrameworkElement>("ErrorBorder");

        // 初期はエラー非表示。
        Assert.False(vm.HasError);
        Assert.NotEqual(Visibility.Visible, errorBorder.Visibility);

        // 取引先読込を実クリック → 失敗してエラーが表示されるはず(無言握り潰しでないこと)。
        ui.Click(ui.Find<Button>("LoadButton"));
        ui.PumpUntil(() => vm.HasError);

        Assert.True(vm.HasError);
        Assert.Equal(Visibility.Visible, errorBorder.Visibility);
        Assert.False(string.IsNullOrWhiteSpace(ui.Find<TextBlock>("ErrorText").Text));
    }
}
