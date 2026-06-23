namespace BillingClient.Core.Services;

/// <summary>
/// 重要なメッセージをモーダルで伝える抽象(#0038)。生 JSON をブラウザに出すような不親切を避ける。
/// Core を UI 非依存に保つため、実装(MessageBox 等)は WPF 側に置く。
/// </summary>
public interface INotificationService
{
    void ShowError(string title, string message);
}
