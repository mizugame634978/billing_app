using BillingClient.Core.ViewModels;
using Xunit;

namespace BillingClient.Tests;

public class NewLineItemViewModelTests
{
    [Fact]
    public void AddCommand_disabled_until_input_is_valid()
    {
        var vm = new NewLineItemViewModel();
        Assert.False(vm.AddCommand.CanExecute());

        vm.Description = "コンサルティング";
        vm.Quantity = 2;
        vm.UnitPrice = 50000;

        Assert.True(vm.AddCommand.CanExecute());
    }

    [Fact]
    public void Add_sets_amount_to_quantity_times_unit_price()
    {
        var vm = new NewLineItemViewModel
        {
            Description = "コンサルティング",
            Quantity = 2,
            UnitPrice = 50000,
        };

        vm.AddCommand.Execute();

        Assert.Equal(100000, vm.Amount);
    }

    [Fact]
    public void Setting_property_raises_property_changed()
    {
        var vm = new NewLineItemViewModel();
        var raised = false;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NewLineItemViewModel.Description))
            {
                raised = true;
            }
        };

        vm.Description = "変更";

        Assert.True(raised);
    }
}
