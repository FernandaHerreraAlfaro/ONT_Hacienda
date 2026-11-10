using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Reportes
{
    // =====================================================================
    //  Genera el reporte DF ("Definición de Área y Frente_Lote Tipo")
    //  escribiendo el .xlsx (OOXML) a mano con System.IO.Compression.
    //
    //  NO se usa ClosedXML/DocumentFormat.OpenXml porque ArcGIS Pro carga
    //  su propia DocumentFormat.OpenXml 2.0 en el AssemblyLoadContext por
    //  defecto y provoca un VerificationException con ClosedXML 3.x.
    //  Este escritor mínimo no tiene dependencias externas → cero choque.
    //
    //  Layout (réplica del legacy/planilla del cliente): 3 bloques lado a
    //  lado — Área iter.1 (cols B-D), Área iter.2 (cols F-H) y Frente iter.1
    //  (cols J-L), cada uno con estadísticos + columnas Áreas/Rangos/Frecuencia.
    //
    //  FÓRMULAS: la planilla del cliente usa fórmulas vivas de Excel (no
    //  valores estáticos). Se replican:
    //    - Máx/Mín: MAX/MIN sobre la columna de datos.
    //    - Rango/Intervalo: +Máx-Mín y Rango/Clases.
    //    - Rangos de clase: acumulativo (+Mín, +anterior+Intervalo).
    //    - Frecuencia: FREQUENCY matricial sobre datos y rangos.
    //  El libro se marca fullCalcOnLoad para que Excel evalúe al abrir; se
    //  escriben además valores cacheados para que se vea bien sin recalcular.
    // =====================================================================
    public static class GeneradorDF
    {
        // Índices de estilo definidos en styles.xml (cellXfs).
        private const int S_NORMAL = 0;
        private const int S_BOLD   = 1;
        private const int S_MILES  = 2;   // #,##0
        private const int S_MILES2 = 3;   // #,##0.00

        private sealed class Celda
        {
            public int Fila, Col, Estilo;
            public bool EsNumero;
            public double Numero;
            public string Texto;
            public string Formula;   // sin "="; si != null se emite <f>
            public string ArrayRef;  // si != null → <f t="array" ref="...">
        }

        // Una hoja (compatibilidad).
        public static byte[] Generar(DatosAreaFrenteLT d)
            => EscribirXlsx(new[] { (NombreHoja(d), ConstruirCeldas(d)) });

        // Dos hojas (rural + urbana), réplica de DF-...R03U03.xlsx.
        public static byte[] Generar(DatosAreaFrenteLT rural, DatosAreaFrenteLT urbano)
            => EscribirXlsx(new[]
            {
                (NombreHoja(rural),  ConstruirCeldas(rural)),
                (NombreHoja(urbano), ConstruirCeldas(urbano))
            });

        private static string NombreHoja(DatosAreaFrenteLT d)
            => LimpiarNombreHoja(string.IsNullOrWhiteSpace(d.CodZona) ? "DF" : d.CodZona);

        private static List<Celda> ConstruirCeldas(DatosAreaFrenteLT d)
        {
            var celdas = new List<Celda>();

            void Txt(int fila, int col, string texto, int estilo = S_NORMAL)
                => celdas.Add(new Celda { Fila = fila, Col = col, Texto = texto ?? "", Estilo = estilo });

            // --- Encabezado ---
            Txt(2, 2, "Definición de Área y Frente_Lote Tipo", S_BOLD);

            Txt(5, 2, "Código de Zona:", S_BOLD);
            Txt(5, 3, d.CodZona ?? "", S_BOLD);
            Txt(5, 6, "Área:", S_BOLD);
            Txt(5, 8, d.AreaFinal ?? "", S_BOLD);
            Txt(5, 10, "Frente:", S_BOLD);
            Txt(5, 12, d.FrenteFinal ?? "", S_BOLD);

            Txt(7, 2, "Área de Lote Tipo", S_BOLD);
            Txt(7, 10, "Frente de Lote Tipo", S_BOLD);

            // --- Bloque Área iteración 1 (cols B-D) ---
            EscribirBloque(celdas, colInicio: 2, titulo: "Áreas Zona Homogénea",
                etiquetaMax: "Área Máxima", etiquetaMin: "Área Mínima",
                max: d.AreaMaxPI, min: d.AreaMinPI, rango: d.RangoAreaPI,
                clases: d.CClasesAreaPI, intervalo: d.IntervaloAPI,
                encabezadoValor: "Áreas", datos: ColumnasArea(d.AreaIter1));

            // --- Bloque Área iteración 2 (cols F-H) ---
            EscribirBloque(celdas, colInicio: 6, titulo: "Áreas Zona Homogénea",
                etiquetaMax: "Área Máxima", etiquetaMin: "Área Mínima",
                max: d.AreaMaxSI, min: d.AreaMinSI, rango: d.RangoAreaSI,
                clases: d.CClasesAreaSI, intervalo: d.IntervaloASI,
                encabezadoValor: "Áreas", datos: ColumnasArea(d.AreaIter2));

            // --- Bloque Frente iteración 1 (cols J-L) ---
            EscribirBloque(celdas, colInicio: 10, titulo: "Frentes de la Clase Modal",
                etiquetaMax: "Frente Máximo", etiquetaMin: "Frente Mínimo",
                max: d.FrenteMaxPI, min: d.FrenteMinPI, rango: d.RangoFrentePI,
                clases: d.CClasesFrentePI, intervalo: d.IntervaloFrentePI,
                encabezadoValor: "Frentes", datos: ColumnasFrente(d.FrenteIter1));

            // --- Observaciones ---
            if (!string.IsNullOrWhiteSpace(d.Observaciones))
            {
                Txt(7, 14, "Observaciones:", S_BOLD);
                Txt(8, 14, d.Observaciones);
            }

            return celdas;
        }

        private static (double[] valores, int[] rangos, int[] frecuencia) ColumnasArea(AreasLoteTipo a)
            => a == null
                ? (Array.Empty<double>(), Array.Empty<int>(), Array.Empty<int>())
                : (a.Areas ?? Array.Empty<double>(), a.Rangos ?? Array.Empty<int>(), a.Frecuencia ?? Array.Empty<int>());

        private static (double[] valores, int[] rangos, int[] frecuencia) ColumnasFrente(FrentesLoteTipo f)
            => f == null
                ? (Array.Empty<double>(), Array.Empty<int>(), Array.Empty<int>())
                : (f.Frentes ?? Array.Empty<double>(), f.Rangos ?? Array.Empty<int>(), f.Frecuencia ?? Array.Empty<int>());

        private static void EscribirBloque(
            List<Celda> celdas,
            int colInicio, string titulo, string etiquetaMax, string etiquetaMin,
            double max, double min, double rango, int clases, double intervalo,
            string encabezadoValor, (double[] valores, int[] rangos, int[] frecuencia) datos)
        {
            void Txt(int f, int c, string t, int s = S_NORMAL)
                => celdas.Add(new Celda { Fila = f, Col = c, Texto = t ?? "", Estilo = s });
            void Num(int f, int c, double v, int s = S_NORMAL)
                => celdas.Add(new Celda { Fila = f, Col = c, EsNumero = true, Numero = v, Estilo = s });
            void Fml(int f, int c, string formula, double cached, int s = S_NORMAL)
                => celdas.Add(new Celda { Fila = f, Col = c, Formula = formula, EsNumero = true, Numero = cached, Estilo = s });
            void FmlArr(int f, int c, string formula, string arrRef, double cached, int s = S_NORMAL)
                => celdas.Add(new Celda { Fila = f, Col = c, Formula = formula, ArrayRef = arrRef, EsNumero = true, Numero = cached, Estilo = s });

            int colBin = colInicio + 1;          // columna Rangos (C)
            int colVal = colInicio + 2;          // columna VALOR (estadísticos) / Frecuencia (D)
            string LV = ColLetra(colInicio);     // datos: Áreas/Frentes (B)
            string LB = ColLetra(colBin);        // Rangos (C)
            string LS = ColLetra(colVal);        // VALOR/Frecuencia (D)

            Txt(9, colInicio, titulo, S_BOLD);
            Txt(9, colVal, "VALOR", S_BOLD);

            // Estadísticos como fórmula sobre la columna de datos (réplica de la referencia).
            Txt(10, colInicio, etiquetaMax);
            Fml(10, colVal, $"MAX(${LV}$17:${LV}$5000)", max, S_MILES);
            Txt(11, colInicio, etiquetaMin);
            Fml(11, colVal, $"MIN(${LV}$17:${LV}$5000)", min, S_MILES);
            Txt(12, colInicio, "Rango (A_máx.-A_mín.)");
            Fml(12, colVal, $"+{LS}10-{LS}11", rango, S_MILES);
            Txt(13, colInicio, "Cantidad de Clases (C.C) 6-10");
            Num(13, colVal, clases, S_NORMAL);
            Txt(14, colInicio, "Intervalo de Clases (R/C.C)");
            Fml(14, colVal, $"{LS}12/{LS}13", intervalo, S_MILES);

            Txt(16, colInicio, encabezadoValor, S_BOLD);
            Txt(16, colBin,    "Rangos",        S_BOLD);
            Txt(16, colVal,    "Frecuencia",    S_BOLD);

            int nVal  = datos.valores.Length;
            int nBin  = datos.rangos.Length;
            int nFreq = datos.frecuencia.Length;

            // Áreas / Frentes (valores crudos).
            for (int i = 0; i < nVal; i++)
                Num(17 + i, colInicio, datos.valores[i], S_MILES2);

            // Rangos de clase: C17 = +D11 (mínimo); C18 = +C17+$D$14; ...
            for (int i = 0; i < nBin; i++)
            {
                int fila = 17 + i;
                string f = i == 0 ? $"+{LS}11" : $"+{LB}{fila - 1}+${LS}$14";
                Fml(fila, colBin, f, datos.rangos[i], S_MILES);
            }

            // Frecuencia: fórmula matricial FREQUENCY en la celda superior; las
            // demás celdas del rango llevan solo el valor cacheado (parte del array).
            if (nBin > 0 && nFreq > 0)
            {
                int dataLast = 17 + Math.Max(nVal, 1) - 1;
                int binLast  = 17 + nBin - 1;
                string arrRef  = $"{LS}17:{LS}{17 + nFreq - 1}";
                string formula = $"FREQUENCY({LV}17:{LV}{dataLast},{LB}17:{LB}{binLast})";
                for (int i = 0; i < nFreq; i++)
                {
                    if (i == 0) FmlArr(17, colVal, formula, arrRef, datos.frecuencia[0], S_NORMAL);
                    else        Num(17 + i, colVal, datos.frecuencia[i], S_NORMAL);
                }
            }
        }

        // =================================================================
        //  Escritor OOXML mínimo (.xlsx = ZIP de partes XML)
        // =================================================================
        private static byte[] EscribirXlsx((string nombre, List<Celda> celdas)[] hojas)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                AgregarEntrada(zip, "[Content_Types].xml", ContentTypesXml(hojas.Length));
                AgregarEntrada(zip, "_rels/.rels", RelsRaizXml());
                AgregarEntrada(zip, "xl/workbook.xml", WorkbookXml(hojas.Select(h => h.nombre).ToArray()));
                AgregarEntrada(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml(hojas.Length));
                AgregarEntrada(zip, "xl/styles.xml", StylesXml());
                for (int i = 0; i < hojas.Length; i++)
                    AgregarEntrada(zip, $"xl/worksheets/sheet{i + 1}.xml", SheetXml(hojas[i].celdas));
            }
            return ms.ToArray();
        }

        private static void AgregarEntrada(ZipArchive zip, string ruta, string contenido)
        {
            var entry = zip.CreateEntry(ruta, CompressionLevel.Optimal);
            using var s = entry.Open();
            using var w = new StreamWriter(s, new UTF8Encoding(false));
            w.Write(contenido);
        }

        private static string ContentTypesXml(int numHojas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
            sb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
            sb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
            sb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
            for (int i = 1; i <= numHojas; i++)
                sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
            sb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
            sb.Append("</Types>");
            return sb.ToString();
        }

        private static string RelsRaizXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>";

        private static string WorkbookXml(string[] nombres)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            sb.Append("<sheets>");
            for (int i = 0; i < nombres.Length; i++)
                sb.Append($"<sheet name=\"{Escapar(nombres[i])}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
            sb.Append("</sheets>");
            sb.Append("<calcPr fullCalcOnLoad=\"1\"/>");
            sb.Append("</workbook>");
            return sb.ToString();
        }

        private static string WorkbookRelsXml(int numHojas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
            for (int i = 1; i <= numHojas; i++)
                sb.Append($"<Relationship Id=\"rId{i}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i}.xml\"/>");
            sb.Append($"<Relationship Id=\"rId{numHojas + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
            sb.Append("</Relationships>");
            return sb.ToString();
        }

        private static string StylesXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<numFmts count=\"2\">" +
            "<numFmt numFmtId=\"164\" formatCode=\"#,##0\"/>" +
            "<numFmt numFmtId=\"165\" formatCode=\"#,##0.00\"/>" +
            "</numFmts>" +
            "<fonts count=\"2\">" +
            "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "</fonts>" +
            "<fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"4\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
            "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "</cellXfs>" +
            "</styleSheet>";

        private static string SheetXml(List<Celda> celdas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

            foreach (var grupo in celdas.GroupBy(c => c.Fila).OrderBy(g => g.Key))
            {
                sb.Append("<row r=\"").Append(grupo.Key).Append("\">");
                foreach (var c in grupo.OrderBy(x => x.Col))
                {
                    string refCelda = RefCelda(c.Col, c.Fila);
                    if (c.Formula != null)
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo).Append("\">");
                        if (c.ArrayRef != null)
                            sb.Append("<f t=\"array\" ref=\"").Append(c.ArrayRef).Append("\">")
                              .Append(Escapar(c.Formula)).Append("</f>");
                        else
                            sb.Append("<f>").Append(Escapar(c.Formula)).Append("</f>");
                        sb.Append("<v>").Append(c.Numero.ToString(CultureInfo.InvariantCulture)).Append("</v></c>");
                    }
                    else if (c.EsNumero)
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo).Append("\"><v>")
                          .Append(c.Numero.ToString(CultureInfo.InvariantCulture)).Append("</v></c>");
                    }
                    else
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo)
                          .Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
                          .Append(Escapar(c.Texto)).Append("</t></is></c>");
                    }
                }
                sb.Append("</row>");
            }

            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        // Número de columna (1=A) → letra(s) de columna OOXML.
        private static string ColLetra(int col)
        {
            string letras = "";
            int c = col;
            while (c > 0)
            {
                int resto = (c - 1) % 26;
                letras = (char)('A' + resto) + letras;
                c = (c - 1) / 26;
            }
            return letras;
        }

        private static string RefCelda(int col, int fila) => ColLetra(col) + fila;

        private static string Escapar(string s) =>
            (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                     .Replace("\"", "&quot;").Replace("'", "&apos;");

        // Excel limita el nombre de hoja a 31 chars y prohíbe : \ / ? * [ ]
        private static string LimpiarNombreHoja(string nombre)
        {
            foreach (char ch in new[] { ':', '\\', '/', '?', '*', '[', ']' })
                nombre = nombre.Replace(ch, '-');
            return nombre.Length > 31 ? nombre.Substring(0, 31) : nombre;
        }
    }
}
