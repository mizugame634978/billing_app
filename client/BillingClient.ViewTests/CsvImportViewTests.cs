using System.Windows.Controls;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// CSV 取込画面(CsvImportView)のヘッドレス View テスト。
/// ui-smoke の csv-import シナリオ相当(#0023)。取引先+ファイル選択で取込が有効化されること、
/// 行番号付きエラー一覧が表示されることを裏取りする。
/// </summary>
public class CsvImportViewTests
{
    private static CsvImportViewModel NewVm() =>
        new(Substitute.For<IBillingApi>(), Substitute.For<IFilePicker>());

    [WpfFact]
    public void Import_disabled_until_customer_and_file_selected()
    {
        var vm = NewVm();
        using var ui = ViewHarness.Mount<CsvImportView>(vm);
        var importButton = ui.Find<Button>("ImportButton");

        // 初期は取込不可(取引先・ファイル未選択)。
        Assert.False(importButton.IsEnabled);

        // 取引先選択 + ファイル選択(シーム)→ 取込が有効化。
        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "スモーク商事" }]);
        vm.SelectedCustomer = vm.Customers[0];
        vm.SetPickedFileForTesting("sample.csv", [1, 2, 3]);
        ui.Pump();

        Assert.True(importButton.IsEnabled);
    }

    [WpfFact]
    public void Row_errors_render_with_line_numbers()
    {
        var vm = NewVm();
        using var ui = ViewHarness.Mount<CsvImportView>(vm);

        vm.SetRowErrorsForTesting(
        [
            new CsvImportError { Row = 3, Message = "description は必須です" },
            new CsvImportError { Row = 5, Message = "未対応の税率: 0.05" },
        ]);
        ui.Pump();

        Assert.True(vm.HasRowErrors);
        Assert.Equal(2, ui.Find<ItemsControl>("RowErrorList").Items.Count);
    }
}
