namespace BillingClient.Core.Models;

public class InvoiceCreateRequest
{
    public int CustomerId { get; set; }
    public string IssueDate { get; set; } = string.Empty;
    public List<InvoiceLineRequest> Lines { get; set; } = [];
}
