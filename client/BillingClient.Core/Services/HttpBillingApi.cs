using System.Net.Http.Json;
using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

/// <summary>IBillingApi の HTTP 実装。snake_case 変換は BillingJson.Options に集約。</summary>
public sealed class HttpBillingApi(HttpClient http) : IBillingApi
{
    public async Task<List<CustomerDto>> GetCustomersAsync() =>
        await http.GetFromJsonAsync<List<CustomerDto>>("/customers", BillingJson.Options) ?? [];

    public async Task<List<InvoiceDto>> ListInvoicesAsync() =>
        await http.GetFromJsonAsync<List<InvoiceDto>>("/invoices", BillingJson.Options) ?? [];

    public async Task<InvoiceDto> GetInvoiceAsync(int id) =>
        await http.GetFromJsonAsync<InvoiceDto>($"/invoices/{id}", BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");

    public async Task<TaxRatesDto> GetTaxRatesAsync() =>
        await http.GetFromJsonAsync<TaxRatesDto>("/tax-rates", BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");

    public string BuildInvoicePrintUrl(int invoiceId) =>
        $"{http.BaseAddress}invoices/{invoiceId}/print";

    public async Task<List<MonthlyRowDto>> GetMonthlyReportAsync(string from, string to) =>
        await http.GetFromJsonAsync<List<MonthlyRowDto>>(
            $"/reports/monthly?from={Uri.EscapeDataString(from)}&to={Uri.EscapeDataString(to)}",
            BillingJson.Options) ?? [];

    public async Task<InvoiceDto> AddPaymentAsync(int invoiceId, int amount, string paidAt)
    {
        var body = new { amount, paid_at = paidAt };
        var res = await http.PostAsJsonAsync($"/invoices/{invoiceId}/payments", body, BillingJson.Options);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<InvoiceDto>(BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");
    }

    public async Task<InvoiceCreateResponse> CreateInvoiceAsync(InvoiceCreateRequest request)
    {
        var res = await http.PostAsJsonAsync("/invoices", request, BillingJson.Options);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<InvoiceCreateResponse>(BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");
    }
}
