using ONT_Hacienda_Pro.Objetos;

namespace ONT_Hacienda_Pro.Reportes
{
    // =====================================================================
    //  DTO con los datos del reporte DF (Área/Frente — ReportAreaFrenteLT.rdlc).
    //  Cada DataSet del reporte recibe UNA fila cuyos campos son arrays
    //  (Areas[], Rangos[], Frecuencia[]); los 19 parámetros son los
    //  estadísticos por iteración (PI = primera iteración, SI = segunda).
    //  Equivalente a lo que arma el ctor de ReporteCálculoLoteTipoAreas
    //  en el proyecto legacy.
    // =====================================================================
    public class DatosAreaFrenteLT
    {
        // DataSet1 = áreas iteración 1; DataSet2 = áreas iteración 2; DataSet3 = frentes iteración 1
        public AreasLoteTipo   AreaIter1   { get; set; }
        public AreasLoteTipo   AreaIter2   { get; set; }
        public FrentesLoteTipo FrenteIter1 { get; set; }

        // Filas del grid tal cual (valor, rango, frecuencia) por iteración, para la
        // plantilla del legacy (ServicioReportes.GenerarReporteDFLegacy).
        public System.Collections.Generic.List<DistribucionItem> FilasArea1   { get; set; }
        public System.Collections.Generic.List<DistribucionItem> FilasArea2   { get; set; }
        public System.Collections.Generic.List<DistribucionItem> FilasFrente1 { get; set; }

        // Parámetros String
        public string AreaFinal     { get; set; } = "";
        public string FrenteFinal   { get; set; } = "";
        public string CodZona       { get; set; } = "";
        public string Observaciones { get; set; } = "";

        // Parámetros numéricos — Áreas
        public double AreaMaxPI { get; set; }
        public double AreaMaxSI { get; set; }
        public double AreaMinPI { get; set; }
        public double AreaMinSI { get; set; }
        public double RangoAreaPI { get; set; }
        public double RangoAreaSI { get; set; }
        public int    CClasesAreaPI { get; set; }
        public int    CClasesAreaSI { get; set; }
        public double IntervaloAPI { get; set; }
        public double IntervaloASI { get; set; }

        // Parámetros numéricos — Frentes (solo iteración 1)
        public double RangoFrentePI { get; set; }
        public double FrenteMaxPI { get; set; }
        public double FrenteMinPI { get; set; }
        public int    CClasesFrentePI { get; set; }
        public double IntervaloFrentePI { get; set; }
    }
}
