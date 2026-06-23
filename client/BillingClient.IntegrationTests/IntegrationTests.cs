using System.Net.Http.Json;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.IntegrationTests;

/// <summary>
/// クライアントの HttpBillingApi ↔ 実 FastAPI の end-to-end(#0021)。
/// snake_case 往復・合計/内訳・入金状況・印刷 HTML を実 HTTP で裏取りする(別レーン)。
/// </summary>
public class IntegrationTests : IClassFixture<ServerFixture>
{
    private readonly ServerFixture _fx;
    private readonly HttpBillingApi _api;

    public IntegrationTests(ServerFixture fx)
    {
        _fx = fx;
        _api = new HttpBillingApi(new HttpClient { BaseAddress = new Uri(_fx.BaseUrl) });
    }

    private async Task<int> SeedCustomerAsync(string name)
    {
        var res = await _fx.Client.PostAsJsonAsync("/customers", new { name }, BillingJson.Options);
        res.EnsureSuccessStatusCode();
        var dto = await res.Content.ReadFromJsonAsync<CustomerDto>(BillingJson.Options);
        return dto!.Id;
    }

    private static InvoiceCreateRequest Request(int customerId) => new()
    {
        CustomerId = customerId,
        IssueDate = "2026-06-22",
        Lines =
        [
            new InvoiceLineRequest { Description = "標準品", Quantity = 1, UnitPrice = 1050, TaxRate = 0.10 },
            new InvoiceLineRequest { Description = "軽減品", Quantity = 1, UnitPrice = 1050, TaxRate = 0.08 },
        ],
    };

    [Fact]
    public async Task TaxRates_roundtrip()
    {
        var rates = await _api.GetTaxRatesAsync();
        Assert.Equal(0.10, rates.Default);
        Assert.Contains(0.10, rates.Rates);
        Assert.Contains(0.08, rates.Rates);
    }

    [Fact]
    public async Task Create_then_get_invoice_totals_breakdown_status()
    {
        var cid = await SeedCustomerAsync("結合テスト商事");
        var created = await _api.CreateInvoiceAsync(Request(cid));

        var got = await _api.GetInvoiceAsync(created.Id);
        // snake_case 往復 + 税率ごとに1回端数処理(10%→105, 8%→84)
        Assert.Equal(2100, got.Totals.Subtotal);
        Assert.Equal(189, got.Totals.Tax);
        Assert.Equal(2289, got.Totals.Total);
        Assert.Equal(2, got.TaxBreakdown.Count);
        // 新規は未収・残高=税込
        Assert.Equal("unpaid", got.Status);
        Assert.Equal(2289, got.Balance);
    }

    [Fact]
    public async Task Payment_transitions_balance_and_status()
    {
        var cid = await SeedCustomerAsync("入金テスト");
        var inv = await _api.CreateInvoiceAsync(Request(cid));

        var afterPartial = await _api.AddPaymentAsync(inv.Id, 1000, "2026-06-22");
        Assert.Equal("partial", afterPartial.Status);
        Assert.Equal(1289, afterPartial.Balance);

        var afterFull = await _api.AddPaymentAsync(inv.Id, 1289, "2026-06-23");
        Assert.Equal("paid", afterFull.Status);
        Assert.Equal(0, afterFull.Balance);
    }

    [Fact]
    public async Task Delete_payment_restores_balance()
    {
        var cid = await SeedCustomerAsync("取消テスト");
        var inv = await _api.CreateInvoiceAsync(Request(cid));
        var afterPay = await _api.AddPaymentAsync(inv.Id, 1000, "2026-06-22");
        Assert.Single(afterPay.Payments);  // #0039: 入金明細が含まれる

        var paymentId = afterPay.Payments[0].Id;
        var afterDelete = await _api.DeletePaymentAsync(inv.Id, paymentId);
        Assert.Equal("unpaid", afterDelete.Status);
        Assert.Equal(2289, afterDelete.Balance);
        Assert.Empty(afterDelete.Payments);
    }

    [Fact]
    public async Task List_contains_created_invoice()
    {
        var cid = await SeedCustomerAsync("一覧テスト");
        var inv = await _api.CreateInvoiceAsync(Request(cid));

        var list = await _api.ListInvoicesAsync();
        Assert.Contains(list, i => i.Id == inv.Id);
    }

    [Fact]
    public async Task Csv_import_success_and_row_errors()
    {
        var cid = await SeedCustomerAsync("CSV取込先");
        var header = "description,quantity,unit_price,tax_rate";

        // 成功: 全行妥当
        var okCsv = System.Text.Encoding.UTF8.GetBytes($"{header}\n商品A,1,1050,0.10\n商品B,1,1050,0.08\n");
        var ok = await _api.ImportInvoiceAsync(cid, "2026-06-22", okCsv);
        Assert.True(ok.Success);
        Assert.Equal(2289, ok.Invoice!.Totals.Total);

        // エラー行: 3行目 description 欠落 → 作成されず行番号付きで返る
        var ngCsv = System.Text.Encoding.UTF8.GetBytes($"{header}\n良い,1,100,0.10\n,1,100,0.10\n");
        var ng = await _api.ImportInvoiceAsync(cid, "2026-06-22", ngCsv);
        Assert.False(ng.Success);
        Assert.Contains(ng.Errors, e => e.Row == 3);
    }

    [Fact]
    public async Task Print_html_contains_required_fields()
    {
        // 印刷には発行者が必要(#0015)。先に設定。
        var issuer = new { name = "結合株式会社", address = "東京都港区9-9-9", registration_number = "T9876543210123" };
        (await _fx.Client.PutAsJsonAsync("/issuer", issuer, BillingJson.Options)).EnsureSuccessStatusCode();

        var cid = await SeedCustomerAsync("印刷先");
        var inv = await _api.CreateInvoiceAsync(Request(cid));

        var url = _api.BuildInvoicePrintUrl(inv.Id);
        Assert.Equal($"{_fx.BaseUrl}/invoices/{inv.Id}/print", url);

        using var raw = new HttpClient();
        var res = await raw.GetAsync(url);
        res.EnsureSuccessStatusCode();
        Assert.StartsWith("text/html", res.Content.Headers.ContentType!.MediaType);
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("T9876543210123", html);  // 登録番号
        Assert.Contains("印刷先", html);            // 取引先名
        Assert.Contains("2289", html);             // 税込合計
    }
}
