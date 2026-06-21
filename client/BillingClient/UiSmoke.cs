using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using Prism.Regions;

namespace BillingClient;

/// <summary>
/// 自走 UI スモーク。環境変数 BILLING_UI_SMOKE(after の出力 PNG パス)が設定されているときだけ動く。
/// 実際の Prism 起動パスを通したうえで、画面に操作シナリオ(入力→『追加』クリック)を流し込み、
/// 操作前後を PNG に焼いて結線を assert し自動終了する。人が GUI を触らなくてもエージェントが
/// 「起動 + 対話」の健全性を裏取りできる(PNG を読む + exit code + assert)。
/// デスクトップ依存なので check.ps1 には入れない別レーン(docs/autonomy-harness.md §4)。
/// </summary>
internal static class UiSmoke
{
    public const string EnvVar = "BILLING_UI_SMOKE";

    // 操作シナリオの入力値と期待結果。シナリオを増やすときはここと RunScenario を編集する。
    private const string ScenarioDescription = "テスト商品 A";
    private const int ScenarioQuantity = 3;
    private const int ScenarioUnitPrice = 100;
    private const int ExpectedAmount = ScenarioQuantity * ScenarioUnitPrice; // 300

    /// <summary>環境変数があればスモークを仕掛ける。無ければ通常起動のまま何もしない。</summary>
    public static void MaybeArm(Application app, IRegionManager regionManager)
    {
        var afterPath = Environment.GetEnvironmentVariable(EnvVar);
        if (string.IsNullOrWhiteSpace(afterPath)) return;

        var window = app.MainWindow;
        if (window is null)
        {
            Console.Error.WriteLine("UI-SMOKE: FAILED MainWindow is null");
            app.Shutdown(3);
            return;
        }

        var done = false;
        void Run(string reason)
        {
            if (done) return;
            done = true;
            try
            {
                var view = ResolveView(regionManager);
                SavePng(window, BeforePath(afterPath!));   // 操作前の状態
                RunScenario(view);                          // 入力 → 追加クリック → 検証
                SavePng(window, afterPath!);                // 操作後の状態
                Console.WriteLine($"UI-SMOKE: OK ({reason}) before+after -> {afterPath}");
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UI-SMOKE: FAILED {ex.GetType().Name}: {ex.Message}");
                app.Shutdown(4);
            }
        }

        // 通常はここで動く(描画完了が保証される)。
        window.ContentRendered += (_, _) => Run("ContentRendered");

        // 自走の鉄則: 必ず終わる。ContentRendered が来ない環境でもハングしない保険。
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timer.Tick += (_, _) => { timer.Stop(); Run("timeout"); };
        timer.Start();
    }

    /// <summary>region に View が載り、その DataContext が期待の VM か(疎結合配線の健全性)。</summary>
    private static NewLineItemView ResolveView(IRegionManager regionManager)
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
        return view;
    }

    /// <summary>
    /// 実コントロールを操作して結線を端から端まで検証する:
    /// コントロール→VM(入力反映)、CanExecute の UI 反映、Command 結線(クリック)、VM→コントロール(表示更新)。
    /// </summary>
    private static void RunScenario(NewLineItemView view)
    {
        var descBox = Named<TextBox>(view, "DescriptionBox");
        var qtyBox = Named<TextBox>(view, "QuantityBox");
        var priceBox = Named<TextBox>(view, "UnitPriceBox");
        var addButton = Named<Button>(view, "AddButton");
        var amountRun = Named<Run>(view, "AmountRun");
        var vm = (NewLineItemViewModel)view.DataContext;

        // 初期状態は『追加』が無効(CanAdd の UI 反映)。
        Pump();
        if (addButton.IsEnabled)
            throw new InvalidOperationException("初期状態で『追加』が有効(CanAdd が効いていない)");

        // ユーザ入力をシミュレート(TextBox.Text 設定 → PropertyChanged バインドで VM へ)。
        descBox.Text = ScenarioDescription;
        qtyBox.Text = ScenarioQuantity.ToString();
        priceBox.Text = ScenarioUnitPrice.ToString();
        Pump();

        // 入力が VM に伝わったか(コントロール→VM)。
        if (vm.Description != ScenarioDescription || vm.Quantity != ScenarioQuantity || vm.UnitPrice != ScenarioUnitPrice)
            throw new InvalidOperationException(
                $"入力が VM に伝わっていない: desc='{vm.Description}' qty={vm.Quantity} price={vm.UnitPrice}");

        // 入力後は『追加』が有効化される(CanExecuteChanged の UI 反映)。
        if (!addButton.IsEnabled)
            throw new InvalidOperationException("入力後も『追加』が無効(CanExecuteChanged が UI に反映されていない)");

        // 『追加』を automation 経由で実クリック(Command 結線を検証)。
        Invoke(addButton);
        Pump();

        // 計算結果(VM)。
        if (vm.Amount != ExpectedAmount)
            throw new InvalidOperationException($"Amount 期待 {ExpectedAmount} だが {vm.Amount}");

        // 画面表示(VM→コントロール。Amount が PropertyChanged を出していないと '0' のまま)。
        var shown = amountRun.Text?.Trim();
        if (shown != ExpectedAmount.ToString())
            throw new InvalidOperationException($"表示金額 期待 '{ExpectedAmount}' だが '{shown}'");

        Console.WriteLine(
            $"UI-SMOKE: scenario desc='{ScenarioDescription}' qty={ScenarioQuantity} price={ScenarioUnitPrice} " +
            $"=> amount={vm.Amount} (shown '{shown}')");
    }

    private static T Named<T>(FrameworkElement root, string name) where T : class
    {
        if (root.FindName(name) is T t) return t;
        throw new InvalidOperationException($"名前付き要素が見つからない: {name} ({typeof(T).Name})");
    }

    /// <summary>『追加』ボタンを UI Automation の Invoke パターンで押す(実クリック相当)。</summary>
    private static void Invoke(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        var provider = (IInvokeProvider?)peer.GetPattern(PatternInterface.Invoke)
            ?? throw new InvalidOperationException("Button が Invoke パターンを公開していない");
        provider.Invoke();
    }

    /// <summary>保留中のディスパッチャ処理(バインド更新・CanExecute 再評価)を同期的に流し切る。</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>after のパスから before のパスを導く(末尾 -after を -before に、無ければ -before を付与)。</summary>
    private static string BeforePath(string afterPath)
    {
        var full = Path.GetFullPath(afterPath);
        var dir = Path.GetDirectoryName(full) ?? ".";
        var stem = Path.GetFileNameWithoutExtension(full);
        var ext = Path.GetExtension(full);
        var beforeStem = stem.EndsWith("-after", StringComparison.OrdinalIgnoreCase)
            ? stem[..^"-after".Length] + "-before"
            : stem + "-before";
        return Path.Combine(dir, beforeStem + ext);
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
