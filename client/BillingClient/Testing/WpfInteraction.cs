using System;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BillingClient.Testing;

/// <summary>
/// WPF の操作・検証プリミティブ(視覚ツリー探索・名前付き要素取得・ボタン実クリック・Dispatcher 同期)。
/// 元は <see cref="UiSmoke"/> に private static で埋まっていたものを、ヘッドレス View テスト
/// (BillingClient.ViewTests)からも使えるよう public に切り出した単一の真実の場所(#0042)。
///
/// ここにあるのは「アプリ起動にも画面表示にも依存しない」操作だけ。STA スレッドと Dispatcher が
/// あれば dotnet test の中でも、実アプリの UI スレッド上でも同じように動く。PNG 出力や region 解決
/// (起動経路に依存する)は UiSmoke 側に残す。
/// </summary>
public static class WpfInteraction
{
    /// <summary>視覚ツリーを深さ優先で辿って最初の T を返す(DataTemplate 内の要素探索用)。</summary>
    public static T? FindVisualChild<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T hit) return hit;
            var nested = FindVisualChild<T>(child);
            if (nested is not null) return nested;
        }
        return null;
    }

    /// <summary>x:Name で要素を取得する。無ければ説明的な例外を投げる(テストの失敗理由が読める)。</summary>
    public static T Find<T>(FrameworkElement root, string name) where T : class
    {
        if (root.FindName(name) is T t) return t;
        throw new InvalidOperationException($"名前付き要素が見つからない: {name} ({typeof(T).Name})");
    }

    /// <summary>ボタンを UI Automation の Invoke パターンで押す(実クリック相当。Command 結線を通す)。</summary>
    public static void Click(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        var provider = (IInvokeProvider?)peer.GetPattern(PatternInterface.Invoke)
            ?? throw new InvalidOperationException("Button が Invoke パターンを公開していない");
        provider.Invoke();
    }

    /// <summary>保留中のディスパッチャ処理(バインド更新・CanExecute 再評価)を同期的に流し切る。</summary>
    public static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>条件が満たされるまでディスパッチャを回す(非同期 API の継続が UI スレッドに戻るのを待つ)。</summary>
    public static void PumpUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = Environment.TickCount + timeoutMs;
        while (!condition() && Environment.TickCount < deadline)
        {
            Pump();
            System.Threading.Thread.Sleep(20);
        }
    }
}
