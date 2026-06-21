using Prism.Commands;
using Prism.Mvvm;

namespace BillingClient.Core.ViewModels;

/// <summary>
/// 請求明細を1行入力するための ViewModel。
/// Prism の <see cref="BindableBase"/> / <see cref="DelegateCommand"/> を使うが WPF には依存しない
/// (Prism.Core は UI 非依存)。ロジックをここに置くことで xUnit で高速・確実に検証できる。
/// 実際の View 配線(region/navigation)は WPF プロジェクト側で行う。
/// </summary>
public sealed class NewLineItemViewModel : BindableBase
{
    private string _description = string.Empty;
    private int _quantity;
    private int _unitPrice;
    private int _amount;

    public NewLineItemViewModel()
    {
        AddCommand = new DelegateCommand(OnAdd, CanAdd)
            .ObservesProperty(() => Description)
            .ObservesProperty(() => Quantity)
            .ObservesProperty(() => UnitPrice);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public int Quantity
    {
        get => _quantity;
        set => SetProperty(ref _quantity, value);
    }

    public int UnitPrice
    {
        get => _unitPrice;
        set => SetProperty(ref _unitPrice, value);
    }

    /// <summary>確定された明細(税抜金額)。テスト・将来の集計のための公開状態。</summary>
    /// <remarks>
    /// UI へ反映させるため、外部からは読み取り専用のまま <see cref="BindableBase.SetProperty"/> で
    /// PropertyChanged を発火する。これが無いと OneWay バインドの表示が更新されない(#0007 で UI
    /// スモークが検出)。
    /// </remarks>
    public int Amount
    {
        get => _amount;
        private set => SetProperty(ref _amount, value);
    }

    public DelegateCommand AddCommand { get; }

    /// <summary>説明が空でなく、数量・単価がともに正のときだけ追加できる。</summary>
    private bool CanAdd() =>
        !string.IsNullOrWhiteSpace(Description) && Quantity > 0 && UnitPrice > 0;

    private void OnAdd() => Amount = Quantity * UnitPrice;
}
