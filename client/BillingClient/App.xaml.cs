using System.Net.Http;
using System.Windows;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Services;
using BillingClient.Views;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Mvvm;
using Prism.Regions;

namespace BillingClient;

/// <summary>
/// Prism のアプリ本体。PrismApplication が DI コンテナ(DryIoc)・region・ViewModelLocator を構成する。
/// inventory_poc で手組みしていた起動配線(VM 解決・初期表示)を Prism のアプリ層に置き換えた最小形。
/// </summary>
public partial class App : PrismApplication
{
    // Shell(メインウィンドウ)をコンテナから解決して起動する。
    protected override Window CreateShell() => Container.Resolve<Shell>();

    // region navigation で使う View をコンテナに登録する。
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterSingleton<HttpClient>(() => new HttpClient { BaseAddress = new Uri("http://127.0.0.1:8000") });
        containerRegistry.RegisterSingleton<IBillingApi, HttpBillingApi>();
        containerRegistry.RegisterSingleton<IUrlLauncher, BrowserUrlLauncher>();
        containerRegistry.RegisterSingleton<IFilePicker, CsvFilePicker>();
        containerRegistry.RegisterSingleton<INavigator, RegionNavigator>();
        containerRegistry.RegisterSingleton<INotificationService, MessageBoxNotificationService>();
        // Shell が使う VM と OnInitialized の NavigateToDefault を同一インスタンスにする。
        containerRegistry.RegisterSingleton<ShellViewModel>();
        containerRegistry.RegisterForNavigation<NewLineItemView>();
        containerRegistry.RegisterForNavigation<InvoiceCreateView>();
        containerRegistry.RegisterForNavigation<InvoiceListView>();
        containerRegistry.RegisterForNavigation<MonthlyReportView>();
        containerRegistry.RegisterForNavigation<CsvImportView>();
        containerRegistry.RegisterForNavigation<IssuerView>();
        containerRegistry.RegisterForNavigation<CustomerManagementView>();
    }

    // 起動後、ContentRegion に View を流し込む(最小なので固定表示。複数画面ナビは別 issue)。
    protected override void OnInitialized()
    {
        var regionManager = Container.Resolve<IRegionManager>();

        // 自走 UI スモーク(別レーン)。BILLING_UI_SMOKE があるときだけ、描画後に PNG を焼いて自動終了する。
        // base.OnInitialized() で Shell が Show() されるより前に ContentRendered を購読しておく。
        UiSmoke.MaybeArm(this, regionManager);

        base.OnInitialized();

        // 既定タブ(請求書作成)へ初期遷移し、タブの選択状態と表示を一致させる(#0036)。
        Container.Resolve<ShellViewModel>().NavigateToDefault();
    }

    // View(BillingClient.Views)と VM(BillingClient.Core.ViewModels)は名前空間/アセンブリが異なるため、
    // 既定の命名規約では解決できない。ViewModelLocator に明示マップを登録して自動結合させる。
    protected override void ConfigureViewModelLocator()
    {
        base.ConfigureViewModelLocator();
        ViewModelLocationProvider.Register<NewLineItemView, NewLineItemViewModel>();
        ViewModelLocationProvider.Register<InvoiceCreateView, InvoiceCreateViewModel>();
        ViewModelLocationProvider.Register<InvoiceListView, InvoiceListViewModel>();
        ViewModelLocationProvider.Register<MonthlyReportView, MonthlyReportViewModel>();
        ViewModelLocationProvider.Register<CsvImportView, CsvImportViewModel>();
        ViewModelLocationProvider.Register<IssuerView, IssuerViewModel>();
        ViewModelLocationProvider.Register<CustomerManagementView, CustomerManagementViewModel>();
    }
}
