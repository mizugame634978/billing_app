namespace BillingClient.Core.Services;

/// <summary>
/// 画面遷移の抽象(#0036)。Core を Prism.Wpf(IRegionManager)非依存に保つため、実装は WPF 側に置く。
/// </summary>
public interface INavigator
{
    /// <summary>メイン領域に指定 View を表示する。</summary>
    void Navigate(string viewName);
}
