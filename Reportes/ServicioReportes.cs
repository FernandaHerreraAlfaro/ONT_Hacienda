using Microsoft.Reporting.NETCore;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ONT_Hacienda_Pro.Reportes
{
    // =========================================================================
    //  ServicioReportes
    //
    //  Renderiza los 4 reportes Excel del add-in (Microsoft.Reporting.NETCore).
    //  Los .rdlc se cargan desde la carpeta Reports/ copiada junto al DLL.
    // =========================================================================
    public static class ServicioReportes
    {
        // Ruta base de los archivos RDLC junto al DLL del add-in.
        // NO usar AppDomain.CurrentDomain.BaseDirectory: dentro de ArcGIS Pro
        // apunta a "C:\Program Files\ArcGIS\Pro\bin\", no al directorio del add-in.
        private static string RutaReports =>
            Path.Combine(
                Path.GetDirectoryName(typeof(ServicioReportes).Assembly.Location) ?? "",
                "Reports");

        // =====================================================================
        //  1. Reporte General Muestras (Report1.rdlc) → Excel
        //     Equivalente a: ReporteMuestras.cs en el legado
        //
        //  DataSet1 → List<Muestra_Construccion>
        // =====================================================================
        public static byte[] GenerarReporteGeneralMuestrasExcel(
            List<Muestra_Construccion> lista)
        {
            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "Report1.rdlc");
            report.DataSources.Add(new ReportDataSource("DataSet1", lista));
            return report.Render("EXCELOPENXML");
        }

        // =====================================================================
        //  2. Reporte Mapa de Valores (Report10.rdlc)
        //     Equivalente a: ReporteMapaValores.cs
        //
        //  DataSet1   → List<LotesTipoTotal> ordenado desc por Area
        //  Parámetro  → pPCD = "PROVINCIA X CANTÓN Y DISTRITO Z"
        // =====================================================================
        public static byte[] GenerarReporteMapaValores(
            string nombreProvincia,
            string nombreCanton,
            string nombreDistrito,
            List<LotesTipoTotal> lotesTipoTotal)
        {
            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "Report10.rdlc");

            string pcd = $"PROVINCIA {nombreProvincia.ToUpper()} " +
                         $"CANTÓN {nombreCanton.ToUpper()} " +
                         $"DISTRITO {nombreDistrito.ToUpper()}";

            report.SetParameters(new[] { new ReportParameter("pPCD", pcd) });

            // Orden final igual al legacy (btnMapaValores 4667 + 4679): primero por Área
            // desc y luego (estable) por UsoConcatenado → efectivamente por UsoConcatenado
            // con desempate por Área desc.
            var listaOrdenada = lotesTipoTotal
                .OrderByDescending(x => x.Area)
                .OrderBy(x => x.UsoConcatenado)
                .ToList();

            report.DataSources.Add(new ReportDataSource("DataSet1", listaOrdenada));
            return report.Render("EXCELOPENXML");
        }

        // =====================================================================
        //  3. Reporte Cálculo Lote Tipo - Áreas (Report12.rdlc) → Excel
        //     Equivalente al modo "iteración 1" de ReporteCálculoLoteTipoAreas.cs
        //
        //  Parámetros: RangoAplicado, AreaFinal, CodZona, Observaciones
        //  DataSet1:   List<DistribucionAreaRow>
        // =====================================================================
        public static byte[] GenerarReporteLoteTipoAreas(
            string rangoAplicado,
            string areaFinal,
            string codZona,
            string observaciones,
            List<DistribucionAreaRow> distribucion)
        {
            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "Report12.rdlc");

            report.SetParameters(new[]
            {
                new ReportParameter("RangoAplicado", rangoAplicado ?? ""),
                new ReportParameter("AreaFinal",     areaFinal     ?? ""),
                new ReportParameter("CodZona",       codZona       ?? ""),
                new ReportParameter("Observaciones", observaciones ?? "")
            });

            report.DataSources.Add(new ReportDataSource("DataSet1", distribucion ?? new List<DistribucionAreaRow>()));
            return report.Render("EXCELOPENXML");
        }

        // =====================================================================
        //  4. Reporte Cálculo Lote Tipo - Frentes (Report13.rdlc) → Excel
        //     Equivalente al modo "iteración 1" de ReporteCalculoLoteTipoFrentes.cs
        //
        //  Parámetros: RangoAplicado, FrenteFinal, CodZona
        //  DataSet1:   List<DistribucionFrenteRow>
        // =====================================================================
        public static byte[] GenerarReporteLoteTipoFrentes(
            string rangoAplicado,
            string frenteFinal,
            string codZona,
            List<DistribucionFrenteRow> distribucion)
        {
            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "Report13.rdlc");

            report.SetParameters(new[]
            {
                new ReportParameter("RangoAplicado", rangoAplicado ?? ""),
                new ReportParameter("FrenteFinal",   frenteFinal   ?? ""),
                new ReportParameter("CodZona",       codZona       ?? "")
            });

            report.DataSources.Add(new ReportDataSource("DataSet1", distribucion ?? new List<DistribucionFrenteRow>()));
            return report.Render("EXCELOPENXML");
        }

        // =====================================================================
        //  5. Reporte DF — Área/Frente Lote Tipo → Excel
        //     Se genera con ClosedXML (ver GeneradorDF), no con RDLC, porque
        //     ReportAreaFrenteLT.rdlc usa campos array incompatibles con NETCore.
        // =====================================================================
        public static byte[] GenerarReporteAreaFrenteLT(DatosAreaFrenteLT d)
            => GeneradorDF.Generar(d);

        // Dos hojas (rural + urbana), réplica de DF-...R03U03.xlsx.
        public static byte[] GenerarReporteAreaFrenteLT(DatosAreaFrenteLT rural, DatosAreaFrenteLT urbano)
            => GeneradorDF.Generar(rural, urbano);

        // =====================================================================
        //  6. Reporte AE — Valores con factores de ajuste → Excel
        //     Report6.rdlc (rural) / Report6U.rdlc (urbano), cada uno con
        //     subreportes Report8 (Muestra) y Report7 (MuestrasLoteTipo).
        //     Equivalente a ReporteCalculoValorZonal / ...U del legacy.
        // =====================================================================
        public static byte[] GenerarReporteValorZonal(
            List<LotesTipoTotal> lotesTipoTotal, List<Muestra> muestras, List<MuestrasLoteTipo> muestrasLT)
            => RenderValorZonal("Report6.rdlc", lotesTipoTotal, muestras, muestrasLT);

        public static byte[] GenerarReporteValorZonalU(
            List<LotesTipoTotal> lotesTipoTotal, List<Muestra> muestras, List<MuestrasLoteTipo> muestrasLT)
            => RenderValorZonal("Report6U.rdlc", lotesTipoTotal, muestras, muestrasLT);

        private static byte[] RenderValorZonal(
            string rdlc, List<LotesTipoTotal> lotesTipoTotal,
            List<Muestra> muestras, List<MuestrasLoteTipo> muestrasLT)
        {
            // Solo la primera fila de LotesTipoTotal (igual al ctor legacy)
            var ltt       = (lotesTipoTotal ?? new List<LotesTipoTotal>()).Take(1).ToList();
            var lMuestras = muestras   ?? new List<Muestra>();
            var lMuestrLT = muestrasLT ?? new List<MuestrasLoteTipo>();

            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, rdlc);
            report.DataSources.Add(new ReportDataSource("DataSet1", ltt));

            // Cada subreporte pide su propio DataSet; el evento lo alimenta según
            // qué subreporte se esté procesando (Report8 = Muestra, Report7 = MuestrasLoteTipo).
            report.SubreportProcessing += (sender, e) =>
            {
                bool esReport8 = (e.ReportPath ?? "").IndexOf("Report8", StringComparison.OrdinalIgnoreCase) >= 0;
                if (esReport8)
                    e.DataSources.Add(new ReportDataSource("DataSetSubreporte1", lMuestras));
                else
                    e.DataSources.Add(new ReportDataSource("DataSetSubreporte2", lMuestrLT));
            };

            return report.Render("EXCELOPENXML");
        }

        // =====================================================================
        //  UTILIDADES
        // =====================================================================

        /// <summary>Escribe un .xlsx en %TEMP% y lo abre con Excel (o lector asociado).</summary>
        public static void AbrirExcel(byte[] bytes, string nombreArchivo)
        {
            string ruta = Path.Combine(Path.GetTempPath(), nombreArchivo);
            File.WriteAllBytes(ruta, bytes);
            Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true });
        }

        /// <summary>Guarda un archivo en la ruta indicada y lo abre con Excel.</summary>
        public static void GuardarYAbrirExcel(byte[] bytes, string ruta)
        {
            File.WriteAllBytes(ruta, bytes);
            Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true });
        }

    }
}
