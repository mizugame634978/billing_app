using Prism.Mvvm;
using BillingClient.Core.Models;

namespace BillingClient.Core.ViewModels;

/// <summary>請求書1件の詳細表示用 VM。InvoiceDto を表示しやすい形で公開する(取引先名は一覧側で解決)。</summary>
public sealed class InvoiceDetailViewModel : BindableBase
{
    public InvoiceDetailViewModel(InvoiceDto invoice, string customerName)
    {
        Invoice = invoice;
        CustomerName = customerName;
    }

    public InvoiceDto Invoice { get; }
    public string CustomerName { get; }

    public int Id => Invoice.Id;
    public string IssueDate => Invoice.IssueDate;
    public IReadOnlyList<InvoiceLineDetail> Lines => Invoice.Lines;
    public InvoiceTotalsDto Totals => Invoice.Totals;
    public IReadOnlyList<TaxBreakdownDto> TaxBreakdown => Invoice.TaxBreakdown;
}
