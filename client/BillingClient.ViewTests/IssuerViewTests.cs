using System.Windows.Controls;
using BillingClient.Core.Services;
using BillingClient.Core.ViewModels;
using BillingClient.Views;
using NSubstitute;
using Xunit;

namespace BillingClient.ViewTests;

/// <summary>
/// 発行者設定画面(IssuerView)のヘッドレス View テスト。
/// ui-smoke の issuer シナリオ相当(#0034)。必須項目の入力で保存ボタンが有効化される
/// (CanSave の UI 反映)ことを裏取りする。
/// </summary>
public class IssuerViewTests
{
    [WpfFact]
    public void Save_disabled_until_required_fields_filled()
    {
        using var ui = ViewHarness.Mount<IssuerView>(new IssuerViewModel(Substitute.For<IBillingApi>()));
        var saveButton = ui.Find<Button>("SaveButton");

        // 必須未入力では保存不可。
        Assert.False(saveButton.IsEnabled);

        // 名称・住所・登録番号を入力 → 保存が有効化。
        ui.Find<TextBox>("NameBox").Text = "結合株式会社";
        ui.Find<TextBox>("AddressBox").Text = "東京都港区1-2-3";
        ui.Find<TextBox>("RegNumberBox").Text = "T1234567890123";
        ui.Pump();

        Assert.True(saveButton.IsEnabled);
    }
}
