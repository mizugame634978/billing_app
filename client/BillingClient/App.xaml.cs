using System.Windows;
using BillingClient.Core.ViewModels;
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

    // region navigation で使う View をコンテナに登録する(#0002 は1画面のみ)。
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<NewLineItemView>();
    }

    // 起動後、ContentRegion に View を流し込む(最小なので固定表示。複数画面ナビは別 issue)。
    protected override void OnInitialized()
    {
        var regionManager = Container.Resolve<IRegionManager>();
        regionManager.RegisterViewWithRegion("ContentRegion", typeof(NewLineItemView));

        // 自走 UI スモーク(別レーン)。BILLING_UI_SMOKE があるときだけ、描画後に PNG を焼いて自動終了する。
        // base.OnInitialized() で Shell が Show() されるより前に ContentRendered を購読しておく。
        UiSmoke.MaybeArm(this, regionManager);

        base.OnInitialized();
    }

    // View(BillingClient.Views)と VM(BillingClient.Core.ViewModels)は名前空間/アセンブリが異なるため、
    // 既定の命名規約では解決できない。ViewModelLocator に明示マップを登録して自動結合させる。
    protected override void ConfigureViewModelLocator()
    {
        base.ConfigureViewModelLocator();
        ViewModelLocationProvider.Register<NewLineItemView, NewLineItemViewModel>();
    }
}
