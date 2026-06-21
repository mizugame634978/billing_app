using System.Windows.Controls;

namespace BillingClient.Views;

/// <summary>請求明細1行の入力 View。VM は ViewModelLocator が自動結合する(code-behind は空)。</summary>
public partial class NewLineItemView : UserControl
{
    public NewLineItemView()
    {
        InitializeComponent();
    }
}
