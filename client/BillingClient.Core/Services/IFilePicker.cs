namespace BillingClient.Core.Services;

/// <summary>選択された CSV ファイル(名前と中身)。</summary>
public sealed class PickedFile
{
    public string Name { get; init; } = string.Empty;
    public byte[] Content { get; init; } = [];
}

/// <summary>
/// CSV ファイル選択の抽象(#0023)。実ダイアログ(OpenFileDialog)+ ファイル読込は WPF 側に置き、
/// Core を UI/ファイルシステム非依存に保つ(テストはモックで中身を注入)。
/// </summary>
public interface IFilePicker
{
    /// <summary>CSV を選ばせ、中身を返す。キャンセル時は null。</summary>
    PickedFile? PickCsv();
}
