using System.Text.Json;

namespace BillingClient.Core.Services;

/// <summary>
/// API との JSON 変換オプション。サーバ(FastAPI/pydantic)は snake_case
/// (customer_id, unit_price, tax_breakdown ...)なので、C# の PascalCase プロパティと
/// 相互変換するため snake_case ポリシーを使う。送信(リクエスト)・受信(レスポンス)の両方に適用。
/// これが無いと #0009 の HttpBillingApi はフィールドが一致せず実サーバで壊れる(契約テストで担保)。
/// </summary>
public static class BillingJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower,
    };
}
