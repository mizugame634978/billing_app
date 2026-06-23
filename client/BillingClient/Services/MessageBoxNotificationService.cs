using System.Windows;
using BillingClient.Core.Services;

namespace BillingClient.Services;

/// <summary>INotificationService の WPF 実装(#0038)。モーダルの MessageBox で伝える。</summary>
public sealed class MessageBoxNotificationService : INotificationService
{
    public void ShowError(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
}
