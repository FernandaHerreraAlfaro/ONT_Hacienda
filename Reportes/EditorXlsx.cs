using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace ONT_Hacienda_Pro.Reportes
{
    // =====================================================================
    //  Editor mínimo de .xlsx SIN dependencias externas (System.Xml +
    //  System.IO.Compression). Abre un paquete-plantilla, permite setear
    //  celdas de datos conservando fórmulas/formatos del resto, fuerza el
    //  recálculo de Excel al abrir y reempaqueta.
    //
    //  Se usa para "inyectar" los datos de la zona en las plantillas del
    //  cliente (DF y AE) — así el resultado conserva las fórmulas vivas
    //  (FREQUENCY, factores, AVERAGE/STDEV…) y los formatos (₡, %, etc.).
    //  No se usa ClosedXML/DocumentFormat.OpenXml (choca con la OpenXml 2.0
    //  que carga ArcGIS Pro).
    // =====================================================================
    public sealed class EditorXlsx
    {
        private static readonly XNamespace S =
            "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace R =
            "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        private readonly Dictionary<string, byte[]> _partes = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _nombreHojaAParte = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, XDocument> _hojasCargadas = new(StringComparer.OrdinalIgnoreCase);
        private XDocument _workbook;

        public EditorXlsx(byte[] plantilla)
        {
            using var ms = new MemoryStream(plantilla);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
            foreach (var e in zip.Entries)
            {
                using var es = e.Open();
                using var mem = new MemoryStream();
                es.CopyTo(mem);
                _partes[e.FullName] = mem.ToArray();
            }
            MapearHojas();
        }

        // Construye el mapa nombre-de-hoja -> ruta del worksheet XML.
        private void MapearHojas()
        {
            _workbook = XDocument.Parse(Encoding.UTF8.GetString(_partes["xl/workbook.xml"]));
            var rels = XDocument.Parse(Encoding.UTF8.GetString(_partes["xl/_rels/workbook.xml.rels"]));
            XNamespace pr = "http://schemas.openxmlformats.org/package/2006/relationships";

            var relTarget = rels.Root.Elements(pr + "Relationship")
                .ToDictionary(x => (string)x.Attribute("Id"), x => (string)x.Attribute("Target"));

            foreach (var sheet in _workbook.Root.Element(S + "sheets").Elements(S + "sheet"))
            {
                string nombre = (string)sheet.Attribute("name");
                string rid = (string)sheet.Attribute(R + "id");
                if (rid != null && relTarget.TryGetValue(rid, out string target))
                {
                    string ruta = target.StartsWith("/") ? target.TrimStart('/') : "xl/" + target;
                    _nombreHojaAParte[nombre] = ruta.Replace("\\", "/");
                }
            }
        }

        public IEnumerable<string> NombresHojas => _nombreHojaAParte.Keys;

        private XDocument Hoja(string nombre)
        {
            if (_hojasCargadas.TryGetValue(nombre, out var doc)) return doc;
            if (!_nombreHojaAParte.TryGetValue(nombre, out var ruta))
                throw new ArgumentException($"La plantilla no tiene la hoja '{nombre}'.");
            doc = XDocument.Parse(Encoding.UTF8.GetString(_partes[ruta]));
            _hojasCargadas[nombre] = doc;
            return doc;
        }

        // ------- API de edición -------

        public void SetNumero(string hoja, string celda, double valor, int? estilo = null)
        {
            var c = ObtenerCelda(hoja, celda, crear: true, estiloSiNueva: estilo);
            c.Attribute("t")?.Remove();
            c.Elements().Where(e => e.Name == S + "f" || e.Name == S + "v" || e.Name == S + "is").Remove();
            c.Add(new XElement(S + "v", valor.ToString(CultureInfo.InvariantCulture)));
            if (estilo.HasValue) c.SetAttributeValue("s", estilo.Value);
        }

        public void SetTexto(string hoja, string celda, string texto, int? estilo = null)
        {
            var c = ObtenerCelda(hoja, celda, crear: true, estiloSiNueva: estilo);
            c.Elements().Where(e => e.Name == S + "f" || e.Name == S + "v" || e.Name == S + "is").Remove();
            c.SetAttributeValue("t", "inlineStr");
            c.Add(new XElement(S + "is", new XElement(S + "t",
                new XAttribute(XNamespace.Xml + "space", "preserve"), texto ?? "")));
            if (estilo.HasValue) c.SetAttributeValue("s", estilo.Value);
        }

        // Escribe una columna de números desde filaInicio hacia abajo, clonando
        // el estilo de la primera celda existente de esa columna, y limpia los
        // valores que hubieran quedado por debajo (datos viejos de la plantilla).
        public void EscribirColumnaNumeros(string hoja, int col, int filaInicio, IList<double> valores)
        {
            int estilo = EstiloColumna(hoja, col, filaInicio);
            for (int i = 0; i < valores.Count; i++)
                SetNumero(hoja, Ref(col, filaInicio + i), valores[i], estilo);

            // limpiar celdas viejas en la misma columna por debajo de los datos nuevos
            int desde = filaInicio + valores.Count;
            var doc = Hoja(hoja);
            var sheetData = doc.Root.Element(S + "sheetData");
            foreach (var c in sheetData.Elements(S + "row").Elements(S + "c").ToList())
            {
                var (cc, rr) = ParseRef((string)c.Attribute("r"));
                if (cc == col && rr >= desde && c.Element(S + "f") == null) // nunca borrar fórmulas
                {
                    c.Elements().Where(e => e.Name == S + "v" || e.Name == S + "is").Remove();
                    c.Attribute("t")?.Remove();
                }
            }
        }

        private int EstiloColumna(string hoja, int col, int filaRef)
        {
            var c = ObtenerCelda(hoja, Ref(col, filaRef), crear: false);
            var s = c?.Attribute("s");
            return s != null ? int.Parse(s.Value) : 0;
        }

        // ------- helpers de celdas -------

        private XElement ObtenerCelda(string hoja, string celdaRef, bool crear, int? estiloSiNueva = null)
        {
            var doc = Hoja(hoja);
            var sheetData = doc.Root.Element(S + "sheetData");
            var (col, fila) = ParseRef(celdaRef);

            var row = sheetData.Elements(S + "row").FirstOrDefault(r => (int)r.Attribute("r") == fila);
            if (row == null)
            {
                if (!crear) return null;
                row = new XElement(S + "row", new XAttribute("r", fila));
                InsertarOrdenado(sheetData, row, r => (int)r.Attribute("r"), fila);
            }

            var c = row.Elements(S + "c").FirstOrDefault(x => (string)x.Attribute("r") == celdaRef);
            if (c == null && crear)
            {
                c = new XElement(S + "c", new XAttribute("r", celdaRef));
                if (estiloSiNueva.HasValue) c.SetAttributeValue("s", estiloSiNueva.Value);
                InsertarOrdenado(row, c, x => ParseRef((string)x.Attribute("r")).col, col);
            }
            return c;
        }

        private static void InsertarOrdenado(XContainer cont, XElement nuevo,
            Func<XElement, int> clave, int valorNuevo)
        {
            var siguiente = cont.Elements().FirstOrDefault(e => clave(e) > valorNuevo);
            if (siguiente != null) siguiente.AddBeforeSelf(nuevo);
            else cont.Add(nuevo);
        }

        // ------- guardar -------

        public byte[] Guardar()
        {
            // Materializar las hojas modificadas.
            foreach (var kv in _hojasCargadas)
            {
                string ruta = _nombreHojaAParte[kv.Key];
                _partes[ruta] = SerializarXml(kv.Value);
            }

            // Forzar recálculo: fullCalcOnLoad y quitar calcChain (lo regenera Excel).
            ForzarRecalculo();
            _partes["xl/workbook.xml"] = SerializarXml(_workbook);
            _partes.Remove("xl/calcChain.xml");
            QuitarOverrideCalcChain();

            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
                foreach (var p in _partes)
                {
                    var entry = zip.CreateEntry(p.Key, CompressionLevel.Optimal);
                    using var es = entry.Open();
                    es.Write(p.Value, 0, p.Value.Length);
                }
            return ms.ToArray();
        }

        private void ForzarRecalculo()
        {
            var calcPr = _workbook.Root.Element(S + "calcPr");
            if (calcPr == null)
            {
                calcPr = new XElement(S + "calcPr");
                var sheets = _workbook.Root.Element(S + "sheets");
                sheets.AddAfterSelf(calcPr);
            }
            calcPr.SetAttributeValue("fullCalcOnLoad", "1");
        }

        private void QuitarOverrideCalcChain()
        {
            const string ct = "[Content_Types].xml";
            if (!_partes.ContainsKey(ct)) return;
            var doc = XDocument.Parse(Encoding.UTF8.GetString(_partes[ct]));
            XNamespace cns = "http://schemas.openxmlformats.org/package/2006/content-types";
            doc.Root.Elements(cns + "Override")
                .Where(o => ((string)o.Attribute("PartName") ?? "").EndsWith("calcChain.xml"))
                .Remove();
            _partes[ct] = SerializarXml(doc);
        }

        private static byte[] SerializarXml(XDocument doc)
        {
            using var ms = new MemoryStream();
            using (var w = new StreamWriter(ms, new UTF8Encoding(false)))
            {
                w.Write(doc.Declaration?.ToString() ?? "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                w.Write("\r\n");
                w.Write(doc.Root.ToString(SaveOptions.DisableFormatting));
            }
            return ms.ToArray();
        }

        // ------- referencias A1 <-> (col,fila) -------

        public static string Ref(int col, int fila) => Letra(col) + fila;

        private static string Letra(int col)
        {
            string s = "";
            while (col > 0) { int r = (col - 1) % 26; s = (char)('A' + r) + s; col = (col - 1) / 26; }
            return s;
        }

        private static (int col, int fila) ParseRef(string celda)
        {
            int i = 0; int col = 0;
            while (i < celda.Length && char.IsLetter(celda[i]))
            { col = col * 26 + (char.ToUpper(celda[i]) - 'A' + 1); i++; }
            int fila = int.Parse(celda.Substring(i));
            return (col, fila);
        }
    }
}
