using System.Net.Http;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class InvoiceDetailViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();
    private readonly IUrlLauncher _launcher = Substitute.For<IUrlLauncher>();
    private readonly INotificationService _notify = Substitute.For<INotificationService>();

    private static InvoiceDto Unpaid() => new()
    {
        Id = 7,
        CustomerId = 1,
        IssueDate = "2026-06-21",
        Totals = new InvoiceTotalsDto { Subtotal = 3000, Tax = 300, Total = 3300 },
        Paid = 0,
        Balance = 3300,
        Status = "unpaid",
    };

    [Fact]
    public void Register_disabled_when_amount_not_positive()
    {
        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, Unpaid(), "取引先");
        Assert.False(vm.RegisterPaymentCommand.CanExecute());

        vm.AmountInput = 1000;
        Assert.True(vm.RegisterPaymentCommand.CanExecute());
    }

    [Fact]
    public async Task Register_calls_api_and_updates_balance_status()
    {
        _api.AddPaymentAsync(7, 1000, Arg.Any<string>()).Returns(Task.FromResult(new InvoiceDto
        {
            Id = 7,
            CustomerId = 1,
            IssueDate = "2026-06-21",
            Totals = new InvoiceTotalsDto { Subtotal = 3000, Tax = 300, Total = 3300 },
            Paid = 1000,
            Balance = 2300,
            Status = "partial",
        }));

        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, Unpaid(), "取引先");
        vm.AmountInput = 1000;

        InvoiceDto? notified = null;
        vm.PaymentRegistered += dto => notified = dto;

        vm.RegisterPaymentCommand.Execute();
        await Task.Delay(50);

        await _api.Received(1).AddPaymentAsync(7, 1000, Arg.Any<string>());
        Assert.Equal(2300, vm.Balance);
        Assert.Equal("partial", vm.Status);
        Assert.Equal("一部入金", vm.StatusLabel);
        Assert.Equal(0, vm.AmountInput);          // 入力はクリアされる
        Assert.Equal(2300, notified?.Balance);     // 一覧更新用イベント
    }

    [Fact]
    public async Task Print_with_issuer_opens_url()
    {
        _api.GetIssuerAsync().Returns(Task.FromResult<IssuerDto?>(new IssuerDto
        {
            Name = "発行者", Address = "住所", RegistrationNumber = "T1234567890123",
        }));
        _api.BuildInvoicePrintUrl(7).Returns("http://127.0.0.1:8000/invoices/7/print");

        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, Unpaid(), "取引先");
        vm.PrintCommand.Execute();
        await Task.Delay(50);

        _launcher.Received(1).Open("http://127.0.0.1:8000/invoices/7/print");
        _notify.DidNotReceive().ShowError(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Delete_payment_updates_invoice_and_notifies()
    {
        var partial = new InvoiceDto
        {
            Id = 7, CustomerId = 1, IssueDate = "2026-06-21",
            Totals = new InvoiceTotalsDto { Total = 3300 },
            Paid = 1000, Balance = 2300, Status = "partial",
            Payments = [new PaymentDto { Id = 5, Amount = 1000, PaidAt = "2026-06-22" }],
        };
        var afterDelete = new InvoiceDto
        {
            Id = 7, Totals = new InvoiceTotalsDto { Total = 3300 },
            Paid = 0, Balance = 3300, Status = "unpaid", Payments = [],
        };
        _api.DeletePaymentAsync(7, 5).Returns(Task.FromResult(afterDelete));

        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, partial, "取引先");
        Assert.Single(vm.Payments);

        InvoiceDto? notified = null;
        vm.PaymentRegistered += dto => notified = dto;

        vm.DeletePaymentCommand.Execute(vm.Payments[0] as PaymentDto);
        await Task.Delay(50);

        await _api.Received(1).DeletePaymentAsync(7, 5);
        Assert.Equal("unpaid", vm.Status);
        Assert.Equal(3300, vm.Balance);
        Assert.Empty(vm.Payments);
        Assert.Equal(3300, notified?.Balance);
    }

    [Fact]
    public async Task Print_without_issuer_shows_dialog_not_browser()
    {
        _api.GetIssuerAsync().Returns(Task.FromResult<IssuerDto?>(null));  // 未設定

        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, Unpaid(), "取引先");
        vm.PrintCommand.Execute();
        await Task.Delay(50);

        _notify.Received(1).ShowError(Arg.Any<string>(), Arg.Any<string>());
        _launcher.DidNotReceive().Open(Arg.Any<string>());  // 生 JSON を出さない
    }

    [Fact]
    public async Task Register_failure_sets_error()
    {
        _api.AddPaymentAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>())
            .Returns(Task.FromException<InvoiceDto>(new HttpRequestException("失敗")));

        var vm = new InvoiceDetailViewModel(_api, _launcher, _notify, Unpaid(), "取引先");
        vm.AmountInput = 1000;
        vm.RegisterPaymentCommand.Execute();
        await Task.Delay(50);

        Assert.True(vm.HasError);
        Assert.Equal(3300, vm.Balance);  // 失敗時は残高そのまま
    }
}
