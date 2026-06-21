using System.Net.Http;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class InvoiceCreateViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();

    [Fact]
    public void CreateCommand_disabled_when_no_customer_selected()
    {
        var vm = new InvoiceCreateViewModel(_api);
        Assert.False(vm.CreateInvoiceCommand.CanExecute());
    }

    [Fact]
    public void CreateCommand_disabled_when_no_lines()
    {
        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };
        Assert.False(vm.CreateInvoiceCommand.CanExecute());
    }

    [Fact]
    public void CreateCommand_enabled_when_customer_selected_and_lines_exist()
    {
        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };
        vm.AddLineCommand.Execute();
        Assert.True(vm.CreateInvoiceCommand.CanExecute());
    }

    [Fact]
    public void AddLine_increases_line_count_and_updates_preview()
    {
        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };

        vm.AddLineCommand.Execute();
        Assert.Equal(1, vm.LineCount);
        Assert.Equal(0, vm.PreviewSubtotal);

        vm.Lines[0].Quantity = 3;
        vm.Lines[0].UnitPrice = 1000;
        Assert.Equal(3000, vm.PreviewSubtotal);
    }

    [Fact]
    public void RemoveLine_decreases_line_count()
    {
        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };

        vm.AddLineCommand.Execute();
        vm.AddLineCommand.Execute();
        Assert.Equal(2, vm.LineCount);

        vm.RemoveLineCommand.Execute(vm.Lines[0]);
        Assert.Equal(1, vm.LineCount);
    }

    [Fact]
    public async Task CreateInvoice_calls_api_with_correct_data()
    {
        _api.CreateInvoiceAsync(Arg.Any<InvoiceCreateRequest>())
            .Returns(Task.FromResult(new InvoiceCreateResponse
            {
                Id = 42,
                CustomerId = 1,
                IssueDate = "2026-06-21",
                Totals = new InvoiceTotalsDto { Subtotal = 3000, Tax = 300, Total = 3300 },
            }));

        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };
        vm.AddLineCommand.Execute();
        vm.Lines[0].Description = "商品A";
        vm.Lines[0].Quantity = 3;
        vm.Lines[0].UnitPrice = 1000;
        vm.Lines[0].TaxRate = 0.10;

        vm.CreateInvoiceCommand.Execute();
        // CreateInvoiceAsync は非同期だが DelegateCommand は await しない。Dispatcher が無いので
        // 手動でタスク完了を待つ(テスト環境では Prism の非同期コマンドは同期的に動かない)。
        await Task.Delay(50);

        await _api.Received(1).CreateInvoiceAsync(Arg.Is<InvoiceCreateRequest>(r =>
            r.CustomerId == 1 &&
            r.Lines.Count == 1 &&
            r.Lines[0].Description == "商品A" &&
            r.Lines[0].Quantity == 3 &&
            r.Lines[0].UnitPrice == 1000));
    }

    [Fact]
    public async Task CreateInvoice_sets_LastInvoice_and_HasCreated()
    {
        var response = new InvoiceCreateResponse
        {
            Id = 99,
            Totals = new InvoiceTotalsDto { Total = 5500 },
        };
        _api.CreateInvoiceAsync(Arg.Any<InvoiceCreateRequest>())
            .Returns(Task.FromResult(response));

        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };
        vm.AddLineCommand.Execute();
        vm.Lines[0].Quantity = 5;
        vm.Lines[0].UnitPrice = 1000;

        vm.CreateInvoiceCommand.Execute();
        await Task.Delay(50);

        Assert.True(vm.HasCreated);
        Assert.NotNull(vm.LastInvoice);
        Assert.Equal(99, vm.LastInvoice.Id);
    }

    [Fact]
    public async Task TaxRates_default_comes_from_api_not_hardcoded()
    {
        // サーバ既定を 0.08 に。新規行が 0.10 直書きでなく API の既定を採ることを確認。
        _api.GetTaxRatesAsync().Returns(Task.FromResult(
            new TaxRatesDto { Rates = [0.08, 0.10], Default = 0.08 }));

        var vm = new InvoiceCreateViewModel(_api);
        await vm.LoadTaxRatesAsync();
        Assert.Equal(0.08, vm.DefaultTaxRate);
        Assert.Equal(new List<double> { 0.08, 0.10 }, vm.AvailableTaxRates);

        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "x" };
        vm.AddLineCommand.Execute();
        Assert.Equal(0.08, vm.Lines[0].TaxRate);
    }

    [Fact]
    public async Task LoadCustomers_failure_sets_error()
    {
        _api.GetCustomersAsync().Returns(Task.FromException<List<CustomerDto>>(
            new HttpRequestException("接続できない")));

        var vm = new InvoiceCreateViewModel(_api);
        await vm.LoadCustomersAsync();

        Assert.True(vm.HasError);
        Assert.Contains("取引先", vm.ErrorMessage);
    }

    [Fact]
    public async Task CreateInvoice_failure_sets_error()
    {
        _api.CreateInvoiceAsync(Arg.Any<InvoiceCreateRequest>())
            .Returns(Task.FromException<InvoiceCreateResponse>(new HttpRequestException("失敗")));

        var vm = new InvoiceCreateViewModel(_api);
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "テスト" };
        vm.AddLineCommand.Execute();
        vm.Lines[0].Quantity = 1;
        vm.Lines[0].UnitPrice = 100;

        vm.CreateInvoiceCommand.Execute();
        await Task.Delay(50);

        Assert.True(vm.HasError);
        Assert.False(vm.HasCreated);
    }
}
