using ArcGIS.Desktop.Framework;
using ArcGIS.Desktop.Framework.Contracts;
using ONT_Hacienda_Pro.Utilidades;

namespace ONT_Hacienda_Pro
{
    internal class Module1 : Module
    {
        private static Module1 _this = null;

        public static Module1 Current => _this ??= (Module1)FrameworkApplication.FindModule("ONT_Hacienda_Pro_Module");

        protected override bool Initialize()
        {
            ConfigPersistencia.Cargar();
            return base.Initialize();
        }

        protected override bool CanUnload()
        {
            return true;
        }
    }
}
