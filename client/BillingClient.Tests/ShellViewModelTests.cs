using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class ShellViewModelTests
{
    private readonly INavigator _nav = Substitute.For<INavigator>();

    [Fact]
    public void Has_default_active_tab()
    {
        var vm = new ShellViewModel(_nav);
        Assert.Equal("InvoiceCreateView", vm.ActiveViewName);  // 既定 = 請求書作成
        Assert.NotEmpty(vm.Tabs);
    }

    [Fact]
    public void Navigate_changes_active_and_calls_navigator()
    {
        var vm = new ShellViewModel(_nav);
        vm.NavigateCommand.Execute("InvoiceListView");

        Assert.Equal("InvoiceListView", vm.ActiveViewName);
        _nav.Received(1).Navigate("InvoiceListView");
    }

    [Fact]
    public void NavigateToDefault_navigates_to_default_tab()
    {
        var vm = new ShellViewModel(_nav);
        vm.NavigateToDefault();
        _nav.Received(1).Navigate("InvoiceCreateView");
    }

    [Fact]
    public void Tabs_cover_main_screens()
    {
        var vm = new ShellViewModel(_nav);
        var names = vm.Tabs.Select(t => t.ViewName).ToList();
        Assert.Contains("CustomerManagementView", names);
        Assert.Contains("IssuerView", names);
        Assert.Contains("MonthlyReportView", names);
    }
}
