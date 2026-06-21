using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

public interface IBillingApi
{
    Task<List<CustomerDto>> GetCustomersAsync();
    Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request);
    Task<List<InvoiceDto>> ListInvoicesAsync();
    Task<InvoiceDto> GetInvoiceAsync(int id);
    Task<TaxRatesDto> GetTaxRatesAsync();
    Task<InvoiceDto> AddPaymentAsync(int invoiceId, int amount, string paidAt);
    Task<List<MonthlyRowDto>> GetMonthlyReportAsync(string from, string to);

    /// <summary>請求書の印刷用 HTML の絶対 URL を組み立てる(ブラウザで開く用、#0020)。</summary>
    string BuildInvoicePrintUrl(int invoiceId);
}
