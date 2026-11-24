using ArcGIS.Desktop.Framework;
using ArcGIS.Desktop.Framework.Contracts;
using ONT_Hacienda_Pro.UI.ViewModels;

namespace ONT_Hacienda_Pro.UI.DockPanes
{
    // =========================================================================
    //  DockPaneHaciendaViewModel
    //  El DockPane ES su propio ViewModel en ArcGIS Pro SDK.
    //  Hereda de DockPane (que ya implementa INotifyPropertyChanged).
    //  Cada pestaña tiene su propio sub-ViewModel expuesto como propiedad.
    // =========================================================================
    internal class DockPaneHaciendaViewModel : DockPane
    {
        // ID que debe coincidir EXACTAMENTE con el del Config.daml
        private const string _dockPaneID = "ONT_Hacienda_Pro_DockPaneHacienda";

        // Sub-ViewModels para cada pestaña
        public ConfiguracionViewModel Configuracion { get; }
        public MuestraViewModel Muestra { get; }
        public LoteTipoViewModel LoteTipo { get; }
        public ValorZonalViewModel ValorZonal { get; }
        public ReportesViewModel Reportes { get; }

        // Constructor protected — Pro SDK lo instancia por reflexión
        protected DockPaneHaciendaViewModel()
        {
            Configuracion = new ConfiguracionViewModel();
            Muestra = new MuestraViewModel();
            LoteTipo = new LoteTipoViewModel();
            ValorZonal = new ValorZonalViewModel();
            Reportes = new ReportesViewModel();


            // Cargar las capas del mapa al iniciar el DockPane
            _ = Configuracion.CargarCapasCommand.ExecuteAsync(null);
        }

        // Método estático para abrir el DockPane desde el botón del Ribbon.
        // Antes de activar, reinicia el estado de trabajo para que cada vez que
        // se reabre el add-in aparezca en blanco (sin muestra cargada ni ediciones).
        // La Configuración (capas/rol) se mantiene.
        internal static void Show()
        {
            var pane = FrameworkApplication.DockPaneManager.Find(_dockPaneID)
                       as DockPaneHaciendaViewModel;
            if (pane == null) return;

            pane.Muestra.Reiniciar();
            pane.LoteTipo.Reiniciar();
            pane.ValorZonal.Reiniciar();

            pane.Activate();
        }


    }

}