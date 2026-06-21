using System.Diagnostics;
using BillingClient.Core.Services;

namespace BillingClient.Services;

/// <summary>IUrlLauncher の WPF 実装。既定ブラウザで URL を開く(#0020)。</summary>
public sealed class BrowserUrlLauncher : IUrlLauncher
{
    public void Open(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
