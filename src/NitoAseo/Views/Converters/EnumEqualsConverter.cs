using System;
using System.Globalization;
using System.Windows.Data;

namespace NitoAseo.Views.Converters;

/// <summary>
/// Enlaza un enum a un grupo de RadioButton:
/// IsChecked="{Binding ThemeMode, Converter={StaticResource EnumEquals}, ConverterParameter=Dark}".
/// </summary>
public sealed class EnumEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null && parameter is string name && string.Equals(value.ToString(), name, StringComparison.Ordinal);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true && parameter is string name
            ? Enum.Parse(targetType, name)
            : Binding.DoNothing;
}
