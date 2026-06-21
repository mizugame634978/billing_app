using System.Collections.Generic;
using System.IO;
using System.Linq;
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
/// 自走 UI スモーク。環境変数 BILLING_UI_SMOKE(成果物ディレクトリ)が設定されているときだけ動く。
/// 実際の Prism 起動パスを通したうえで、各画面の操作シナリオ(入力→クリック→結果表示)を流し込み、
/// 操作前後を PNG に焼いて結線を assert し自動終了する。人が GUI を触らなくても「起動 + 対話」の
/// 健全性を裏取りできる(PNG を読む + exit code + assert)。
///
/// シナリオはレジストリ(<see cref="AllScenarios"/>)で管理する。BILLING_UI_SMOKE_SCENARIO に
/// 名前を渡すと**その1つだけ**実行できる(触った画面だけ回してデグレ確認する運用 — #0008)。
/// 未指定なら登録済み全シナリオを実行する。デスクトップ依存なので check.ps1 には入れない別レーン。
/// 画面を追加したら: View に x:Name を付け、ここに Scenario を1件足す(docs / skill `ui-smoke`)。
/// </summary>
internal static class UiSmoke
{
    public const string EnvVar = "BILLING_UI_SMOKE";                   // 成果物ディレクトリ
    public const string ScenarioEnvVar = "BILLING_UI_SMOKE_SCENARIO"; // 任意: 実行する1シナリオ名

    // 操作シナリオの入力値と期待結果。
    private const string ScenarioDescription = "テスト商品 A";
    private const int ScenarioQuantity = 3;
    private const int ScenarioUnitPrice = 100;
    private const int ExpectedAmount = ScenarioQuantity * ScenarioUnitPrice; // 300

    private sealed record Scenario(string Name, Action<Window, IRegionManager> Run);

    // 画面ごとのシナリオ。画面を増やしたらここに1件追加する(単一の真実の場所)。
    private static readonly IReadOnlyList<Scenario> AllScenarios = new[]
    {
        new Scenario("new-line-item", RunNewLineItemScenario),
    };

    /// <summary>環境変数があればスモークを仕掛ける。無ければ通常起動のまま何もしない。</summary>
    public static void MaybeArm(Application app, IRegionManager regionManager)
    {
        var outDir = Environment.GetEnvironmentVariable(EnvVar);
        if (string.IsNullOrWhiteSpace(outDir)) return;

        var only = Environment.GetEnvironmentVariable(ScenarioEnvVar);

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
                var scenarios = Select(only);
                foreach (var sc in scenarios)
                {
                    SavePng(window, Path.Combine(outDir!, $"{sc.Name}-before.png"));
                    sc.Run(window, regionManager);
                    SavePng(window, Path.Combine(outDir!, $"{sc.Name}-after.png"));
                    Console.WriteLine($"UI-SMOKE: scenario '{sc.Name}' OK");
                }
                Console.WriteLine($"UI-SMOKE: OK ({reason}) {scenarios.Count} scenario(s) -> {outDir}");
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"UI-SMOKE: FAILED {ex.GetType().Name}: {ex.Message}");
                app.Shutdown(4);
            }
        }

        window.ContentRendered += (_, _) => Run("ContentRendered");

        // 自走の鉄則: 必ず終わる。ContentRendered が来ない環境でもハングしない保険。
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        timer.Tick += (_, _) => { timer.Stop(); Run("timeout"); };
        timer.Start();
    }

    /// <summary>実行するシナリオを選ぶ。名前指定があればその1つ、無ければ全部。</summary>
    private static IReadOnlyList<Scenario> Select(string? only)
    {
        if (string.IsNullOrWhiteSpace(only)) return AllScenarios;
        var picked = AllScenarios.FirstOrDefault(
            s => string.Equals(s.Name, only, StringComparison.OrdinalIgnoreCase));
        if (picked is null)
            throw new InvalidOperationException(
                $"不明なシナリオ '{only}'。既知: {string.Join(", ", AllScenarios.Select(s => s.Name))}");
        return new[] { picked };
    }

    // --- シナリオ: 請求明細1行の入力画面 -----------------------------------

    /// <summary>
    /// 実コントロールを操作して結線を端から端まで検証する:
    /// region/VM 結線、コントロール→VM(入力反映)、CanExecute の UI 反映、Command 結線(クリック)、
    /// VM→コントロール(表示更新)。
    /// </summary>
    private static void RunNewLineItemScenario(Window window, IRegionManager regionManager)
    {
        var view = ResolveView<NewLineItemView, NewLineItemViewModel>(regionManager, "ContentRegion");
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

        if (vm.Description != ScenarioDescription || vm.Quantity != ScenarioQuantity || vm.UnitPrice != ScenarioUnitPrice)
            throw new InvalidOperationException(
                $"入力が VM に伝わっていない: desc='{vm.Description}' qty={vm.Quantity} price={vm.UnitPrice}");

        if (!addButton.IsEnabled)
            throw new InvalidOperationException("入力後も『追加』が無効(CanExecuteChanged が UI に反映されていない)");

        Invoke(addButton);
        Pump();

        if (vm.Amount != ExpectedAmount)
            throw new InvalidOperationException($"Amount 期待 {ExpectedAmount} だが {vm.Amount}");

        var shown = amountRun.Text?.Trim();
        if (shown != ExpectedAmount.ToString())
            throw new InvalidOperationException($"表示金額 期待 '{ExpectedAmount}' だが '{shown}'");
    }

    // --- 共通ヘルパ -----------------------------------------------------------

    /// <summary>region に期待の View が載り、その DataContext が期待の VM か(疎結合配線の健全性)。</summary>
    private static TView ResolveView<TView, TViewModel>(IRegionManager regionManager, string regionName)
        where TView : FrameworkElement
    {
        var region = regionManager.Regions[regionName];
        var view = region.Views.OfType<TView>().FirstOrDefault()
            ?? throw new InvalidOperationException($"{regionName} に {typeof(TView).Name} が無い");
        if (view.DataContext is not TViewModel)
            throw new InvalidOperationException(
                $"DataContext が {typeof(TViewModel).Name} でない: {view.DataContext?.GetType().Name ?? "null"}");
        return view;
    }

    private static T Named<T>(FrameworkElement root, string name) where T : class
    {
        if (root.FindName(name) is T t) return t;
        throw new InvalidOperationException($"名前付き要素が見つからない: {name} ({typeof(T).Name})");
    }

    /// <summary>ボタンを UI Automation の Invoke パターンで押す(実クリック相当)。</summary>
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
