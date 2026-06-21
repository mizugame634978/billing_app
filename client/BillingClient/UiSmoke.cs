using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using Prism.Regions;

namespace BillingClient;

/// <summary>
/// 自走 UI スモーク。環境変数 BILLING_UI_SMOKE(出力 PNG パス)が設定されているときだけ動く。
/// 実際の Prism 起動パスを通したうえで Shell の描画結果を PNG に焼き、region/VM の結線を検証して
/// 自動終了する。これにより、人が GUI を目視しなくてもエージェントが起動健全性を裏取りできる
/// (PNG を読む + プロセスの exit code)。デスクトップ依存なので check.ps1 には入れない別レーン。
/// </summary>
internal static class UiSmoke
{
    public const string EnvVar = "BILLING_UI_SMOKE";

    /// <summary>環境変数があればスモークを仕掛ける。無ければ通常起動のまま何もしない。</summary>
    public static void MaybeArm(Application app, IRegionManager regionManager)
    {
        var outPath = Environment.GetEnvironmentVariable(EnvVar);
        if (string.IsNullOrWhiteSpace(outPath)) return;

        var window = app.MainWindow;
        if (window is null)
        {
            Console.Error.WriteLine("UI-SMOKE: FAILED MainWindow is null");
            app.Shutdown(3);
            return;
        }

        var captured = false;
        void Capture(string reason)
        {
            if (captured) return;
            captured = true;
            try
            {
                AssertWiring(regionManager);
                SavePng(window, outPath!);
                Console.WriteLine($"UI-SMOKE: OK ({reason}) -> {outPath}");
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UI-SMOKE: FAILED {ex.GetType().Name}: {ex.Message}");
                app.Shutdown(4);
            }
        }

        // 通常はここで撮る(描画完了が保証される)。
        window.ContentRendered += (_, _) => Capture("ContentRendered");

        // 自走の鉄則: 必ず終わる。ContentRendered が来ない環境でもハングしない保険。
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timer.Tick += (_, _) => { timer.Stop(); Capture("timeout"); };
        timer.Start();
    }

    /// <summary>region に View が載り、その DataContext が期待の VM か(疎結合配線の健全性)。</summary>
    private static void AssertWiring(IRegionManager regionManager)
    {
        var region = regionManager.Regions["ContentRegion"];
        NewLineItemView? view = null;
        foreach (var v in region.Views)
        {
            if (v is NewLineItemView nv) { view = nv; break; }
        }
        if (view is null)
            throw new InvalidOperationException("ContentRegion に NewLineItemView が無い");
        if (view.DataContext is not NewLineItemViewModel)
            throw new InvalidOperationException(
                $"DataContext が NewLineItemViewModel でない: {view.DataContext?.GetType().Name ?? "null"}");
        Console.WriteLine("UI-SMOKE: region=ContentRegion view=NewLineItemView vm=NewLineItemViewModel");
    }

    /// <summary>Shell の視覚ツリーをオフスクリーンで PNG に焼く(画面表示の有無に依存しない)。</summary>
    private static void SavePng(Window window, string path)
    {
        var w = (int)Math.Ceiling(window.ActualWidth > 0 ? window.ActualWidth : window.Width);
        var h = (int)Math.Ceiling(window.ActualHeight > 0 ? window.ActualHeight : window.Height);
        var rtb = new RenderTargetBitmap(Math.Max(w, 1), Math.Max(h, 1), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(window);

        var full = Path.GetFullPath(path);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(full);
        encoder.Save(fs);
    }
}
