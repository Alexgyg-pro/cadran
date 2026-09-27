using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Cadran.Converters;

public class IndentationToMarginConverter : IValueConverter
{
    private const double PixelsParNiveau = 24;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var niveau = value is int n ? n : 0;
        return new Thickness(niveau * PixelsParNiveau, 2, 0, 2);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
