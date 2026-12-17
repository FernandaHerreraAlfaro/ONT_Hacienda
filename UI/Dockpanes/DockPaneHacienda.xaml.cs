using ONT_Hacienda_Pro.Objetos;
using ONT_Hacienda_Pro.UI.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace ONT_Hacienda_Pro.UI.DockPanes
{
    public partial class DockPaneHacienda : UserControl
    {
        public DockPaneHacienda()
        {
            InitializeComponent();
        }

        // ---------------------------------------------------------------
        //  Sincroniza la selección multi-fila del DataGrid de Áreas
        //  con la propiedad FilasSeleccionadasAreas del ViewModel.
        //  WPF DataGrid.SelectedItems no es DependencyProperty — se maneja en code-behind.
        // ---------------------------------------------------------------
        private void DgvAreas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is DockPaneHaciendaViewModel root &&
                sender is DataGrid dg)
            {
                root.LoteTipo.FilasSeleccionadasAreas =
                    dg.SelectedItems.Cast<DistribucionItem>().ToList();
            }
        }

        private void DgvFrente_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is DockPaneHaciendaViewModel root &&
                sender is DataGrid dg)
            {
                root.LoteTipo.FilasSeleccionadasFrente =
                    dg.SelectedItems.Cast<DistribucionItem>().ToList();
            }
        }

        // El recálculo del grid de construcciones ya no vive aquí: lo dispara el
        // ViewModel al cambiar Tipo/Estado/Edad/Área (MuestraViewModel.
        // OnConstruccionPropertyChanged), en el momento, como el legacy.
    }
}