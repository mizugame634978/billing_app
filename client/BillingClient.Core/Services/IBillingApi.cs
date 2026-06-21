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
}
