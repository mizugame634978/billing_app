namespace BillingClient.Core.Models;

/// <summary>取引先サマリ(GET /customers/{id}/summary、#0035)。</summary>
public class CustomerSummaryDto
{
    public int InvoiceCount { get; set; }
    public int BilledTotal { get; set; }
    public int Outstanding { get; set; }
}

/// <summary>取引先 CSV 取込の結果(部分成功)。登録できた件数とエラー行。</summary>
public class CustomerImportResult
{
    public IReadOnlyList<CustomerDto> Imported { get; set; } = [];
    public IReadOnlyList<CsvImportError> Errors { get; set; } = [];
}
