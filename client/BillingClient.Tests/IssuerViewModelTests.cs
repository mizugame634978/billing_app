using System.Net.Http;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using NSubstitute;
using Xunit;

namespace BillingClient.Tests;

public class IssuerViewModelTests
{
    private readonly IBillingApi _api = Substitute.For<IBillingApi>();

    [Fact]
    public async Task Load_unset_does_not_error()
    {
        _api.GetIssuerAsync().Returns(Task.FromResult<IssuerDto?>(null));

        var vm = new IssuerViewModel(_api);
        await vm.LoadAsync();

        Assert.False(vm.HasError);
        Assert.Equal(string.Empty, vm.Name);
    }

    [Fact]
    public async Task Load_existing_fills_fields()
    {
        _api.GetIssuerAsync().Returns(Task.FromResult<IssuerDto?>(new IssuerDto
        {
            Name = "既存会社", Address = "大阪市1-1", RegistrationNumber = "T9999999999999",
        }));

        var vm = new IssuerViewModel(_api);
        await vm.LoadAsync();

        Assert.Equal("既存会社", vm.Name);
        Assert.Equal("大阪市1-1", vm.Address);
        Assert.Equal("T9999999999999", vm.RegistrationNumber);
    }

    [Fact]
    public void Save_disabled_until_all_required_filled()
    {
        var vm = new IssuerViewModel(_api);
        Assert.False(vm.SaveCommand.CanExecute());

        vm.Name = "会社";
        vm.Address = "住所";
        Assert.False(vm.SaveCommand.CanExecute());  // 登録番号未入力

        vm.RegistrationNumber = "T1234567890123";
        Assert.True(vm.SaveCommand.CanExecute());
    }

    [Fact]
    public async Task Save_calls_api_and_marks_saved()
    {
        var vm = new IssuerViewModel(_api)
        {
            Name = "会社", Address = "住所", RegistrationNumber = "T1234567890123",
        };

        vm.SaveCommand.Execute();
        await Task.Delay(50);

        await _api.Received(1).SaveIssuerAsync(Arg.Is<IssuerDto>(d =>
            d.Name == "会社" && d.Address == "住所" && d.RegistrationNumber == "T1234567890123"));
        Assert.True(vm.HasSaved);
        Assert.False(vm.HasError);
    }

    [Fact]
    public async Task Save_failure_sets_error()
    {
        _api.SaveIssuerAsync(Arg.Any<IssuerDto>())
            .Returns(Task.FromException(new InvalidOperationException("登録番号は 'T' で始まる...")));

        var vm = new IssuerViewModel(_api)
        {
            Name = "会社", Address = "住所", RegistrationNumber = "Tダメ",
        };
        vm.SaveCommand.Execute();
        await Task.Delay(50);

        Assert.True(vm.HasError);
        Assert.False(vm.HasSaved);
    }
}
