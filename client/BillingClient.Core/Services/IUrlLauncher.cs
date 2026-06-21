namespace BillingClient.Core.Services;

/// <summary>
/// 外部 URL を開く副作用の抽象(既定ブラウザ起動など)。
/// Core を UI/プラットフォーム非依存に保つため、実装(Process.Start 等)は WPF 側に置く(#0020)。
/// </summary>
public interface IUrlLauncher
{
    void Open(string url);
}
