using ArcGIS.Core.CIM;
using ArcGIS.Core.Data;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using ONT_Hacienda_Pro.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.AccesoDatos
{
    public class AppDbContext
    {
        // ---------------------------------------------------------------
        //  ObtenerConexionAsync
        //  Reemplaza: IFeatureWorkspace / ontHaciendaWS
        //  Obtiene la Geodatabase SDE viva desde la primera capa del mapa.
        // ---------------------------------------------------------------
        public static async Task<Geodatabase> ObtenerConexionAsync()
        {
            var gdb = await TryObtenerConexionAsync();
            if (gdb == null)
                throw new InvalidOperationException(
                    "No se pudo obtener conexión a la Geodatabase. " +
                    "Verifique que haya un mapa activo con capas cargadas y conexión SDE.");
            return gdb;
        }

        // ---------------------------------------------------------------
        //  TryObtenerConexionAsync
        //  Versión segura — devuelve null en lugar de tirar excepción.
        //  Úsala desde callers automáticos (handlers de eventos) que pueden
        //  dispararse antes de que el mapa esté listo, para no spamear con
        //  excepciones de first-chance en el debugger.
        // ---------------------------------------------------------------
        public static async Task<Geodatabase> TryObtenerConexionAsync()
        {
            return await QueuedTask.Run(() =>
            {
                var mapa = MapView.Active?.Map;
                if (mapa == null) return (Geodatabase)null;

                // Candidatos en orden de prioridad: CapaFinal → CapaCampo → todas las capas
                var candidatas = new System.Collections.Generic.List<FeatureLayer>();

                if (!string.IsNullOrEmpty(SesionApp.CapaFinal))
                {
                    var c = BuscarCapaEnMapa(SesionApp.CapaFinal);
                    if (c != null) candidatas.Add(c);
                }
                if (!string.IsNullOrEmpty(SesionApp.CapaCampo))
                {
                    var c = BuscarCapaEnMapa(SesionApp.CapaCampo);
                    if (c != null) candidatas.Add(c);
                }

                candidatas.AddRange(
                    mapa.GetLayersAsFlattenedList().OfType<FeatureLayer>());

                foreach (var capa in candidatas)
                {
                    var gdb = TryObtenerGeodatabase(capa);
                    if (gdb != null) return gdb;
                }

                return null;
            });
        }

        // Helper defensivo — devuelve null si la capa no tiene tabla o datastore válido.
        // Evita NullReferenceException de "first-chance" que interrumpen el debugger.
        private static Geodatabase TryObtenerGeodatabase(FeatureLayer capa)
        {
            if (capa == null) return null;
            try
            {
                var table = capa.GetTable();
                if (table == null) return null;
                var ds = table.GetDatastore();
                return ds as Geodatabase;
            }
            catch
            {
                return null;
            }
        }

        // ---------------------------------------------------------------
        //  BuscarCapaEnMapa
        //  Reemplaza: BuscarCapa(string pNombreCapa) con UID hardcodeado
        //
        //  IMPORTANTE: Este método debe llamarse DENTRO de QueuedTask.Run
        //  cuando se usa en conjunto con operaciones de GDB.
        //  Si solo necesitás la capa para leer su nombre en la UI,
        //  podés llamarlo directo (acceso a Map es thread-safe en Pro SDK).
        // ---------------------------------------------------------------
        public static FeatureLayer BuscarCapaEnMapa(string nombreCapa)
        {
            if (string.IsNullOrEmpty(nombreCapa)) return null;

            var mapa = MapView.Active?.Map;
            if (mapa == null) return null;

            return mapa.GetLayersAsFlattenedList()
                       .OfType<FeatureLayer>()
                       .FirstOrDefault(l =>
                       {
                           // Aplica la misma lógica de strip que ObtenerNombreCapasAsync:
                           // "ONT.ONT_MuestrasCampo2" → "ONT_MuestrasCampo2"
                           string nombre = l.Name.Contains('.')
                               ? l.Name.Split('.').Last()
                               : l.Name;

                           return nombre.Equals(nombreCapa, StringComparison.OrdinalIgnoreCase);
                       });
        }

        // ---------------------------------------------------------------
        //  ValidarEntornoDeMapasAsync
        //  Reemplaza: InicializarWorspace() con MessageBox.Show adentro
        //
        //  CAMBIO CRÍTICO: Ya NO muestra MessageBox aquí.
        //  Lanza InvalidOperationException con el mensaje.
        //  El botón/ViewModel que llama a este método hace el catch
        //  y muestra el MessageBox en el UI thread.
        //
        //  Uso desde el ViewModel:
        //    try   { await AppDbContext.ValidarEntornoDeMapasAsync(); }
        //    catch (InvalidOperationException ex)
        //    { MessageBox.Show(ex.Message, "ONT Hacienda"); }
        // ---------------------------------------------------------------
        public static async Task ValidarEntornoDeMapasAsync()
        {
            await QueuedTask.Run(() =>
            {
                var mapa = MapView.Active?.Map;

                if (mapa == null)
                    throw new InvalidOperationException(
                        "No hay un mapa activo. " +
                        "Abra un mapa antes de iniciar el Add-in.");

                // Usa los nombres configurados por el usuario en la pestaña Configuración.
                // Si SesionApp está vacío significa que el usuario no guardó la configuración todavía.
                var capasCriticas = new[]
                {
                    (nombre: SesionApp.CapaCampo,     label: "Capa Campo"),
                    (nombre: SesionApp.CapaPostCampo,  label: "Capa PostCampo"),
                    (nombre: SesionApp.CapaFinal,      label: "Capa Final"),
                    (nombre: SesionApp.CapaDistritos,  label: "Capa Distritos"),
                };

                foreach (var (nombre, label) in capasCriticas)
                {
                    if (string.IsNullOrEmpty(nombre))
                        throw new InvalidOperationException(
                            $"La configuración está incompleta. Guardá la configuración de capas antes de continuar.");

                    var capa = BuscarCapaEnMapa(nombre);

                    if (capa == null)
                        throw new InvalidOperationException(
                            $"{label} '{nombre}' no encontrada en el mapa.\n" +
                            $"Verifique que esté cargada y que el nombre coincida exactamente.");
                }
            });
        }

        // ---------------------------------------------------------------
        //  ObtenerNombreCapasAsync
        //  Reemplaza: ObtenerNombreCapas() con UID hardcodeado y cast COM
        //  Devuelve solo capas de tipo Point o Polygon.
        // ---------------------------------------------------------------
        // ---------------------------------------------------------------
        //  ObtenerConexionSync
        //  Versión sincrónica para llamarse DENTRO de QueuedTask.Run.
        // ---------------------------------------------------------------
        public static Geodatabase ObtenerConexionSync()
        {
            var mapa = MapView.Active?.Map;
            if (mapa == null)
                throw new InvalidOperationException("No hay un mapa activo.");

            var candidatas = new System.Collections.Generic.List<FeatureLayer>();

            if (!string.IsNullOrEmpty(SesionApp.CapaFinal))
            {
                var c = BuscarCapaEnMapa(SesionApp.CapaFinal);
                if (c != null) candidatas.Add(c);
            }
            if (!string.IsNullOrEmpty(SesionApp.CapaCampo))
            {
                var c = BuscarCapaEnMapa(SesionApp.CapaCampo);
                if (c != null) candidatas.Add(c);
            }
            candidatas.AddRange(mapa.GetLayersAsFlattenedList().OfType<FeatureLayer>());

            foreach (var capa in candidatas)
            {
                var gdb = TryObtenerGeodatabase(capa);
                if (gdb != null) return gdb;
            }

            throw new InvalidOperationException(
                "No se pudo obtener conexión a la Geodatabase.");
        }

        // ---------------------------------------------------------------
        //  ObtenerConexionCapaAsync
        //  Obtiene la GDB directamente desde la capa indicada.
        //  Úsalo cuando la capa puede ser de una conexión distinta
        //  a la de las capas de muestras (ej: Distritos, ZonasH).
        // ---------------------------------------------------------------
        public static async Task<Geodatabase> ObtenerConexionCapaAsync(string nombreCapa)
        {
            return await QueuedTask.Run(() =>
            {
                if (string.IsNullOrEmpty(nombreCapa))
                    throw new InvalidOperationException(
                        "La capa no está configurada. Guardá la configuración antes de continuar.");

                var capa = BuscarCapaEnMapa(nombreCapa);
                if (capa == null)
                    throw new InvalidOperationException(
                        $"Capa '{nombreCapa}' no encontrada en el mapa. Verificá la configuración.");

                var table = capa.GetTable();
                if (table == null)
                    throw new InvalidOperationException(
                        $"La capa '{nombreCapa}' no tiene una tabla asociada.");

                var datastore = table.GetDatastore();
                if (datastore is not Geodatabase gdb)
                    throw new InvalidOperationException(
                        $"La capa '{nombreCapa}' no está en una Geodatabase SDE.");

                return gdb;
            });
        }

        // ---------------------------------------------------------------
        //  ObtenerNombreFC
        //  Dado el nombre de la capa en el Contents, devuelve el nombre
        //  REAL y COMPLETO (calificado) de la Feature Class en la GDB.
        //  En enterprise SDE incluye el prefijo de owner/esquema
        //  (p.ej. "ONTP_2026.DBO.DISTRITOS"); OpenDataset en SQL Server
        //  EXIGE ese nombre calificado — recortarlo provoca
        //  "The table was not found". En File GDB el nombre no lleva
        //  punto, así que se devuelve igual.
        //  Ejemplo SDE: FC "ONTP_2026.DBO.DISTRITOS" → se devuelve igual.
        //           File GDB: "Distritos" → "Distritos".
        //  Debe llamarse DENTRO de QueuedTask.Run.
        // ---------------------------------------------------------------
        public static string ObtenerNombreFC(string nombreCapa)
        {
            if (string.IsNullOrEmpty(nombreCapa)) return nombreCapa;
            try
            {
                var capa = BuscarCapaEnMapa(nombreCapa);
                if (capa == null) return nombreCapa;
                // Conservar el nombre calificado (owner.FC): OpenDataset lo
                // requiere en SDE. NO recortar el esquema.
                return capa.GetTable().GetName();
            }
            catch { return nombreCapa; }
        }

        public static async Task<Dictionary<string, string>> ObtenerNombreCapasAsync()
        {
            return await QueuedTask.Run(() =>
            {
                var resultado = new Dictionary<string, string>();
                var mapa = MapView.Active?.Map;
                if (mapa == null) return resultado;

                var capas = mapa.GetLayersAsFlattenedList()
                                .OfType<FeatureLayer>();

                foreach (var capa in capas)
                {
                    try
                    {
                        var tipo = capa.ShapeType;
                        if (tipo != esriGeometryType.esriGeometryPoint &&
                            tipo != esriGeometryType.esriGeometryPolygon)
                            continue;

                        string nombre = capa.Name;
                        if (nombre.Contains('.'))
                            nombre = nombre.Split('.').Last();

                        if (!resultado.ContainsKey(nombre))
                            resultado.Add(nombre, nombre);
                    }
                    catch { /* capa con metadatos incompletos — se ignora */ }
                }

                return resultado;
            });
        }
    }
}