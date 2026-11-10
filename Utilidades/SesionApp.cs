namespace ONT_Hacienda_Pro.Core
{
    public static class SesionApp
    {
        // --- Usuario ---
        public static string UsuarioActual { get; set; }
        public static string RolActual { get; set; }
        public static bool EsUsuarioValuador  => RolActual == "r_valuador";
        public static bool EsUsuarioPoscampo  => RolActual == "r_poscampo";
        public static bool EstaAutenticado    => EsUsuarioValuador || EsUsuarioPoscampo;

        // --- Nombres de capas (tal como aparecen en el panel Contents) ---
        public static string CapaCampo      { get; set; } = "";
        public static string CapaPostCampo  { get; set; } = "";
        public static string CapaFinal      { get; set; } = "";
        public static string CapaDistritos  { get; set; } = "";
        public static string CapaZonasH     { get; set; } = "";
        public static string CapaPredios1   { get; set; } = "";
        public static string CapaPredios2   { get; set; } = "";
        public static string CapaPredios3   { get; set; } = "";
        public static string CarpetaFotos   { get; set; } = "";

        // --- Nombres reales de Feature Class en la GDB (resueltos al guardar config) ---
        // Son los que usan los repositorios para abrir datasets.
        // Pueden diferir del nombre de la capa si hay prefijo de esquema (ej: ONT.ONT_MuestrasCampo2 → ONT_MuestrasCampo2)
        public static string FcCampo      { get; set; } = "";
        public static string FcPostCampo  { get; set; } = "";
        public static string FcFinal      { get; set; } = "";
        public static string FcDistritos  { get; set; } = "";
        public static string FcZonasH     { get; set; } = "";
    }
}