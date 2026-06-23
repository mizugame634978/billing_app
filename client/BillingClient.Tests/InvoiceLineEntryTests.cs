using BillingClient.Core.ViewModels;
using Xunit;

namespace BillingClient.Tests;

public class InvoiceLineEntryTests
{
    [Fact]
    public void Invalid_quantity_sets_error_message_and_keeps_value()
    {
        var entry = new InvoiceLineEntry();
        entry.QuantityInput = "abc";

        Assert.True(entry.HasQuantityError);
        Assert.False(string.IsNullOrEmpty(entry.QuantityError));
        Assert.Equal(0, entry.Quantity);  // 不正時は正本を更新しない
    }

    [Fact]
    public void Negative_quantity_is_rejected()
    {
        var entry = new InvoiceLineEntry();
        entry.QuantityInput = "-3";
        Assert.True(entry.HasQuantityError);
    }

    [Fact]
    public void Valid_quantity_clears_error_and_updates_value()
    {
        var entry = new InvoiceLineEntry();
        entry.QuantityInput = "abc";
        Assert.True(entry.HasQuantityError);

        entry.QuantityInput = "5";
        Assert.False(entry.HasQuantityError);
        Assert.Equal(5, entry.Quantity);
    }

    [Fact]
    public void Invalid_unit_price_sets_error()
    {
        var entry = new InvoiceLineEntry();
        entry.UnitPriceInput = "1.5";  // 整数でない
        Assert.True(entry.HasUnitPriceError);

        entry.UnitPriceInput = "1000";
        Assert.False(entry.HasUnitPriceError);
        Assert.Equal(1000, entry.UnitPrice);
        Assert.Equal(0, entry.Amount);  // 数量 0 のまま
    }
}
