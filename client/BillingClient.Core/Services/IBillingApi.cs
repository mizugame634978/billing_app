using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

public interface IBillingApi
{
    Task<List<CustomerDto>> GetCustomersAsync();
    Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request);
    Task<List<InvoiceDto>> ListInvoicesAsync(int? customerId = null, string? from = null, string? to = null);
    Task<InvoiceDto> GetInvoiceAsync(int id);
    Task<TaxRatesDto> GetTaxRatesAsync();
    Task<InvoiceDto> AddPaymentAsync(int invoiceId, int amount, string paidAt);
    Task<InvoiceDto> DeletePaymentAsync(int invoiceId, int paymentId);
    Task<List<MonthlyRowDto>> GetMonthlyReportAsync(string from, string to);

    /// <summary>請求書の印刷用 HTML の絶対 URL を組み立てる(ブラウザで開く用、#0020)。</summary>
    string BuildInvoicePrintUrl(int invoiceId);

    /// <summary>明細 CSV を取り込み請求書を作る(#0023)。エラー行があれば作らず Errors を返す。</summary>
    Task<InvoiceImportResult> ImportInvoiceAsync(int customerId, string issueDate, byte[] csv);

    /// <summary>発行者情報を取得する(未設定=null、#0034)。</summary>
    Task<IssuerDto?> GetIssuerAsync();

    /// <summary>発行者情報を設定/更新する(#0034)。形式不正(422)はメッセージ付きで例外。</summary>
    Task SaveIssuerAsync(IssuerDto issuer);

    // --- 取引先 管理(#0035) ---
    Task<CustomerDto> CreateCustomerAsync(string name);
    Task<CustomerDto> UpdateCustomerAsync(int id, string name);
    Task DeleteCustomerAsync(int id);
    Task<CustomerSummaryDto> GetCustomerSummaryAsync(int id);
    Task<CustomerImportResult> ImportCustomersAsync(byte[] csv);
}
