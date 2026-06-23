using BillingClient.Core.Services;
using Prism.Regions;

namespace BillingClient.Services;

/// <summary>INavigator の WPF 実装。Prism の region navigation で ContentRegion に表示する(#0036)。</summary>
public sealed class RegionNavigator(IRegionManager regionManager) : INavigator
{
    public const string MainRegion = "ContentRegion";

    public void Navigate(string viewName) =>
        regionManager.RequestNavigate(MainRegion, viewName);
}
