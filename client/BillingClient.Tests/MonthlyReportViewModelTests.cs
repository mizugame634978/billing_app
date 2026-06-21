using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class MonthlyReportViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();

    [Fact]
    public void Has_default_period_and_load_enabled()
    {
        var vm = new MonthlyReportViewModel(_api);
        Assert.False(string.IsNullOrWhiteSpace(vm.FromInput));
        Assert.False(string.IsNullOrWhiteSpace(vm.ToInput));
        Assert.True(vm.LoadCommand.CanExecute());
    }

    [Fact]
    public void Load_disabled_when_period_blank()
    {
        var vm = new MonthlyReportViewModel(_api) { FromInput = "" };
        Assert.False(vm.LoadCommand.CanExecute());
    }

    [Fact]
    public async Task Load_calls_api_with_period_and_fills_rows()
    {
        _api.GetMonthlyReportAsync("2026-01-01", "2026-12-31").Returns(Task.FromResult(new List<MonthlyRowDto>
        {
            new() { Month = "2026-05", Subtotal = 1000, Tax = 100, Total = 1100 },
            new() { Month = "2026-06", Subtotal = 3000, Tax = 280, Total = 3280 },
        }));

        var vm = new MonthlyReportViewModel(_api)
        {
            FromInput = "2026-01-01",
            ToInput = "2026-12-31",
        };
        await vm.LoadAsync();

        await _api.Received(1).GetMonthlyReportAsync("2026-01-01", "2026-12-31");
        Assert.Equal(2, vm.Rows.Count);
        Assert.Equal("2026-06", vm.Rows[1].Month);
        Assert.Equal(3280, vm.Rows[1].Total);
    }
}
