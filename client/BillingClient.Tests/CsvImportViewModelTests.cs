using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class CsvImportViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();
    private readonly IFilePicker _picker = Substitute.For<IFilePicker>();

    private CsvImportViewModel Vm() => new(_api, _picker);

    [Fact]
    public void Import_disabled_until_customer_and_file_selected()
    {
        var vm = Vm();
        Assert.False(vm.ImportCommand.CanExecute());

        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "x" };
        Assert.False(vm.ImportCommand.CanExecute());  // ファイル未選択

        _picker.PickCsv().Returns(new PickedFile { Name = "a.csv", Content = [1, 2, 3] });
        vm.PickFileCommand.Execute();
        Assert.Equal("a.csv", vm.SelectedFileName);
        Assert.True(vm.ImportCommand.CanExecute());
    }

    [Fact]
    public async Task Import_success_sets_result()
    {
        _api.ImportInvoiceAsync(1, Arg.Any<string>(), Arg.Any<byte[]>()).Returns(
            Task.FromResult(new InvoiceImportResult
            {
                Invoice = new InvoiceDto { Id = 42, Totals = new InvoiceTotalsDto { Total = 3300 } },
            }));

        var vm = Vm();
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "x" };
        _picker.PickCsv().Returns(new PickedFile { Name = "a.csv", Content = [1] });
        vm.PickFileCommand.Execute();

        vm.ImportCommand.Execute();
        await Task.Delay(50);

        Assert.True(vm.HasResult);
        Assert.Equal(42, vm.LastInvoice!.Id);
        Assert.False(vm.HasRowErrors);
    }

    [Fact]
    public async Task Import_with_row_errors_shows_them_and_no_result()
    {
        _api.ImportInvoiceAsync(1, Arg.Any<string>(), Arg.Any<byte[]>()).Returns(
            Task.FromResult(new InvoiceImportResult
            {
                Errors =
                [
                    new CsvImportError { Row = 3, Message = "description は必須です" },
                    new CsvImportError { Row = 5, Message = "未対応の税率: 0.05" },
                ],
            }));

        var vm = Vm();
        vm.SelectedCustomer = new CustomerDto { Id = 1, Name = "x" };
        _picker.PickCsv().Returns(new PickedFile { Name = "a.csv", Content = [1] });
        vm.PickFileCommand.Execute();

        vm.ImportCommand.Execute();
        await Task.Delay(50);

        Assert.False(vm.HasResult);
        Assert.True(vm.HasRowErrors);
        Assert.Equal(2, vm.RowErrors.Count);
        Assert.Equal(3, vm.RowErrors[0].Row);
    }
}
