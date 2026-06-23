using System.Windows;
using Prism.Regions;

namespace BillingClient.Views;

/// <summary>メインウィンドウ。region のホストと画面遷移のトリガを提供する。</summary>
public partial class Shell : Window
{
    private readonly IRegionManager _regionManager;

    public Shell(IRegionManager regionManager)
    {
        _regionManager = regionManager;
        InitializeComponent();
    }

    private void OnNavigateCustomers(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "CustomerManagementView");
    }

    private void OnNavigateCreate(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "InvoiceCreateView");
    }

    private void OnNavigateList(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "InvoiceListView");
    }

    private void OnNavigateReport(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "MonthlyReportView");
    }

    private void OnNavigateImport(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "CsvImportView");
    }

    private void OnNavigateIssuer(object sender, RoutedEventArgs e)
    {
        _regionManager.RequestNavigate("ContentRegion", "IssuerView");
    }
}
