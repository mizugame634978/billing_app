using Prism.Commands;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 発行者(自社)情報の設定画面(#0034)。起動時に現在値を読み込み、編集して保存する。
/// 印刷(#0015/#0020)の前提となる発行者をクライアントから作れるようにする。
/// </summary>
public sealed class IssuerViewModel : ViewModelBase
{
    private readonly IBillingApi _api;

    public IssuerViewModel(IBillingApi api)
    {
        _api = api;
        LoadCommand = new DelegateCommand(async () => await LoadAsync());
        SaveCommand = new DelegateCommand(async () => await SaveAsync(), CanSave)
            .ObservesProperty(() => Name)
            .ObservesProperty(() => Address)
            .ObservesProperty(() => RegistrationNumber)
            .ObservesProperty(() => IsSaving);
    }

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private string _address = string.Empty;
    public string Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    private string _registrationNumber = string.Empty;
    public string RegistrationNumber
    {
        get => _registrationNumber;
        set => SetProperty(ref _registrationNumber, value);
    }

    private bool _isSaving;
    public bool IsSaving
    {
        get => _isSaving;
        private set => SetProperty(ref _isSaving, value);
    }

    private bool _hasSaved;
    public bool HasSaved
    {
        get => _hasSaved;
        private set => SetProperty(ref _hasSaved, value);
    }

    public DelegateCommand LoadCommand { get; }
    public DelegateCommand SaveCommand { get; }

    public Task LoadAsync() =>
        RunGuardedAsync(
            async () =>
            {
                var dto = await _api.GetIssuerAsync();
                if (dto is not null)  // 未設定(null)は空のまま=エラーにしない
                {
                    Name = dto.Name;
                    Address = dto.Address;
                    RegistrationNumber = dto.RegistrationNumber;
                }
            },
            "発行者情報の取得に失敗しました");

    private bool CanSave() =>
        !string.IsNullOrWhiteSpace(Name)
        && !string.IsNullOrWhiteSpace(Address)
        && !string.IsNullOrWhiteSpace(RegistrationNumber)
        && !IsSaving;

    private async Task SaveAsync()
    {
        HasSaved = false;
        IsSaving = true;
        await RunGuardedAsync(
            async () =>
            {
                await _api.SaveIssuerAsync(new IssuerDto
                {
                    Name = Name,
                    Address = Address,
                    RegistrationNumber = RegistrationNumber,
                });
                HasSaved = true;
            },
            "発行者の保存に失敗しました");
        IsSaving = false;
    }
}
