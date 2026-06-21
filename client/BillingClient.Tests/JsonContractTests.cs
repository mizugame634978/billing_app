using System.Text.Json;
using BillingClient.Core.Models;
using BillingClient.Core.Services;
using Xunit;

namespace BillingClient.Tests;

/// <summary>
/// サーバ(FastAPI/pydantic, snake_case)と C# DTO(PascalCase)の JSON 契約を、実サーバ無しで固定する。
/// HttpBillingApi が使う BillingJson.Options で代表的なペイロードを往復させ、フィールドが一致することを
/// 確認する(#0009 の HTTP マッピングは実機未検証だったため、ここで snake_case 対応を担保する)。
/// </summary>
public class JsonContractTests
{
    [Fact]
    public void Deserialize_invoice_maps_snake_case_fields()
    {
        // サーバの InvoiceOut と同じ形(snake_case)。
        const string json = """
        {
          "id": 1,
          "customer_id": 2,
          "issue_date": "2026-06-21",
          "lines": [
            {"description": "商品X", "quantity": 3, "unit_price": 1000, "tax_rate": 0.1, "amount": 3000}
          ],
          "totals": {"subtotal": 3000, "tax": 300, "total": 3300},
          "tax_breakdown": [{"tax_rate": 0.1, "taxable": 3000, "tax": 300}]
        }
        """;

        var inv = JsonSerializer.Deserialize<InvoiceDto>(json, BillingJson.Options)!;

        Assert.Equal(1, inv.Id);
        Assert.Equal(2, inv.CustomerId);
        Assert.Equal("2026-06-21", inv.IssueDate);
        Assert.Single(inv.Lines);
        Assert.Equal(1000, inv.Lines[0].UnitPrice);
        Assert.Equal(3000, inv.Lines[0].Amount);
        Assert.Equal(3300, inv.Totals.Total);
        Assert.Single(inv.TaxBreakdown);
        Assert.Equal(3000, inv.TaxBreakdown[0].Taxable);
    }

    [Fact]
    public void Serialize_invoice_create_request_uses_snake_case()
    {
        var req = new InvoiceCreateRequest
        {
            CustomerId = 7,
            IssueDate = "2026-06-21",
            Lines = [new InvoiceLineRequest { Description = "A", Quantity = 1, UnitPrice = 100, TaxRate = 0.1 }],
        };

        var json = JsonSerializer.Serialize(req, BillingJson.Options);

        // サーバが期待するキー(snake_case)になっていること。
        Assert.Contains("\"customer_id\"", json);
        Assert.Contains("\"unit_price\"", json);
        Assert.DoesNotContain("customerId", json);
    }
}
