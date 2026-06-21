using System.Net.Http;
using BillingClient.Core.Services;
using Xunit;

namespace BillingClient.Tests;

public class HttpBillingApiTests
{
    [Fact]
    public void BuildInvoicePrintUrl_combines_base_address_and_path()
    {
        var api = new HttpBillingApi(new HttpClient { BaseAddress = new System.Uri("http://127.0.0.1:8000") });

        // BaseAddress は末尾に / が付与される(Uri 正規化)。
        Assert.Equal("http://127.0.0.1:8000/invoices/7/print", api.BuildInvoicePrintUrl(7));
    }
}
