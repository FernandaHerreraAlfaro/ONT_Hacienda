using ArcGIS.Desktop.Framework.Contracts;
using ONT_Hacienda_Pro.UI.DockPanes;

namespace ONT_Hacienda_Pro
{
    internal class BtnPrincipal1 : Button
    {
        protected override void OnClick()
        {
            // Abre / activa el DockPane principal del Add-in
            DockPaneHaciendaViewModel.Show();
        }
    }
}