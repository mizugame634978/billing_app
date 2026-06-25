using System.Windows.Controls;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 取引先管理画面(CustomerManagementView)のヘッドレス View テスト。
/// ui-smoke の customers シナリオ相当(#0035)。一覧の描画、新規名入力で登録ボタンが
/// 有効化される(CanCreate の UI 反映)ことを裏取りする。
/// </summary>
public class CustomerManagementViewTests
{
    private static CustomerManagementViewModel NewVm() =>
        new(Substitute.For<IBillingApi>(), Substitute.For<IFilePicker>());

    [WpfFact]
    public void Customers_render_in_list()
    {
        var vm = NewVm();
        using var ui = ViewHarness.Mount<CustomerManagementView>(vm);

        vm.SetCustomersForTesting(
        [
            new CustomerDto { Id = 1, Name = "スモーク商事" },
            new CustomerDto { Id = 2, Name = "テスト工業" },
        ]);
        ui.Pump();

        Assert.Equal(2, ui.Find<ListView>("CustomerList").Items.Count);
    }

    [WpfFact]
    public void New_name_input_enables_create_button()
    {
        var vm = NewVm();
        using var ui = ViewHarness.Mount<CustomerManagementView>(vm);
        var createButton = ui.Find<Button>("CreateButton");

        // 新規名 未入力では登録不可。
        Assert.False(createButton.IsEnabled);

        ui.Find<TextBox>("NewNameBox").Text = "新規取引先";
        ui.Pump();

        Assert.True(createButton.IsEnabled);
    }
}
