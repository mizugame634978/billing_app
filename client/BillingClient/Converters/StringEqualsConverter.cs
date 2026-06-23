using System.Globalization;
using System.Windows.Data;

namespace BillingClient.Converters;

/// <summary>2値(ActiveViewName と各タブの ViewName)が等しいかを bool で返す(タブ選択状態、#0036)。</summary>
public sealed class StringEqualsConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2) return false;
        return Equals(values[0], values[1]);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
