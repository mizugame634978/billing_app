using System.Windows.Controls;
using System.Windows.Documents;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 請求明細1行の入力画面(NewLineItemView)のヘッドレス View テスト。
/// ui-smoke の new-line-item シナリオ相当を、アプリ起動なしの [WpfFact] に分解したもの(#0042)。
/// VM 単体テストでは捕まらない XAML バインドの結線(コントロール→VM、CanExecute の UI 反映、
/// OneWay 表示更新 = #0006/#0007)をここで裏取りする。
/// </summary>
public class NewLineItemViewTests
{
    private const string Description = "テスト商品 A";
    private const int Quantity = 3;
    private const int UnitPrice = 100;
    private const int ExpectedAmount = Quantity * UnitPrice; // 300

    [WpfFact]
    public void Initial_state_add_button_disabled()
    {
        using var ui = ViewHarness.Mount<NewLineItemView>(new NewLineItemViewModel());

        // 初期状態は『追加』が無効(CanAdd の UI 反映)。
        Assert.False(ui.Find<Button>("AddButton").IsEnabled);
    }

    [WpfFact]
    public void Typing_inputs_flows_to_vm_and_enables_add()
    {
        var vm = new NewLineItemViewModel();
        using var ui = ViewHarness.Mount<NewLineItemView>(vm);

        // ユーザ入力をシミュレート(TextBox.Text 設定 → PropertyChanged バインドで VM へ)。
        ui.Find<TextBox>("DescriptionBox").Text = Description;
        ui.Find<TextBox>("QuantityBox").Text = Quantity.ToString();
        ui.Find<TextBox>("UnitPriceBox").Text = UnitPrice.ToString();
        ui.Pump();

        // コントロール → VM(入力が伝わる)。
        Assert.Equal(Description, vm.Description);
        Assert.Equal(Quantity, vm.Quantity);
        Assert.Equal(UnitPrice, vm.UnitPrice);

        // CanExecuteChanged の UI 反映(入力後に『追加』が有効化)。
        Assert.True(ui.Find<Button>("AddButton").IsEnabled);
    }

    [WpfFact]
    public void Clicking_add_updates_amount_and_its_display()
    {
        var vm = new NewLineItemViewModel();
        using var ui = ViewHarness.Mount<NewLineItemView>(vm);

        ui.Find<TextBox>("DescriptionBox").Text = Description;
        ui.Find<TextBox>("QuantityBox").Text = Quantity.ToString();
        ui.Find<TextBox>("UnitPriceBox").Text = UnitPrice.ToString();
        ui.Pump();

        // 『追加』を UI Automation の Invoke で実クリック(Command 結線)。
        ui.Click(ui.Find<Button>("AddButton"));
        ui.Pump();

        // VM 側の確定(数量×単価)。
        Assert.Equal(ExpectedAmount, vm.Amount);

        // VM → コントロール(OneWay 表示更新)。Amount が PropertyChanged を出さないと "0" のまま(#0007)。
        Assert.Equal(ExpectedAmount.ToString(), ui.Find<Run>("AmountRun").Text?.Trim());
    }
}
