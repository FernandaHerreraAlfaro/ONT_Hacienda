using System;
using System.Globalization;
using System.Windows.Data;

namespace ONT_Hacienda_Pro.UI.Converters
{
    // Converter para RadioButtons en MVVM.
    // Compara el valor del binding con el ConverterParameter.
    // ConvertBack: si IsChecked=true, asigna ConverterParameter al binding.
    //
    // Uso en XAML:
    //   <RadioButton IsChecked="{Binding TipoZonaSeleccionado,
    //       Converter={StaticResource StringEqualsConverter},
    //       ConverterParameter='2 - Rural'}"/>
    public class StringEqualsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value?.ToString() == parameter?.ToString();

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => (value is bool b && b) ? parameter?.ToString() : Binding.DoNothing;
    }
}
