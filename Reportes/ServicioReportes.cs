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

        // DF con la PLANTILLA DEL LEGACY (ReportAreaFrenteLT.rdlc), igual que
        // ReporteCálculoLoteTipoAreas: cada DataSet recibe una DataTable con UNA FILA
        // POR FILA DEL GRID (Areas|Frentes, Rangos, Frecuencia — escalares). El
        // "#¡VALOR!" venía de pasar objetos con campos array; el legacy nunca lo hizo.
        //   DataSet1 = áreas iter.1, DataSet2 = áreas iter.2, DataSet3 = frentes iter.1
        public static byte[] GenerarReporteDFLegacy(DatosAreaFrenteLT d)
        {
            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "ReportAreaFrenteLT.rdlc");

            // Float/Integer del RDLC: NETCore los PARSEA con CultureInfo.CurrentCulture
            // (config. regional de Windows), así que hay que formatearlos con esa misma
            // cultura, como el legacy (ToString() a secas). Con invariante ("1234.5")
            // en un Windows es-CR (coma decimal) revienta: "The value provided for the
            // report parameter 'AreaMaxPI' is not valid for its type." (reproducido).
            // NaN/Infinito tampoco son válidos → 0.
            static string N(double v) =>
                (double.IsNaN(v) || double.IsInfinity(v) ? 0d : v)
                    .ToString("R", System.Globalization.CultureInfo.CurrentCulture);
            static string I(int v)    => v.ToString(System.Globalization.CultureInfo.CurrentCulture);

            bool hayFrente = d.FilasFrente1 != null && d.FilasFrente1.Count > 0;
            report.SetParameters(new[]
            {
                new ReportParameter("AreaFinal",     d.AreaFinal     ?? ""),
                new ReportParameter("CodZona",       d.CodZona       ?? ""),
                new ReportParameter("Observaciones", d.Observaciones ?? ""),
                new ReportParameter("AreaMaxPI",     N(d.AreaMaxPI)),
                new ReportParameter("AreaMaxSI",     N(d.AreaMaxSI)),
                new ReportParameter("AreaMinPI",     N(d.AreaMinPI)),
                new ReportParameter("AreaMinSI",     N(d.AreaMinSI)),
                new ReportParameter("RangoAreaPI",   N(d.RangoAreaPI)),
                new ReportParameter("RangoAreaSI",   N(d.RangoAreaSI)),
                new ReportParameter("CClasesAreaPI", I(d.CClasesAreaPI)),
                new ReportParameter("CClasesAreaSI", I(d.CClasesAreaSI)),
                new ReportParameter("IntervaloAPI",  N(d.IntervaloAPI)),
                new ReportParameter("IntervaloASI",  N(d.IntervaloASI)),
                // Sin frente calculado el legacy manda "0" en todos los de frente.
                new ReportParameter("FrenteFinal",       hayFrente ? (d.FrenteFinal ?? "") : "0"),
                new ReportParameter("RangoFrentePI",     hayFrente ? N(d.RangoFrentePI) : "0"),
                new ReportParameter("FrenteMaxPI",       hayFrente ? N(d.FrenteMaxPI) : "0"),
                new ReportParameter("FrenteMinPI",       hayFrente ? N(d.FrenteMinPI) : "0"),
                new ReportParameter("CClasesFrentePI",   hayFrente ? I(d.CClasesFrentePI) : "0"),
                new ReportParameter("IntervaloFrentePI", hayFrente ? N(d.IntervaloFrentePI) : "0")
            });

            report.DataSources.Add(new ReportDataSource("DataSet1", TablaDistribucion("Areas",   d.FilasArea1)));
            report.DataSources.Add(new ReportDataSource("DataSet2", TablaDistribucion("Areas",   d.FilasArea2)));
            report.DataSources.Add(new ReportDataSource("DataSet3", TablaDistribucion("Frentes", d.FilasFrente1)));
            return report.Render("EXCELOPENXML");
        }

        // Misma estructura que el DataTable "tablaReporte" del legacy
        // (btnCargarRangos_Click): {valor} Double, Rangos Double, Frecuencia Int32.
        private static System.Data.DataTable TablaDistribucion(string colValor, List<DistribucionItem> filas)
        {
            var dt = new System.Data.DataTable();
            dt.Columns.Add(colValor,     typeof(double));
            dt.Columns.Add("Rangos",     typeof(double));
            dt.Columns.Add("Frecuencia", typeof(int));
            foreach (var f in filas ?? new List<DistribucionItem>())
                dt.Rows.Add(f.Valor, f.Rango, f.Frecuencia);
            return dt;
        }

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
        //  7. Reporte individual de muestra (Report15.rdlc + subreporte Report4) → PDF
        //     Equivalente al form Reporte.cs del legacy (formulario F01 ONT),
        //     usado por "Reporte Muestras Individuales" (btnGenerarReportesTotales).
        //
        //  DataSet1            → la muestra (una fila)
        //  DataSetSubreporte   → sus construcciones (Report4)
        //  parametroImagen1..3 → rutas de las 3 fotos (imágenes externas "file:")
        // =====================================================================
        public static byte[] GenerarReporteMuestraPdf(
            Muestra muestra, string[] rutasImagenes, List<Construccion> construcciones)
        {
            var lConst = construcciones ?? new List<Construccion>();

            var report = new LocalReport();
            report.ReportPath = Path.Combine(RutaReports, "Report15.rdlc");
            report.EnableExternalImages = true;
            report.SetParameters(new[]
            {
                new ReportParameter("parametroImagen1", rutasImagenes?.ElementAtOrDefault(0) ?? ""),
                new ReportParameter("parametroImagen2", rutasImagenes?.ElementAtOrDefault(1) ?? ""),
                new ReportParameter("parametroImagen3", rutasImagenes?.ElementAtOrDefault(2) ?? "")
            });
            report.DataSources.Add(new ReportDataSource("DataSet1", new List<Muestra> { muestra }));
            report.SubreportProcessing += (sender, e) =>
                e.DataSources.Add(new ReportDataSource("DataSetSubreporte", lConst));

            return report.Render("PDF");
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
