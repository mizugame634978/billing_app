using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BillingClient.Testing;

namespace BillingClient.ViewTests;

/// <summary>
/// ヘッドレス View テストのマウント基盤(WPF版 React Testing Library の render() 相当 — #0042)。
///
/// アプリ(Prism)を起動せず・画面に出さず、単一の View をその場で生成して DataContext(=テスト用 VM)を
/// 結び、テンプレートを実体化する。これで XAML バインド・CanExecute の UI 反映・双方向書き戻し・
/// master-detail のテンプレート結線を、dotnet test の中で秒オーダーに検証できる。
///
/// 実行は STA スレッドが要る(WPF の制約)。各テストは Xunit.StaFact の [WpfFact] を付ける。
/// 操作・探索プリミティブは <see cref="WpfInteraction"/>(UiSmoke と共有)に委譲する。
/// </summary>
public static class ViewHarness
{
    /// <summary>
    /// View を生成し、<paramref name="viewModel"/> を DataContext に明示設定してマウントする。
    /// AutoWireViewModel には依存しない(テスト側が VM を完全に組み立てて注入する)。
    /// </summary>
    public static MountedView<TView> Mount<TView>(object viewModel) where TView : FrameworkElement, new()
    {
        var view = new TView { DataContext = viewModel };
        var mounted = new MountedView<TView>(view);
        mounted.Realize(); // テンプレート/レイアウトを実体化(ComboBox/ListView の項目生成・バインド評価)
        return mounted;
    }
}

/// <summary>マウント済み View のハンドル。要素取得・実クリック・Dispatcher 同期を提供する。</summary>
public sealed class MountedView<TView> : IDisposable where TView : FrameworkElement
{
    // 実シェル相当の論理サイズ。Window には載せない: 未表示の Window は hwnd に紐づくまで
    // コンテンツをレイアウトせず、ContentControl/ItemsControl の DataTemplate が実体化しない。
    // UserControl を直接 Measure/Arrange すれば、デスクトップ非依存で視覚ツリーまで生成できる。
    private static readonly Size LayoutSize = new(1024, 768);

    public TView View { get; }

    internal MountedView(TView view)
    {
        View = view;
    }

    /// <summary>x:Name で要素を取得する(無ければ説明的な例外)。</summary>
    public T Find<T>(string name) where T : class => WpfInteraction.Find<T>(View, name);

    /// <summary>View の視覚ツリーから最初の T を深さ優先で探す(DataTemplate 内の子 View 探索用)。</summary>
    public T? FindChild<T>() where T : DependencyObject => WpfInteraction.FindVisualChild<T>(View);

    /// <summary>ボタンを Invoke パターンで実クリックする(Command 結線を通す)。</summary>
    public void Click(Button button) => WpfInteraction.Click(button);

    /// <summary>保留中のディスパッチャ処理(バインド更新・CanExecute 再評価)を流し切る。</summary>
    public void Pump() => WpfInteraction.Pump();

    /// <summary>条件が満たされるまでディスパッチャを回す(非同期 API の継続待ち)。</summary>
    public void PumpUntil(Func<bool> condition, int timeoutMs = 5000) => WpfInteraction.PumpUntil(condition, timeoutMs);

    /// <summary>
    /// レイアウトと描画を1回流してテンプレートを実体化する。画面表示には依存しない(オフスクリーン)。
    /// ComboBox/ListView の ItemContainer 生成や master-detail の DataTemplate 展開はこの描画パスで起きる。
    /// </summary>
    public void Realize()
    {
        View.Measure(LayoutSize);
        View.Arrange(new Rect(new Point(), LayoutSize));
        View.UpdateLayout();

        // RenderTargetBitmap.Render は完全な描画パスを強制し、ContentPresenter の DataTemplate 展開や
        // ItemContainer 生成・バインド評価まで確実に走らせる(オフスクリーン・画面表示に依存しない)。
        var rtb = new RenderTargetBitmap(
            (int)LayoutSize.Width, (int)LayoutSize.Height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(View);
        Pump();
    }

    public void Dispose()
    {
        // 未表示・ウィンドウ無しなので明示的な破棄は不要(GC に委ねる)。
    }
}
