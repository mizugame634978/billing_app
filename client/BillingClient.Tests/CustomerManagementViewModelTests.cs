using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class CustomerManagementViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();
    private readonly IFilePicker _picker = Substitute.For<IFilePicker>();

    private CustomerManagementViewModel Vm() => new(_api, _picker);

    [Fact]
    public async Task Load_fills_customers()
    {
        _api.GetCustomersAsync().Returns(Task.FromResult(new List<CustomerDto>
        {
            new() { Id = 1, Name = "A社" }, new() { Id = 2, Name = "B社" },
        }));

        var vm = Vm();
        await vm.LoadAsync();

        Assert.Equal(2, vm.Customers.Count);
    }

    [Fact]
    public async Task Create_disabled_when_blank_then_adds()
    {
        _api.CreateCustomerAsync("新規").Returns(Task.FromResult(new CustomerDto { Id = 9, Name = "新規" }));

        var vm = Vm();
        Assert.False(vm.CreateCommand.CanExecute());

        vm.NewName = "新規";
        Assert.True(vm.CreateCommand.CanExecute());

        vm.CreateCommand.Execute();
        await Task.Delay(50);

        await _api.Received(1).CreateCustomerAsync("新規");
        Assert.Contains(vm.Customers, c => c.Id == 9);
        Assert.Equal(string.Empty, vm.NewName);
    }

    [Fact]
    public async Task Update_renames_selected()
    {
        var vm = Vm();
        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "旧" }]);
        _api.UpdateCustomerAsync(1, "新").Returns(Task.FromResult(new CustomerDto { Id = 1, Name = "新" }));

        vm.SelectedCustomer = vm.Customers[0];
        vm.EditName = "新";
        Assert.True(vm.UpdateCommand.CanExecute());

        vm.UpdateCommand.Execute();
        await Task.Delay(50);

        await _api.Received(1).UpdateCustomerAsync(1, "新");
        Assert.Equal("新", vm.Customers[0].Name);
    }

    [Fact]
    public async Task Delete_removes_selected()
    {
        var vm = Vm();
        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "A" }]);
        vm.SelectedCustomer = vm.Customers[0];
        Assert.True(vm.DeleteCommand.CanExecute());

        vm.DeleteCommand.Execute();
        await Task.Delay(50);

        await _api.Received(1).DeleteCustomerAsync(1);
        Assert.Empty(vm.Customers);
    }

    [Fact]
    public async Task Selecting_loads_summary()
    {
        _api.GetCustomerSummaryAsync(1).Returns(Task.FromResult(new CustomerSummaryDto
        {
            InvoiceCount = 3, BilledTotal = 9900, Outstanding = 3300,
        }));

        var vm = Vm();
        vm.SetCustomersForTesting([new CustomerDto { Id = 1, Name = "A" }]);
        vm.SelectedCustomer = vm.Customers[0];
        await Task.Delay(50);

        Assert.NotNull(vm.Summary);
        Assert.Equal(3, vm.Summary!.InvoiceCount);
        Assert.Equal(3300, vm.Summary.Outstanding);
        Assert.True(vm.HasSummary);
    }

    [Fact]
    public async Task Import_partial_adds_valid_and_keeps_errors()
    {
        _picker.PickCsv().Returns(new PickedFile { Name = "c.csv", Content = [1] });
        _api.ImportCustomersAsync(Arg.Any<byte[]>()).Returns(Task.FromResult(new CustomerImportResult
        {
            Imported = [new CustomerDto { Id = 5, Name = "取込" }],
            Errors = [new CsvImportError { Row = 3, Message = "取引先名は必須" }],
        }));

        var vm = Vm();
        vm.ImportCommand.Execute();
        await Task.Delay(50);

        Assert.Contains(vm.Customers, c => c.Id == 5);
        Assert.True(vm.HasRowErrors);
        Assert.Equal(3, vm.RowErrors[0].Row);
    }
}
