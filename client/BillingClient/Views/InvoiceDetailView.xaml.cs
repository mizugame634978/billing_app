using System.Windows.Controls;

namespace BillingClient.Views;

/// <summary>請求書詳細の表示。VM は親から DataContext で渡る(code-behind は空)。</summary>
public partial class InvoiceDetailView : UserControl
{
    public InvoiceDetailView()
    {
        InitializeComponent();
    }
}
