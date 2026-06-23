using System.Collections.ObjectModel;
using Prism.Commands;
using Prism.Mvvm;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>ナビゲーションのタブ1つ(表示名と遷移先 View 名)。</summary>
public sealed class NavItem
{
    public string Title { get; init; } = string.Empty;
    public string ViewName { get; init; } = string.Empty;
}

/// <summary>
/// Shell のタブナビ(#0036)。タブ選択で画面遷移しつつ ActiveViewName を更新し、選択中タブを
/// 視覚的に示せるようにする。画面遷移は INavigator に委譲(Core を UI 非依存に保つ)。
/// </summary>
public sealed class ShellViewModel : BindableBase
{
    private readonly INavigator _navigator;

    public ShellViewModel(INavigator navigator)
    {
        _navigator = navigator;
        Tabs =
        [
            new NavItem { Title = "取引先", ViewName = "CustomerManagementView" },
            new NavItem { Title = "請求書作成", ViewName = "InvoiceCreateView" },
            new NavItem { Title = "請求書一覧", ViewName = "InvoiceListView" },
            new NavItem { Title = "月次集計", ViewName = "MonthlyReportView" },
            new NavItem { Title = "CSV取込", ViewName = "CsvImportView" },
            new NavItem { Title = "発行者設定", ViewName = "IssuerView" },
        ];
        NavigateCommand = new DelegateCommand<string>(Navigate);
        _activeViewName = Tabs[1].ViewName;  // 既定タブ = 請求書作成
    }

    public ObservableCollection<NavItem> Tabs { get; }

    private string _activeViewName;
    public string ActiveViewName
    {
        get => _activeViewName;
        private set => SetProperty(ref _activeViewName, value);
    }

    public DelegateCommand<string> NavigateCommand { get; }

    /// <summary>既定タブへ初期遷移する(起動時に呼ぶ)。</summary>
    public void NavigateToDefault() => Navigate(ActiveViewName);

    private void Navigate(string? viewName)
    {
        if (string.IsNullOrEmpty(viewName)) return;
        _navigator.Navigate(viewName);
        ActiveViewName = viewName;
    }
}
