using System.Net.Http;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class InvoiceListViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();
    private readonly IUrlLauncher _launcher = Substitute.For<IUrlLauncher>();
    private readonly INotificationService _notify = Substitute.For<INotificationService>();

    private static InvoiceDto Invoice(int id, int customerId, int total) => new()
    {
        Id = id,
        CustomerId = customerId,
        IssueDate = "2026-06-21",
        Totals = new InvoiceTotalsDto { Total = total },
    };

    [Fact]
    public async Task Load_builds_summaries_with_customer_names()
    {
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 1, Name = "あ商事" },
            new() { Id = 2, Name = "い工業" },
        }));
        _api.ListInvoicesAsync().Returns(Task.FromResult(new List<InvoiceDto>
        {
            Invoice(10, customerId: 1, total: 3300),
            Invoice(11, customerId: 2, total: 1100),
        }));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify);
        await vm.LoadAsync();

        Assert.Equal(2, vm.Summaries.Count);
        Assert.Equal("あ商事", vm.Summaries[0].CustomerName);
        Assert.Equal(3300, vm.Summaries[0].Total);
        Assert.Equal("い工業", vm.Summaries[1].CustomerName);
    }

    [Fact]
    public async Task Selecting_summary_loads_detail()
    {
        _api.GetInvoiceAsync(10).Returns(Task.FromResult(new InvoiceDto
        {
            Id = 10,
            CustomerId = 1,
            IssueDate = "2026-06-21",
            Lines = [new InvoiceLineDetail { Description = "商品", Quantity = 3, UnitPrice = 1000, Amount = 3000 }],
            Totals = new InvoiceTotalsDto { Subtotal = 3000, Tax = 300, Total = 3300 },
        }));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify);
        vm.SelectedSummary = new InvoiceSummary { Id = 10, CustomerName = "あ商事" };
        await Task.Delay(50);  // SelectedSummary は詳細を fire-and-forget で読む

        await _api.Received(1).GetInvoiceAsync(10);
        Assert.NotNull(vm.SelectedDetail);
        Assert.Equal(10, vm.SelectedDetail!.Id);
        Assert.Equal(3300, vm.SelectedDetail.Totals.Total);
        Assert.Single(vm.SelectedDetail.Lines);
    }

    [Fact]
    public async Task Load_passes_filter_args_to_api()
    {
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 5, Name = "絞り先" },
        }));
        _api.ListInvoicesAsync(5, "2026-06-01", "2026-06-30")
            .Returns(Task.FromResult(new List<InvoiceDto>()));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify)
        {
            FilterCustomer = new CustomerDto { Id = 5, Name = "絞り先" },
            FromInput = "2026-06-01",
            ToInput = "2026-06-30",
        };
        await vm.LoadAsync();

        await _api.Received(1).ListInvoicesAsync(5, "2026-06-01", "2026-06-30");
    }

    [Fact]
    public async Task Load_keeps_customer_filter_even_when_customers_reload_with_new_instances()
    {
        // 実 UI 再現: ComboBox の選択は前回 Customers リストのインスタンス。LoadAsync は
        // Customers を別インスタンスの新リストに貼り替える。貼り替えで選択が外れて
        // FilterCustomer?.Id が null 化し取引先絞り込みが消える退行を防ぐ。
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 5, Name = "絞り先" },  // API は毎回まったく別インスタンスを返す
        }));
        _api.ListInvoicesAsync(5, null, null).Returns(Task.FromResult(new List<InvoiceDto>()));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify)
        {
            // 選択は別インスタンス(参照等価では新リストと一致しない)。
            FilterCustomer = new CustomerDto { Id = 5, Name = "絞り先" },
        };
        await vm.LoadAsync();

        await _api.Received(1).ListInvoicesAsync(5, null, null);
        // 貼り替え後も選択は維持され、新リスト内の同一インスタンスを指している。
        Assert.NotNull(vm.FilterCustomer);
        Assert.Equal(5, vm.FilterCustomer!.Id);
        Assert.Contains(vm.FilterCustomer, vm.Customers);
    }

    [Fact]
    public async Task Load_with_blank_filter_passes_nulls()
    {
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>()));
        _api.ListInvoicesAsync().Returns(Task.FromResult(new List<InvoiceDto>()));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify);
        await vm.LoadAsync();

        // 既定(空)は null で呼ばれる = 全件(後方互換)
        await _api.Received(1).ListInvoicesAsync(null, null, null);
    }

    [Fact]
    public async Task Load_failure_sets_error_then_clears_on_success()
    {
        _api.GetCustomersAsync().Returns(Task.FromException<List<CustomerDto>>(
            new HttpRequestException("接続できない")));

        var vm = new InvoiceListViewModel(_api, _launcher, _notify);
        await vm.LoadAsync();

        Assert.True(vm.HasError);
        Assert.False(string.IsNullOrEmpty(vm.ErrorMessage));

        // 成功する読込をすると、エラーはクリアされる。
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>()));
        _api.ListInvoicesAsync().Returns(Task.FromResult(new List<InvoiceDto>()));
        await vm.LoadAsync();

        Assert.False(vm.HasError);
        Assert.Equal(string.Empty, vm.ErrorMessage);
    }
}
