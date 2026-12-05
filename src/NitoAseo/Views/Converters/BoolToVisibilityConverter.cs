using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace NitoAseo.Views.Converters;

/// <summary>true → Visible, false → Collapsed. Con ConverterParameter="Invert" hace lo contrario.</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool flag = value is true;
        if (parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase))
            flag = !flag;

        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
