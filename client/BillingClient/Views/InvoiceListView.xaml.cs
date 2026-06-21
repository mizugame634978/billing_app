using System.Windows.Controls;

namespace BillingClient.Views;

/// <summary>請求書の一覧+詳細(master-detail)。VM は ViewModelLocator が結合する。</summary>
public partial class InvoiceListView : UserControl
{
    public InvoiceListView()
    {
        InitializeComponent();
    }
}
