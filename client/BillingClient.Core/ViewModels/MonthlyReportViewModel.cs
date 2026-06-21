using System.Collections.ObjectModel;
using Prism.Commands;
using BillingClient.Core.Models;
using BillingClient.Core.Services;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 月次集計ダッシュボード(#0019)。期間を指定して GET /reports/monthly を読み、月別行を表示する。
/// 既定期間は当年の1/1〜12/31。ロジックは UI 非依存で、IBillingApi をモックしてテストする。
/// </summary>
public sealed class MonthlyReportViewModel : ViewModelBase
{
    private readonly IBillingApi _api;

    public MonthlyReportViewModel(IBillingApi api)
    {
        _api = api;
        var year = DateTime.Now.Year;
        _fromInput = $"{year}-01-01";
        _toInput = $"{year}-12-31";
        Rows = [];
        LoadCommand = new DelegateCommand(async () => await LoadAsync(), CanLoad)
            .ObservesProperty(() => FromInput)
            .ObservesProperty(() => ToInput);
    }

    private string _fromInput;
    public string FromInput
    {
        get => _fromInput;
        set => SetProperty(ref _fromInput, value);
    }

    private string _toInput;
    public string ToInput
    {
        get => _toInput;
        set => SetProperty(ref _toInput, value);
    }

    public ObservableCollection<MonthlyRowDto> Rows { get; }

    public DelegateCommand LoadCommand { get; }

    private bool CanLoad() =>
        !string.IsNullOrWhiteSpace(FromInput) && !string.IsNullOrWhiteSpace(ToInput);

    public Task LoadAsync() =>
        RunGuardedAsync(
            async () =>
            {
                var rows = await _api.GetMonthlyReportAsync(FromInput, ToInput);
                Rows.Clear();
                foreach (var r in rows)
                    Rows.Add(r);
            },
            "月次集計の取得に失敗しました");

    // UI スモーク用シーム(サーバ非依存で表を描画するため)。
    public void SetRowsForTesting(IEnumerable<MonthlyRowDto> rows)
    {
        Rows.Clear();
        foreach (var r in rows) Rows.Add(r);
    }
}
