using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BillingClient.Core.Models;

namespace BillingClient.Core.Services;

/// <summary>IBillingApi の HTTP 実装。snake_case 変換は BillingJson.Options に集約。</summary>
public sealed class HttpBillingApi(HttpClient http) : IBillingApi
{
    public async Task<List<CustomerDto>> GetCustomersAsync() =>
        await http.GetFromJsonAsync<List<CustomerDto>>("/customers", BillingJson.Options) ?? [];

    public async Task<List<InvoiceDto>> ListInvoicesAsync(int? customerId = null, string? from = null, string? to = null)
    {
        var q = new List<string>();
        if (customerId is not null) q.Add($"customer_id={customerId}");
        if (!string.IsNullOrWhiteSpace(from)) q.Add($"from={Uri.EscapeDataString(from)}");
        if (!string.IsNullOrWhiteSpace(to)) q.Add($"to={Uri.EscapeDataString(to)}");
        var url = "/invoices" + (q.Count > 0 ? "?" + string.Join("&", q) : "");
        return await http.GetFromJsonAsync<List<InvoiceDto>>(url, BillingJson.Options) ?? [];
    }

    public async Task<InvoiceDto> GetInvoiceAsync(int id) =>
        await http.GetFromJsonAsync<InvoiceDto>($"/invoices/{id}", BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");

    public async Task<TaxRatesDto> GetTaxRatesAsync() =>
        await http.GetFromJsonAsync<TaxRatesDto>("/tax-rates", BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");

    public async Task<IssuerDto?> GetIssuerAsync()
    {
        var res = await http.GetAsync("/issuer");
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;  // 未設定はエラーでなく null
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<IssuerDto>(BillingJson.Options);
    }

    public async Task SaveIssuerAsync(IssuerDto issuer)
    {
        var res = await http.PutAsJsonAsync("/issuer", issuer, BillingJson.Options);
        if (res.IsSuccessStatusCode) return;
        // 422 等はサーバの detail メッセージ(登録番号形式不正など)を例外に載せて見せる。
        var detail = await TryReadDetailAsync(res);
        throw new InvalidOperationException(detail ?? $"発行者の保存に失敗しました (HTTP {(int)res.StatusCode})");
    }

    public async Task<CustomerDto> CreateCustomerAsync(string name)
    {
        var res = await http.PostAsJsonAsync("/customers", new { name }, BillingJson.Options);
        await EnsureOkAsync(res, "取引先の登録に失敗しました");
        return await res.Content.ReadFromJsonAsync<CustomerDto>(BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");
    }

    public async Task<CustomerDto> UpdateCustomerAsync(int id, string name)
    {
        var res = await http.PutAsJsonAsync($"/customers/{id}", new { name }, BillingJson.Options);
        await EnsureOkAsync(res, "取引先の更新に失敗しました");
        return await res.Content.ReadFromJsonAsync<CustomerDto>(BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");
    }

    public async Task DeleteCustomerAsync(int id)
    {
        var res = await http.DeleteAsync($"/customers/{id}");
        await EnsureOkAsync(res, "取引先の削除に失敗しました");
    }

    public async Task<CustomerSummaryDto> GetCustomerSummaryAsync(int id) =>
        await http.GetFromJsonAsync<CustomerSummaryDto>($"/customers/{id}/summary", BillingJson.Options)
            ?? throw new InvalidOperationException("Empty response");

    public async Task<CustomerImportResult> ImportCustomersAsync(byte[] csv)
    {
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(csv);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "customers.csv");

        var res = await http.PostAsync("/customers/import", form);
        await EnsureOkAsync(res, "取引先 CSV の取込に失敗しました");
        var dto = await res.Content.ReadFromJsonAsync<CustomerImportApiResult>(BillingJson.Options)
            ?? new CustomerImportApiResult();
        return new CustomerImportResult { Imported = dto.Imported, Errors = dto.Errors };
    }

    // /customers/import の生レスポンス形(snake_case で imported/errors)。
    private sealed class CustomerImportApiResult
    {
        public List<CustomerDto> Imported { get; set; } = [];
        public List<CsvImportError> Errors { get; set; } = [];
    }

    private static async Task EnsureOkAsync(HttpResponseMessage res, string fallback)
    {
        if (res.IsSuccessStatusCode) return;
        var detail = await TryReadDetailAsync(res);
        throw new InvalidOperationException(detail ?? $"{fallback} (HTTP {(int)res.StatusCode})");
    }

    private static async Task<string?> TryReadDetailAsync(HttpResponseMessage res)
    {
        try
        {
            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String)
                return d.GetString();
        }
        catch { }
        return null;
    }

    public string BuildInvoicePrintUrl(int invoiceId) =>
        $"{http.BaseAddress}invoices/{invoiceId}/print";

    public async Task<InvoiceImportResult> ImportInvoiceAsync(int customerId, string issueDate, byte[] csv)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(customerId.ToString()), "customer_id" },
            { new StringContent(issueDate), "issue_date" },
        };
        var fileContent = new ByteArrayContent(csv);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        form.Add(fileContent, "file", "import.csv");

        var res = await http.PostAsync("/invoices/import", form);
        if (res.IsSuccessStatusCode)
        {
            var inv = await res.Content.ReadFromJsonAsync<InvoiceDto>(BillingJson.Options)
                ?? throw new InvalidOperationException("Empty response");
            return new InvoiceImportResult { Invoice = inv };
        }

        // 422 はエラー行を行単位で取り出す。detail は {message, errors:[...]} または文字列。
        if ((int)res.StatusCode == 422)
            return new InvoiceImportResult { Errors = await ParseErrorsAsync(res) };

        res.EnsureSuccessStatusCode();  // 400 等はそのまま例外(汎用エラー表示へ)
        throw new InvalidOperationException("unreachable");
    }

    private static async Task<List<CsvImportError>> ParseErrorsAsync(HttpResponseMessage res)
    {
        var raw = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);
        var detail = doc.RootElement.GetProperty("detail");
        if (detail.ValueKind == JsonValueKind.Object
            && detail.TryGetProperty("errors", out var errs))
        {
            return errs.Deserialize<List<CsvImportError>>(BillingJson.Options) ?? [];
        }
        // 文字列 detail(例: 明細0件)は行に紐づかない全体エラーとして1件返す。
        return [new CsvImportError { Row = 0, Message = detail.ToString() }];
    }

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

    public async Task<InvoiceDto> DeletePaymentAsync(int invoiceId, int paymentId)
    {
        var res = await http.DeleteAsync($"/invoices/{invoiceId}/payments/{paymentId}");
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
