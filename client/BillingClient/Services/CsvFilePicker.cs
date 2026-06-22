using System.IO;
using BillingClient.Core.Services;
using Microsoft.Win32;

namespace BillingClient.Services;

/// <summary>IFilePicker の WPF 実装。OpenFileDialog で CSV を選び中身を読む(#0023)。</summary>
public sealed class CsvFilePicker : IFilePicker
{
    public PickedFile? PickCsv()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "CSV ファイル (*.csv)|*.csv|すべてのファイル (*.*)|*.*",
            Title = "取り込む明細 CSV を選択",
        };
        if (dialog.ShowDialog() != true)
            return null;

        return new PickedFile
        {
            Name = Path.GetFileName(dialog.FileName),
            Content = File.ReadAllBytes(dialog.FileName),
        };
    }
}
