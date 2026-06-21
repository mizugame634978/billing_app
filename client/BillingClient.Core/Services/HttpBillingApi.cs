using System.Net.Http.Json;
using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

public sealed class HttpBillingApi(HttpClient http) : IBillingApi
{
    public async Task<List<CustomerDto>> GetCustomersAsync()
    {
        return await http.GetFromJsonAsync<List<CustomerDto>>("/customers") ?? [];
    }

    public Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request) =>
        http.PostAsJsonAsync("/invoices", request)
            .ContinueWith(t => t.Result.EnsureSuccessStatusCode())
            .ContinueWith(t => t.Result.Content.ReadFromJsonAsync<InvoiceCreateResponse>())
            .Unwrap()
            .ContinueWith(t => t.Result ?? throw new InvalidOperationException("Empty response"));
}
