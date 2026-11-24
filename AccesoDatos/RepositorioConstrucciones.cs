using ArcGIS.Core.Data;
using ArcGIS.Desktop.Editing;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.AccesoDatos
{
    public class RepositorioConstrucciones
    {
        // ---------------------------------------------------------------
        //  Nombres de tablas — igual que en RepositorioMuestras
        //  Reemplaza: tablaConstrucciones, tablaTipologiasConstructivas,
        //             tablaDepreciacionEstado (variables sueltas en Conexion)
        // ---------------------------------------------------------------
        // Calificadas con el esquema (ej "SDE.Construcciones") vía SesionApp.Calificar:
        // bajo autenticación SO el nombre pelado da "the table was not found".
        private static string TBL_CONSTRUCCIONES     => SesionApp.Calificar("Construcciones");
        private static string TBL_TIPOLOGIAS         => SesionApp.Calificar("TipologiasConstructivas");
        private static string TBL_DEPRECIACION_ESTADO => SesionApp.Calificar("DepreciacionEstado");

        private readonly Geodatabase _gdb;

        public RepositorioConstrucciones(Geodatabase gdb)
        {
            _gdb = gdb;
        }

        // ===============================================================
        //  LECTURA
        // ===============================================================

        // ---------------------------------------------------------------
        //  ObtenerConstruccionesAsync
        //  Reemplaza: ObtenerConstrucciones(string pCodigoZona, int pNumeroMuestra)
        //
        //  CAMBIOS:
        //  - IFeatureCursor + IRow → RowCursor con using
        //  - FindField en loop → acceso por nombre directo (Pro SDK lo cachea)
        //  - MessageBox → excepción que sube al ViewModel
        // ---------------------------------------------------------------
        public async Task<List<Construccion>> ObtenerConstruccionesAsync(
            string codigoZona, int numeroMuestra)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            var lista = new List<Construccion>();

            await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"CodigoZona = '{codigoZona}' " +
                                  $"AND NumeroMuestra = {numeroMuestra}",
                    SubFields = "*"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_CONSTRUCCIONES);
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    lista.Add(MapearFilaAConstruccion(row));
                }
            });

            return lista;
        }

        // ---------------------------------------------------------------
        //  ObtenerTipoConstruccionAsync
        //  Reemplaza: ObtenerTipoConstruccion(string codigoTipoConstruccion)
        //             + ObtenerTiposConstrucciones() que devolvía
        //               AutoCompleteStringCollection (WinForms — no existe en Pro)
        //
        //  CAMBIO: AutoCompleteStringCollection → List<string>
        //  El ComboBox / AutoComplete de WPF los acepta nativamente.
        // ---------------------------------------------------------------
        public async Task<TipoConstruccion> ObtenerTipoConstruccionAsync(
            string codigoTipoConstruccion)
        {
            return await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"CODIGO_TIPO_CONSTRUCCION = '{codigoTipoConstruccion}'",
                    SubFields = "EDAD_UTIL, VALOR"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_TIPOLOGIAS);
                using var cursor = tabla.Search(filtro, false);

                if (!cursor.MoveNext()) return null;

                using var row = cursor.Current;
                return new TipoConstruccion
                {
                    EdadUtil = ObtenerIntSeguro(row, "EDAD_UTIL"),
                    Valor = ObtenerFloatSeguro(row, "VALOR")
                };
            });
        }

        // ---------------------------------------------------------------
        //  ObtenerCodigosTipologiasAsync
        //  Reemplaza: ObtenerTiposConstrucciones() → AutoCompleteStringCollection
        //  Devuelve List<string> para binding en WPF
        // ---------------------------------------------------------------
        public async Task<List<string>> ObtenerCodigosTipologiasAsync()
        {
            var codigos = new List<string>();

            await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter { SubFields = "CODIGO_TIPO_CONSTRUCCION" };

                using var tabla = _gdb.OpenDataset<Table>(TBL_TIPOLOGIAS);
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    var codigo = ObtenerStringSeguro(row, "CODIGO_TIPO_CONSTRUCCION");
                    if (!string.IsNullOrEmpty(codigo))
                        codigos.Add(codigo);
                }
            });

            return codigos;
        }

        // ---------------------------------------------------------------
        //  ObtenerValorDepreciacionEstadoAsync
        //  Reemplaza: ObtenerValorDepreciacionEstado(string pCodEstadoConstruccion)
        // ---------------------------------------------------------------
        public async Task<double> ObtenerValorDepreciacionEstadoAsync(
            string codEstadoConstruccion)
        {
            return await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"Estado = {codEstadoConstruccion}",
                    SubFields = "Valor"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_DEPRECIACION_ESTADO);
                using var cursor = tabla.Search(filtro, false);

                if (!cursor.MoveNext()) return 0.0;

                using var row = cursor.Current;
                return ObtenerDoubleSeguro(row, "Valor");
            });
        }

        // ===============================================================
        //  ESCRITURA
        // ===============================================================

        // ---------------------------------------------------------------
        //  InsertarConstruccionesAsync
        //  Reemplaza: InsertarConstrucciones(List<Construccion>) +
        //             InsertarConstruccion(Construccion) privado
        //
        //  CAMBIOS:
        //  - IEditor.StartOperation/StopOperation → EditOperation (con
        //    rollback automático si falla)
        //  - ICursor.Insert + CreateRowBuffer → op.Create con diccionario
        //  - Toda la lista en UNA sola operación transaccional
        // ---------------------------------------------------------------
        public async Task InsertarConstruccionesAsync(
            List<Construccion> listaConstrucciones)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            if (listaConstrucciones == null || listaConstrucciones.Count == 0)
                return;

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation { Name = "Insertar Construcciones" };
                using var tabla = _gdb.OpenDataset<Table>(TBL_CONSTRUCCIONES);

                foreach (var construccion in listaConstrucciones)
                    op.Create(tabla, MapearConstruccionADiccionario(construccion));

                // ExecuteAsync hace el commit. Si falla, rollback automático.
                // No necesitamos try/catch aquí — la excepción sube al ViewModel.
                if (!op.Execute())
                    throw new Exception(
                        $"La operación de inserción falló: {op.ErrorMessage}");
            });
        }

        // ---------------------------------------------------------------
        //  EliminarConstruccionesAsync
        //  Reemplaza: EliminarConstrucciones(string pCodigoZona, int pNumeroMuestra)
        //
        //  CAMBIO: row.Delete() directo → EditOperation para que el
        //  Undo/Redo de Pro SDK funcione correctamente.
        // ---------------------------------------------------------------
        public async Task EliminarConstruccionesAsync(
            string codigoZona, int numeroMuestra)
        {
            await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"CodigoZona = '{codigoZona}' " +
                                  $"AND NumeroMuestra = {numeroMuestra}",
                    SubFields = "OBJECTID"  // Solo necesitamos el OID para borrar
                };

                var op = new EditOperation { Name = "Eliminar Construcciones" };

                using var tabla = _gdb.OpenDataset<Table>(TBL_CONSTRUCCIONES);
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    op.Delete(row);
                }

                // Si no había construcciones que borrar, la operación queda vacía:
                // op.Execute() devolvería false con "No edits producing database changes
                // were found", pero NO es un error (p. ej. muestra nueva o sin construcciones).
                if (op.IsEmpty)
                    return;

                if (!op.Execute())
                    throw new Exception(
                        $"La operación de eliminación falló: {op.ErrorMessage}");
            });
        }

        // ===============================================================
        //  MAPEADOR PRIVADO
        //  Reemplaza el bloque get_Value(Fields.FindField()) triplicado
        // ===============================================================

        // ---------------------------------------------------------------
        //  MapearFilaAConstruccion — Lectura GDB → Objeto
        //  Nota: EstadoConstruccion viene del campo "EstadoConservacion"
        //  (nombre diferente en la tabla vs el objeto — igual que el legacy)
        // ---------------------------------------------------------------
        private static Construccion MapearFilaAConstruccion(Row row) => new()
        {
            CodigoZona = ObtenerStringSeguro(row, "CodigoZona"),
            NumeroMuestra = ObtenerIntSeguro(row, "NumeroMuestra"),
            TipoConstruccion = ObtenerStringSeguro(row, "TipoConstruccion"),
            AreaConstruccion = ObtenerDoubleSeguro(row, "AreaConstruccion"),
            Edad = ObtenerDoubleSeguro(row, "Edad"),
            EstadoConstruccion = ObtenerStringSeguro(row, "EstadoConservacion"),
            VidaUtil = ObtenerStringSeguro(row, "VidaUtil"),
            DeprecEdad = ObtenerDoubleSeguro(row, "DeprecEdad"),
            DeprecEstado = ObtenerDoubleSeguro(row, "DeprecEstado"),
            FactorFinal = ObtenerDoubleSeguro(row, "FactorFinal"),
            ValorConstruccion = ObtenerDoubleSeguro(row, "ValorConstruccion"),
            ValorTipologia = ObtenerDoubleSeguro(row, "ValorTipologia")
        };

        // ---------------------------------------------------------------
        //  MapearConstruccionADiccionario — Objeto → GDB (para EditOperation)
        //  Reemplaza: pRowBuffer.set_Value(pRowBuffer.Fields.FindField(...))
        //  La lógica -1 = null es la misma que tenías en el código legacy.
        // ---------------------------------------------------------------
        private static Dictionary<string, object> MapearConstruccionADiccionario(
            Construccion c) => new()
            {
                ["CodigoZona"] = c.CodigoZona,
                ["NumeroMuestra"] = c.NumeroMuestra,
                ["TipoConstruccion"] = string.IsNullOrEmpty(c.TipoConstruccion)
                                    ? (object)DBNull.Value
                                    : c.TipoConstruccion,
                ["AreaConstruccion"] = c.AreaConstruccion == -1
                                    ? (object)DBNull.Value
                                    : c.AreaConstruccion,
                ["Edad"] = c.Edad == -1
                                    ? (object)DBNull.Value
                                    : c.Edad,
                ["EstadoConservacion"] = c.EstadoConstruccion,
                ["VidaUtil"] = c.VidaUtil,
                ["DeprecEdad"] = c.DeprecEdad,
                ["DeprecEstado"] = c.DeprecEstado,
                ["FactorFinal"] = c.FactorFinal,
                ["ValorConstruccion"] = c.ValorConstruccion == -1
                                    ? (object)DBNull.Value
                                    : c.ValorConstruccion,
                ["ValorTipologia"] = c.ValorTipologia
            };

        // ===============================================================
        //  HELPERS DE CONVERSIÓN SEGURA
        //  Mismo patrón que RepositorioMuestras — sin duplicar lógica
        //  entre repositorios porque cada clase tiene los suyos privados.
        //  Si en el futuro querés compartirlos, los movemos a una clase
        //  estática GdbHelper en AccesoDatos.
        // ===============================================================
        private static string ObtenerStringSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? "" : v.ToString().Trim();
        }

        private static double ObtenerDoubleSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? 0.0 : Convert.ToDouble(v);
        }

        private static int ObtenerIntSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v);
        }

        private static float ObtenerFloatSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? 0f : Convert.ToSingle(v);
        }
    }
}