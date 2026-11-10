using System;
using System.Globalization;
using System.Windows.Data;

namespace ONT_Hacienda_Pro.UI.Converters
{
    // Invierte un bool para el checkbox "No Incluir":
    //   Incluir=true  → NoIncluir=false → checkbox sin tildar (la muestra SE incluye)
    //   Incluir=false → NoIncluir=true  → checkbox tildado  (la muestra NO se incluye)
    public class InvertBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b ? !b : value;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b ? !b : value;
    }
}
