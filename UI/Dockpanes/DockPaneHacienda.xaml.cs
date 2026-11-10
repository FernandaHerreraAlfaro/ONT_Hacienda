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

        // ---------------------------------------------------------------
        //  Recalcula la fila de construcción al terminar de editar una celda
        //  (Tipo/Área/Edad/Estado) — dispara los lookups + math del ViewModel,
        //  réplica de los cálculos en vivo del grid del legacy.
        // ---------------------------------------------------------------
        private void DgvConstrucciones_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit) return;
            if (DataContext is not DockPaneHaciendaViewModel root) return;
            if (e.Row?.Item is not Construccion c) return;

            // El binding de la celda aún no se comitió al disparar CellEditEnding;
            // se difiere el recálculo para que corra después del commit.
            Dispatcher.BeginInvoke(
                new Action(async () => await root.Muestra.RecalcularConstruccionAsync(c)),
                System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}