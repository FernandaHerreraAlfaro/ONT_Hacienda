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

        // --- Resolución de nombre calificado (OWNER.Tabla) ---
        // Bajo autenticación SO, OpenDataset EXIGE el nombre calificado (ej "SDE.Tabla");
        // el nombre pelado da "the table was not found". Las tablas no configurables
        // (Construcciones, catálogos, lote-tipo, Observaciones) se abren con nombre
        // literal pelado → acá se les antepone el prefijo del esquema, derivado de una
        // FC ya configurada (ej FcFinal "SDE.Muestras_Final" → "SDE.").

        /// <summary>Prefijo de esquema/owner (ej "SDE."); "" si no se puede derivar (File GDB).</summary>
        public static string PrefijoEsquema
        {
            get
            {
                string fc = !string.IsNullOrEmpty(FcFinal)     ? FcFinal
                          : !string.IsNullOrEmpty(FcCampo)     ? FcCampo
                          : !string.IsNullOrEmpty(FcPostCampo) ? FcPostCampo
                          : !string.IsNullOrEmpty(FcDistritos) ? FcDistritos
                          : !string.IsNullOrEmpty(FcZonasH)    ? FcZonasH
                          : null;
                if (!string.IsNullOrEmpty(fc) && fc.Contains('.'))
                    return fc.Substring(0, fc.LastIndexOf('.') + 1);
                return "";
            }
        }

        /// <summary>Antepone el prefijo de esquema a un nombre pelado. Idempotente: si ya
        /// viene calificado (tiene '.') o no hay prefijo, lo devuelve igual.</summary>
        public static string Calificar(string tabla)
        {
            if (string.IsNullOrEmpty(tabla) || tabla.Contains('.')) return tabla;
            return PrefijoEsquema + tabla;
        }
    }
}