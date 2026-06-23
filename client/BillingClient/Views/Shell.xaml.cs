using System.Windows;
using BillingClient.Core.ViewModels;

namespace BillingClient.Views;

/// <summary>メインウィンドウ。タブナビ(ShellViewModel)のホスト。遷移ロジックは VM/INavigator 側。</summary>
public partial class Shell : Window
{
    public Shell(ShellViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}
