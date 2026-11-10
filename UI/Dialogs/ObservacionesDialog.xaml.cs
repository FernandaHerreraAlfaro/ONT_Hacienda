using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace ONT_Hacienda_Pro.UI.Dialogs
{
    public partial class ObservacionesDialog : Window
    {
        public ObservableCollection<ObservacionRow> Filas { get; } = new();

        // Resultado: texto concatenado de las observaciones marcadas
        public string TextoConcatenado { get; private set; } = "";

        public ObservacionesDialog()
        {
            InitializeComponent();
            DgvObservaciones.ItemsSource = Filas;
            // Carga inicial con "S" (radio Singular ya está IsChecked=True)
            Loaded += async (_, _) => await CargarAsync("S");
        }

        private async void OnTipoChanged(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            string tipo = RbnSingular.IsChecked == true ? "S" : "P";
            await CargarAsync(tipo);
        }

        private async System.Threading.Tasks.Task CargarAsync(string tipo)
        {
            try
            {
                TxtMensaje.Text = "Cargando...";
                Filas.Clear();

                var gdb = await AppDbContext.TryObtenerConexionAsync();
                if (gdb == null)
                {
                    TxtMensaje.Text = "Mapa no disponible.";
                    return;
                }

                var repo = new RepositorioCatalogos(gdb);
                var lista = await repo.ObtenerObservacionesAsync(tipo);

                foreach (var o in lista.OrderBy(x => x.Id_observacion))
                    Filas.Add(new ObservacionRow
                    {
                        Id      = o.Id_observacion,
                        Texto   = o.Observacion,
                        Incluir = false
                    });

                TxtMensaje.Text = Filas.Count == 0
                    ? $"Sin observaciones de tipo '{tipo}'."
                    : $"{Filas.Count} observación(es) cargada(s).";
            }
            catch (Exception ex)
            {
                TxtMensaje.Text = $"Error: {ex.Message}";
            }
        }

        private void OnAceptarClick(object sender, RoutedEventArgs e)
        {
            TextoConcatenado = string.Join(" ",
                Filas.Where(f => f.Incluir).Select(f => f.Texto));
            DialogResult = true;
            Close();
        }
    }
}
