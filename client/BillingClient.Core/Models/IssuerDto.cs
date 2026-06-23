namespace BillingClient.Core.Models;

/// <summary>発行者(自社)情報。GET/PUT /issuer に対応(#0034)。</summary>
public class IssuerDto
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string RegistrationNumber { get; set; } = string.Empty;
}
