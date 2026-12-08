using System.Windows;

namespace ONT_Hacienda_Pro.UI.Converters
{
    /// <summary>
    /// Freezable que reexpone el DataContext a elementos que NO están en el árbol
    /// visual/lógico (p. ej. las columnas de un DataGrid). Se declara como recurso
    /// con Data="{Binding}" y luego las columnas bindean su ItemsSource contra
    /// {Binding Data.XXX, Source={StaticResource ...}}.
    ///
    /// Necesario para que las columnas ComboBox del grid de construcciones (Tipo /
    /// Estado) puedan ver las colecciones del ViewModel, replicando los
    /// DataGridViewComboBoxColumn del legacy (PostProceso.cs:192-194 y 254-257).
    /// </summary>
    public class BindingProxy : Freezable
    {
        protected override Freezable CreateInstanceCore() => new BindingProxy();

        public object Data
        {
            get => GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        public static readonly DependencyProperty DataProperty =
            DependencyProperty.Register(nameof(Data), typeof(object),
                typeof(BindingProxy), new UIPropertyMetadata(null));
    }
}
