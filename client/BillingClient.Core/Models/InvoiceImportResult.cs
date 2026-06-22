namespace BillingClient.Core.Models;

/// <summary>CSV 取込のエラー1件(行番号付き。row=0 は行に紐づかない全体エラー)。</summary>
public class CsvImportError
{
    public int Row { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>明細 CSV 取込の結果。成功なら Invoice、失敗なら行番号付き Errors。</summary>
public class InvoiceImportResult
{
    public InvoiceDto? Invoice { get; set; }
    public IReadOnlyList<CsvImportError> Errors { get; set; } = [];
    public bool Success => Invoice is not null;
}
