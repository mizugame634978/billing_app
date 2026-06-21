using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

public interface IBillingApi
{
    Task<List<CustomerDto>> GetCustomersAsync();
    Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request);
}
