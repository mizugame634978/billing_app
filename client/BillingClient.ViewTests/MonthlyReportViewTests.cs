using System.Windows.Controls;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 月次集計ダッシュボード(MonthlyReportView)のヘッドレス View テスト。
/// ui-smoke の monthly-report シナリオ相当(#0019)。既定期間で集計ボタンが有効になること、
/// 行データがリストに反映されることを裏取りする。
/// </summary>
public class MonthlyReportViewTests
{
    [WpfFact]
    public void Default_period_present_and_load_button_enabled()
    {
        using var ui = ViewHarness.Mount<MonthlyReportView>(new MonthlyReportViewModel(Substitute.For<IBillingApi>()));

        Assert.False(string.IsNullOrWhiteSpace(ui.Find<TextBox>("FromBox").Text));
        Assert.False(string.IsNullOrWhiteSpace(ui.Find<TextBox>("ToBox").Text));
        Assert.True(ui.Find<Button>("LoadButton").IsEnabled);
    }

    [WpfFact]
    public void Rows_render_in_report_list()
    {
        var vm = new MonthlyReportViewModel(Substitute.For<IBillingApi>());
        using var ui = ViewHarness.Mount<MonthlyReportView>(vm);

        vm.SetRowsForTesting(
        [
            new MonthlyRowDto { Month = "2026-05", Subtotal = 1000, Tax = 100, Total = 1100 },
            new MonthlyRowDto { Month = "2026-06", Subtotal = 3000, Tax = 280, Total = 3280 },
        ]);
        ui.Pump();

        Assert.Equal(2, ui.Find<ListView>("ReportList").Items.Count);
    }
}
