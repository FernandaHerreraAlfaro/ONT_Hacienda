using ArcGIS.Core.Data;
using ArcGIS.Desktop.Editing;
using ArcGIS.Desktop.Framework.Threading.Tasks;
// Asegúrate de tener el using de tu clase SesionApp y Muestra
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.AccesoDatos
{
    public class RepositorioMuestras
    {
        private readonly Geodatabase _gdb;

        // Fallbacks si la configuración no fue guardada todavía
        private const string DEFAULT_CAMPO     = "MuestrasCampo";
        private const string DEFAULT_POSCAMPO  = "MuestrasPosCampo";
        private const string DEFAULT_FINAL     = "MuestrasFinal";

        // Nombres reales de FC resueltos al guardar la configuración
        private string TBL_MUESTRAS_CAMPO    => string.IsNullOrEmpty(SesionApp.FcCampo)     ? DEFAULT_CAMPO    : SesionApp.FcCampo;
        private string TBL_MUESTRAS_POSCAMPO => string.IsNullOrEmpty(SesionApp.FcPostCampo) ? DEFAULT_POSCAMPO : SesionApp.FcPostCampo;
        private string TBL_MUESTRAS_FINAL    => string.IsNullOrEmpty(SesionApp.FcFinal)     ? DEFAULT_FINAL    : SesionApp.FcFinal;

        public RepositorioMuestras(Geodatabase gdb)
        {
            _gdb = gdb;
        }

        // --- 1. MÉTODOS PÚBLICOS (Tus métodos migrados) ---

        public async Task<List<Muestra>> ObtenerMuestrasFinalAsync(
            string codProv, string codCant = null, string codDist = null, string codZona = null)
        {
            return await EjecutarConsultaMuestrasAsync(TBL_MUESTRAS_FINAL, codProv, codCant, codDist, codZona);
        }

        public async Task<List<Muestra>> ObtenerMuestrasCampoAsync(
            string codProv, string codCant = null, string codDist = null, string codZona = null)
        {
            return await EjecutarConsultaMuestrasAsync(TBL_MUESTRAS_CAMPO, codProv, codCant, codDist, codZona);
        }

        public async Task<Muestra> ObtenerMuestraEspecificaAsync(string concatenado, string codZona, string numMuestra, bool esFinal = false)
        {
            string tabla = esFinal ? TBL_MUESTRAS_FINAL : TBL_MUESTRAS_CAMPO;

            return await QueuedTask.Run(() =>
            {
                // El concatenado canónico es prov(1)+cant(2)+dist(2) (= CONCATENAD, 5 chars).
                // Normalizamos cada pieza por si llegara un código acumulativo de la tabla
                // Distritos nueva ("601"/"60103"); es idempotente para la tabla ONT.
                string codProv = UbicacionCodigo.Provincia(concatenado.Substring(0, 1));
                string codCant = UbicacionCodigo.Segmento(concatenado.Substring(1, 2));
                string codDist = UbicacionCodigo.Segmento(concatenado.Substring(3, 2));

                string where = $"CODIGO_PROVINCIA = '{codProv}' AND CODIGO_CANTON = '{codCant}' AND CODIGO_DISTRITO = '{codDist}' AND NU_MUESTRA = {numMuestra}";
                if (!string.IsNullOrEmpty(codZona))
                    where += $" AND cod_ZonaH = '{codZona}'";

                using (var fc = _gdb.OpenDataset<FeatureClass>(tabla))
                using (var cursor = fc.Search(new QueryFilter { WhereClause = where }, false))
                {
                    if (cursor.MoveNext())
                    {
                        using (var row = cursor.Current)
                        {
                            return MapearFilaAMuestra(row);
                        }
                    }
                }
                return null;
            });
        }


        // --- 2. EL MOTOR PRIVADO (Nivel Pro) ---

        // Motor flexible: solo agrega al WHERE los códigos que tengan valor
        private async Task<List<Muestra>> EjecutarConsultaMuestrasAsync(
            string nombreTabla, string codProv, string codCant, string codDist, string codZona)
        {
            var lista = new List<Muestra>();

            if (string.IsNullOrEmpty(codProv)) return lista;

            // Normaliza los combos de la tabla Distritos nueva (acumulativos: cantón "601",
            // distrito "60103") a los segmentos puros (prov 1 díg, cant/dist 2 díg) que
            // guardan las tablas de Muestras. Idempotente para la tabla ONT.
            codProv = UbicacionCodigo.Provincia(codProv);
            if (!string.IsNullOrEmpty(codCant)) codCant = UbicacionCodigo.Segmento(codCant);
            if (!string.IsNullOrEmpty(codDist)) codDist = UbicacionCodigo.Segmento(codDist);

            await QueuedTask.Run(() =>
            {
                var condiciones = new System.Collections.Generic.List<string>();
                condiciones.Add($"CODIGO_PROVINCIA = '{codProv}'");

                if (!string.IsNullOrEmpty(codCant))
                    condiciones.Add($"CODIGO_CANTON = '{codCant}'");
                if (!string.IsNullOrEmpty(codDist))
                    condiciones.Add($"CODIGO_DISTRITO = '{codDist}'");
                if (!string.IsNullOrEmpty(codZona))
                    condiciones.Add($"cod_ZonaH = '{codZona}'");

                string where = string.Join(" AND ", condiciones);

                using (var fc = _gdb.OpenDataset<FeatureClass>(nombreTabla))
                using (var cursor = fc.Search(new QueryFilter { WhereClause = where }, false))
                {
                    while (cursor.MoveNext())
                    {
                        using (var row = cursor.Current)
                        {
                            lista.Add(MapearFilaAMuestra(row));
                        }
                    }
                }
            });

            return lista;
        }

        // --- 3. EL MAPEADOR (Adiós a 200 líneas repetidas) ---
        private Muestra MapearFilaAMuestra(Row row)
        {
            var muestra = new Muestra
            {
                // Identificadores y Ubicación
                NumeroMuestra = ObtenerLongSeguro(row, "NU_MUESTRA"),
                CodigoProvincia = ObtenerStringSeguro(row, "CODIGO_PROVINCIA"),
                CodigoCanton = ObtenerStringSeguro(row, "CODIGO_CANTON"),
                CodigoDistrito = ObtenerStringSeguro(row, "CODIGO_DISTRITO"),
                CodZonah = ObtenerStringSeguro(row, "cod_ZonaH"),
                CodigoZona = ObtenerDoubleSeguro(row, "CODIGO_ZONA"),
                Ubicacion = ObtenerStringSeguro(row, "UBICACION"),
                Direccion = ObtenerStringSeguro(row, "Dirreccion"), // Nota: Mantuve tu error de tipeo original en la BD
                NombreBarrio = ObtenerStringSeguro(row, "Nombre_Barrio"),

                // Fechas y Responsables
                Anno = ObtenerStringSeguro(row, "ANNO"),
                Fecha = ObtenerStringSeguro(row, "FECHA"),
                Responsable = ObtenerStringSeguro(row, "RESPONSABLE"),
                EditadoPor = ObtenerStringSeguro(row, "EditadoPor"),
                OntId = ObtenerStringSeguro(row, "ID_ONT"),

                // Características del Terreno
                Area = ObtenerDoubleSeguro(row, "AREA_Terreno"),
                Frente = ObtenerDoubleSeguro(row, "FRENTE"),
                Regularidad = ObtenerDoubleSeguro(row, "REGULARIDAD"),
                Nivel = ObtenerDoubleSeguro(row, "NIVEL"),
                Pendiente = ObtenerDoubleSeguro(row, "PENDIENTE"),
                CapacidadUsoSuelo = ObtenerStringSeguro(row, "CAPACIDAD_USO_SUELO"),
                Hidrologia = ObtenerStringSeguro(row, "HIDROLOGIA"),
                UsoInmueble = ObtenerStringSeguro(row, "USO_INMUEBLE"),
                Naturaleza = ObtenerStringSeguro(row, "Naturaleza"),
                TipoZona = ObtenerStringSeguro(row, "TIPO_ZONA"),
                ZHPreliminar = ObtenerStringSeguro(row, "ZHPreliminar"),
                TipoVia = ObtenerStringSeguro(row, "TIPO_VIA"),

                // Infraestructura y Servicios (Urbano)
                Acera = ObtenerIntSeguro(row, "ACERA"),
                Alumbrado = ObtenerIntSeguro(row, "ALUMBRADO"),
                CordonCano = ObtenerIntSeguro(row, "CORDON_CANO"),
                Electricidad = ObtenerIntSeguro(row, "ELECTRICIDAD"),
                Caneria = ObtenerIntSeguro(row, "CANERIA"),
                Servicios1 = ObtenerLongSeguro(row, "SERVICIOS1"),
                Servicios2 = ObtenerIntSeguro(row, "SERVICIOS2"),
                Telefono = ObtenerDoubleSeguro(row, "TELEFONO"),
                TelefonoFinca = ObtenerIntSeguro(row, "TELEFONO_FINCA"),

                // Construcción
                TipoConst = ObtenerStringSeguro(row, "Tipoconst"),
                EstadoConstruccion = ObtenerStringSeguro(row, "EstadoConstruccion"),
                EdadConstruccion = ObtenerDoubleSeguro(row, "EdadConstruccion"),
                AreaConstruccion = ObtenerDoubleSeguro(row, "AreaConstruccion"),
                ValorConstruccion = ObtenerDoubleSeguro(row, "ValorConstruccion"),
                VidaUtilConstruccion = ObtenerStringSeguro(row, "VidaUtilconstruccion"),

                // Valores e importes económicos
                ValorVm2 = ObtenerDoubleSeguro(row, "VALOR_C_M2"),
                ValorPedido = ObtenerDoubleSeguro(row, "Valor_Pedido"),
                ValorPedidoDolares = ObtenerDoubleSeguro(row, "ValorPedidoDolares"),
                TipoCambio = ObtenerDoubleSeguro(row, "TipoCambio"),
                ValorNegociado = ObtenerDoubleSeguro(row, "Valor_Negociado"),
                ValorTotalTerreno = ObtenerDoubleSeguro(row, "Valor_total_terreno"),
                ValorUnitarioTerreno = ObtenerDoubleSeguro(row, "Valor_unitario_terreno"),
                ValorUnitario20 = ObtenerDoubleSeguro(row, "Valor_unitario_20"),
                Negociacion = ObtenerIntSeguro(row, "Negociacion"),
                Comercializacion = ObtenerIntSeguro(row, "Comercializacion"),

                // Datos Complementarios
                Propietario = ObtenerStringSeguro(row, "Propietario"),
                NumeroFinca = ObtenerDoubleSeguro(row, "NUMERO_FINCA"),
                NumeroPlano = ObtenerStringSeguro(row, "Numero_Plano"),
                Email = ObtenerStringSeguro(row, "Email"),
                PaginaWeb = ObtenerStringSeguro(row, "Pagina_Web"),
                Observaciones = ObtenerStringSeguro(row, "OBSERVACIONES"),
                TipoMuestra = ObtenerStringSeguro(row, "TIPO_MUESTRA"),
                Imagen1 = ObtenerStringSeguro(row, "Imagen1"),
                Imagen2 = ObtenerStringSeguro(row, "Imagen2"),
                Imagen3 = ObtenerStringSeguro(row, "Imagen3")
            };

            // Lógica especial que tenías en tu código original para CondicionMuestra:
            string condicion = ObtenerStringSeguro(row, "CondicionMuestra");
            muestra.CondicionMuestra = string.IsNullOrEmpty(condicion) ? "5" : condicion;

            // TODO: La geometría (X, Y) en ArcGIS Pro se maneja diferente a ArcMap. 
            // Si necesitas leer las coordenadas del punto en el futuro, me avisas y lo agregamos.

            return muestra;
        }

        // --- 4. AYUDANTES DE CONVERSIÓN SEGURA ---
        // GeodatabaseFieldException si el campo no existe en el schema → retornar default

        private string ObtenerStringSeguro(Row row, string campo)
        {
            try
            {
                var valor = row[campo];
                return valor == DBNull.Value || valor == null ? "" : valor.ToString().Trim();
            }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseFieldException) { return ""; }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseEnterpriseException) { return ""; }
        }

        private double ObtenerDoubleSeguro(Row row, string campo)
        {
            try
            {
                var valor = row[campo];
                if (valor == DBNull.Value || valor == null || valor.ToString().Trim() == "") return 0;
                return Convert.ToDouble(valor);
            }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseFieldException) { return 0; }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseEnterpriseException) { return 0; }
        }

        private int ObtenerIntSeguro(Row row, string campo)
        {
            try
            {
                var valor = row[campo];
                if (valor == DBNull.Value || valor == null || valor.ToString().Trim() == "") return 0;
                return Convert.ToInt32(valor);
            }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseFieldException) { return 0; }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseEnterpriseException) { return 0; }
        }

        private long ObtenerLongSeguro(Row row, string campo)
        {
            try
            {
                var valor = row[campo];
                if (valor == DBNull.Value || valor == null || valor.ToString().Trim() == "") return 0;
                return Convert.ToInt64(valor);
            }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseFieldException) { return 0; }
            catch (ArcGIS.Core.Data.Exceptions.GeodatabaseEnterpriseException) { return 0; }
        }

        // --- MÉTODO DE ACTUALIZACIÓN ---
        public async Task<bool> ActualizarMuestraPoscampoAsync(Muestra pMuestra)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            return await QueuedTask.Run(() =>
            {
                // 1. Preparamos el entorno de edición seguro (Undo/Redo)
                EditOperation op = new EditOperation();
                op.Name = "Actualizar Muestra Poscampo";

                // 2. Construimos el filtro exacto
                string where = $"CODIGO_PROVINCIA = '{pMuestra.CodigoProvincia}' AND CODIGO_CANTON = '{pMuestra.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{pMuestra.CodigoDistrito}' AND cod_zonaH = '{pMuestra.CodZonah}' " +
                               $"AND NU_MUESTRA = {pMuestra.NumeroMuestra}";

                QueryFilter filtro = new QueryFilter { WhereClause = where };

                // 3. Abrimos la tabla y buscamos la fila
                using (var fc = _gdb.OpenDataset<FeatureClass>(TBL_MUESTRAS_POSCAMPO))
                using (var cursor = fc.Search(filtro, false))
                {
                    while (cursor.MoveNext())
                    {
                        using (var row = cursor.Current)
                        {
                            // 4. Mapeamos los datos al nuevo estilo (Diccionario)
                            var valoresAActualizar = MapearMuestraADiccionarioDeEdicion(pMuestra);

                            // Le inyectamos los datos de auditoría usando nuestra nueva clase de Sesión
                            valoresAActualizar["EditadoPor"] = $"{SesionApp.RolActual}/{SesionApp.UsuarioActual}";

                            // 5. ¡LA MAGIA! Le pasamos el diccionario completo a la operación de edición
                            op.Modify(row, PrepararValores(fc, valoresAActualizar));
                        }
                    }
                }

                // 6. Ejecutamos la operación. Retorna true si todo se guardó correctamente en SQL Server.
                return EjecutarOperacion(op, "Actualizar Poscampo");
            });
        }

        // --- AYUDANTE DE EDICIÓN (Privado) ---
        // Construye un diccionario listo para inyectarse en la base de datos
        private Dictionary<string, object> MapearMuestraADiccionarioDeEdicion(Muestra m)
        {
            var dict = new Dictionary<string, object>();

            // Usamos nuestro método ValidarNulo para evitar los if/else de DBNull
            dict["ACERA"] = ValidarNulo(m.Acera, -1);
            dict["ALUMBRADO"] = m.Alumbrado;
            dict["ANNO"] = m.Anno;
            dict["AREA_Terreno"] = ValidarNulo(m.Area, -1.0);
            dict["AreaConstruccion"] = ValidarNulo(m.AreaConstruccion, -1.0);
            dict["CANERIA"] = m.Caneria;
            dict["CAPACIDAD_USO_SUELO"] = ValidarNulo(m.CapacidadUsoSuelo, null);

            // Llaves (IDs)
            dict["CODIGO_CANTON"] = m.CodigoCanton;
            dict["CODIGO_DISTRITO"] = m.CodigoDistrito;
            dict["CODIGO_PROVINCIA"] = m.CodigoProvincia;
            dict["CODIGO_ZONA"] = m.CodigoZona;
            dict["cod_ZonaH"] = m.CodZonah;

            // Más datos...
            dict["CORDON_CANO"] = ValidarNulo(m.CordonCano, -1);
            dict["EdadConstruccion"] = ValidarNulo(m.EdadConstruccion, -1.0);
            dict["ELECTRICIDAD"] = ValidarNulo(m.Electricidad, -1);
            dict["EstadoConstruccion"] = m.EstadoConstruccion;
            dict["FECHA"] = m.Fecha;
            dict["FRENTE"] = ValidarNulo(m.Frente, -1.0);
            dict["HIDROLOGIA"] = ValidarNulo(m.Hidrologia, null);

            // Imágenes y otros
            dict["Imagen1"] = m.Imagen1;
            dict["Imagen2"] = m.Imagen2;
            dict["Imagen3"] = m.Imagen3;
            dict["NIVEL"] = ValidarNulo(m.Nivel, 0.0);
            dict["NUMERO_FINCA"] = m.NumeroFinca;
            dict["NU_MUESTRA"] = m.NumeroMuestra;
            dict["OBSERVACIONES"] = m.Observaciones;
            dict["PENDIENTE"] = ValidarNulo(m.Pendiente, -1.0);
            dict["REGULARIDAD"] = ValidarNulo(m.Regularidad, -1.0);
            dict["RESPONSABLE"] = m.Responsable;
            dict["SERVICIOS1"] = ValidarNulo(m.Servicios1, 0L);
            dict["SERVICIOS2"] = ValidarNulo(m.Servicios2, -1);
            dict["TELEFONO"] = m.Telefono;
            dict["TELEFONO_FINCA"] = m.TelefonoFinca;
            dict["TipoConst"] = ValidarNulo(m.TipoConst, null);
            dict["TIPO_MUESTRA"] = m.TipoMuestra;
            dict["TIPO_VIA"] = ValidarNulo(m.TipoVia, null);
            dict["TIPO_ZONA"] = ValidarNulo(m.TipoZona, null);
            dict["UBICACION"] = ValidarNulo(m.Ubicacion, null);
            dict["USO_INMUEBLE"] = ValidarNulo(m.UsoInmueble, null);
            dict["ValorConstruccion"] = ValidarNulo(m.ValorConstruccion, -1.0);
            dict["VALOR_C_M2"] = m.ValorVm2;
            dict["VidaUtilconstruccion"] = ValidarNulo(m.VidaUtilConstruccion, null);
            dict["ZHPreliminar"] = m.ZHPreliminar;
            dict["Naturaleza"] = m.Naturaleza;
            dict["Email"] = m.Email;
            dict["Nombre_Barrio"] = m.NombreBarrio;
            dict["Pagina_Web"] = m.PaginaWeb;

            // Valores monetarios
            dict["Valor_Pedido"] = m.ValorPedido;
            dict["ValorPedidoDolares"] = m.ValorPedidoDolares;
            dict["TipoCambio"] = m.TipoCambio;
            dict["Negociacion"] = m.Negociacion;
            dict["Comercializacion"] = m.Comercializacion;
            dict["Valor_Negociado"] = m.ValorNegociado;
            dict["Valor_total_terreno"] = m.ValorTotalTerreno;
            dict["Valor_unitario_terreno"] = ValidarNulo(m.ValorUnitarioTerreno, -1.0);
            dict["Valor_unitario_20"] = m.ValorUnitario20;

            // Resto de datos
            dict["Dirreccion"] = m.Direccion;
            dict["Propietario"] = m.Propietario;
            dict["Numero_Plano"] = m.NumeroPlano;
            dict["CondicionMuestra"] = m.CondicionMuestra;

            return dict;
        }

        /// <summary>
        /// Compara el valor actual con el valor considerado como "Inválido" en el objeto.
        /// Si coinciden, devuelve null (para que la BD guarde un nulo real en SQL).
        /// </summary>
        private object ValidarNulo(object valor, object valorInvalido)
        {
            if (valor == null) return null;
            if (valor.Equals(valorInvalido)) return null;
            return valor;
        }

        // --- DIAGNÓSTICO DE GUARDADO ---
        // Motivo del último fallo de edición (op.ErrorMessage o "0 filas"), para que la
        // UI muestre la causa real en vez de un genérico "No se pudo guardar".
        public string UltimoError { get; private set; }

        private bool EjecutarOperacion(EditOperation op, string contexto)
        {
            if (op.IsEmpty)
            {
                // Execute() de una operación vacía devuelve false sin mensaje: pasa cuando
                // el WHERE no encontró la fila (prov/cant/dist/zona/# no coinciden).
                UltimoError = $"{contexto}: no se encontró la fila de la muestra en la capa.";
                return false;
            }
            bool ok = op.Execute();
            if (!ok)
                UltimoError = $"{contexto}: {op.ErrorMessage}";
            return ok;
        }

        // Deja en el diccionario solo los campos que existen y son editables en la tabla
        // destino (las 3 capas de muestras no tienen exactamente el mismo esquema) y
        // convierte strings a tipo del campo: "" → null en campos no-texto (p.ej. FECHA
        // Date leída como "" cuando venía nula) y texto → fecha/número cuando corresponde.
        // Un solo campo inexistente o mal tipado hace fallar TODA la EditOperation.
        private static Dictionary<string, object> PrepararValores(Table tabla, Dictionary<string, object> valores)
        {
            var campos = tabla.GetDefinition().GetFields()
                .Where(f => f.IsEditable)
                .ToDictionary(f => f.Name, f => f, StringComparer.OrdinalIgnoreCase);

            var resultado = new Dictionary<string, object>();
            foreach (var kv in valores)
            {
                if (!campos.TryGetValue(kv.Key, out var campo)) continue;
                resultado[campo.Name] = ConvertirAlTipo(kv.Value, campo);
            }
            return resultado;
        }

        private static object ConvertirAlTipo(object valor, Field campo)
        {
            if (valor == null || valor == DBNull.Value) return null;
            if (valor is not string s) return valor;

            switch (campo.FieldType)
            {
                case FieldType.String:
                    return campo.Length > 0 && s.Length > campo.Length ? s.Substring(0, campo.Length) : s;
                case FieldType.Date:
                    if (string.IsNullOrWhiteSpace(s)) return null;
                    if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out var d) ||
                        DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                        return d;
                    return null;
                case FieldType.Double:
                case FieldType.Single:
                case FieldType.Integer:
                case FieldType.SmallInteger:
                case FieldType.BigInteger:
                    if (string.IsNullOrWhiteSpace(s)) return null;
                    if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var n) ||
                        double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n))
                        return campo.FieldType is FieldType.Double or FieldType.Single ? n : (object)Convert.ToInt64(Math.Round(n));
                    return null;
                default:
                    return string.IsNullOrWhiteSpace(s) ? null : s;
            }
        }
        // --- ACTUALIZADOR MAESTRO DE MUESTRAS ---
        public async Task<bool> ActualizarMuestraGeneralAsync(Muestra pMuestra, string nombreTablaDestino)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            return await QueuedTask.Run(() =>
            {
                EditOperation op = new EditOperation();
                op.Name = $"Actualizar Muestra en {nombreTablaDestino}";

                string where = $"CODIGO_PROVINCIA = '{pMuestra.CodigoProvincia}' AND CODIGO_CANTON = '{pMuestra.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{pMuestra.CodigoDistrito}' AND cod_zonaH = '{pMuestra.CodZonah}' " +
                               $"AND NU_MUESTRA = {pMuestra.NumeroMuestra}";

                using (var fc = _gdb.OpenDataset<FeatureClass>(nombreTablaDestino))
                using (var cursor = fc.Search(new QueryFilter { WhereClause = where }, false))
                {
                    while (cursor.MoveNext())
                    {
                        using (var row = cursor.Current)
                        {
                            var valores = MapearMuestraADiccionarioDeEdicion(pMuestra);
                            valores["EditadoPor"] = $"{SesionApp.RolActual}/{SesionApp.UsuarioActual}";
                            op.Modify(row, PrepararValores(fc, valores));
                        }
                    }
                }
                return EjecutarOperacion(op, $"Actualizar {nombreTablaDestino}");
            });
        }

        // --- REEMPLAZO DIRECTO DE TUS MÉTODOS DE LA UI ---

        // Esto reemplaza tu public void ActualizarMuestraFinal(Muestra pMuestra, Boolean nuevaMuestra)
        public async Task<bool> ProcesarActualizacionMuestraFinalAsync(Muestra pMuestra, bool esNuevaMuestra)
        {
            UltimoError = null;
            if (esNuevaMuestra)
            {
                // Si es nueva de cero, tu código original la insertaba/actualizaba en TODAS partes
                bool exitoCampo = await ActualizarMuestraGeneralAsync(pMuestra, TBL_MUESTRAS_CAMPO);

                // Si no existe en la final, la insertamos
                bool existeFinal = await ExisteMuestraAsync(TBL_MUESTRAS_FINAL, pMuestra);
                if (!existeFinal)
                {
                    // La geometría SIEMPRE se copia del punto que ya existe en Campo,
                    // igual que el legacy (InsertarMuestraFinal → SHAPE = ObtenerShape,
                    // Conexion.cs:1781). Sin SHAPE, el Create en un FC de puntos falla y
                    // la muestra no se crea en Final.
                    var geom = await ObtenerGeometriaDesdeCampoAsync(pMuestra);
                    await InsertarMuestraGenericaAsync(pMuestra, TBL_MUESTRAS_POSCAMPO, geom);
                    return await InsertarMuestraGenericaAsync(pMuestra, TBL_MUESTRAS_FINAL, geom);
                }
                return exitoCampo;
            }
            else
            {
                // Edición de muestra existente. Igual que el legacy
                // (ActualizarMuestraFinal, nuevaMuestra=false, Conexion.cs:1182-1378):
                // si todavía NO está en Final, se inserta en Poscampo + Final (primer
                // guardado de una muestra que solo existía en Campo, p.ej. cargada por
                // Buscar). Si ya está, se actualiza Final y, si es poscampo, también Poscampo.
                bool existeFinal = await ExisteMuestraAsync(TBL_MUESTRAS_FINAL, pMuestra);
                if (!existeFinal)
                {
                    // Copiar geometría del punto de Campo (ver nota arriba).
                    var geom = await ObtenerGeometriaDesdeCampoAsync(pMuestra);
                    if (geom == null)
                    {
                        UltimoError = $"La muestra {pMuestra.NumeroMuestra} (zona {pMuestra.CodZonah}, " +
                                      $"{pMuestra.CodigoProvincia}-{pMuestra.CodigoCanton}-{pMuestra.CodigoDistrito}) " +
                                      "no existe como punto en MuestrasCampo; no se puede crear en Final sin geometría.";
                        return false;
                    }
                    bool okPos = await InsertarMuestraGenericaAsync(pMuestra, TBL_MUESTRAS_POSCAMPO, geom);
                    string errPos = okPos ? null : UltimoError;
                    bool okFin = await InsertarMuestraGenericaAsync(pMuestra, TBL_MUESTRAS_FINAL, geom);
                    if (okFin && !okPos) UltimoError = errPos; // Final OK pero Poscampo no: se informa igual
                    return okFin;
                }

                bool ok = await ActualizarMuestraGeneralAsync(pMuestra, TBL_MUESTRAS_FINAL);
                if (ok && SesionApp.EsUsuarioPoscampo)
                    await ActualizarMuestraPoscampoAsync(pMuestra);
                return ok;
            }
        }

        // --- GEOMETRÍA DESDE CAMPO ---
        //  Réplica del legacy ObtenerShape (Conexion.cs:2544): el punto de una muestra
        //  SIEMPRE nace en MuestrasCampo (captura de campo). Al promoverla a Poscampo/Final
        //  se copia ESA geometría; devuelve null si la muestra aún no existe en Campo.
        private async Task<ArcGIS.Core.Geometry.Geometry> ObtenerGeometriaDesdeCampoAsync(Muestra m)
        {
            return await QueuedTask.Run<ArcGIS.Core.Geometry.Geometry>(() =>
            {
                string where = $"CODIGO_PROVINCIA = '{m.CodigoProvincia}' AND CODIGO_CANTON = '{m.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{m.CodigoDistrito}' AND cod_zonaH = '{m.CodZonah}' " +
                               $"AND NU_MUESTRA = {m.NumeroMuestra}";

                using (var fc = _gdb.OpenDataset<FeatureClass>(TBL_MUESTRAS_CAMPO))
                using (var cursor = fc.Search(new QueryFilter { WhereClause = where }, false))
                {
                    if (cursor.MoveNext())
                        using (var feat = (Feature)cursor.Current)
                            return feat.GetShape();
                }
                return null;
            });
        }

        // --- HELPER DE VERIFICACIÓN ---
        private async Task<bool> ExisteMuestraAsync(string tabla, Muestra m)
        {
            return await QueuedTask.Run(() =>
            {
                // Mismo criterio que el legacy MuestraExisteEnFinal (Conexion.cs:2236) y que el
                // WHERE del UPDATE: prov+cant+dist+zona+#. Antes solo usaba prov+cant+#, y como
                // la numeración se repite entre distritos/zonas, una muestra de OTRA zona hacía
                // creer que ya existía → se intentaba UPDATE → 0 filas → "No se pudo guardar".
                string where = $"CODIGO_PROVINCIA = '{m.CodigoProvincia}' AND CODIGO_CANTON = '{m.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{m.CodigoDistrito}' AND cod_zonaH = '{m.CodZonah}' " +
                               $"AND NU_MUESTRA = {m.NumeroMuestra}";
                using (var fc = _gdb.OpenDataset<FeatureClass>(tabla))
                using (var cursor = fc.Search(new QueryFilter { WhereClause = where }, false))
                {
                    return cursor.MoveNext();
                }
            });
        }
        // --- INSERCIÓN MAESTRA (Nivel Pro) ---
        public async Task<bool> InsertarMuestraGenericaAsync(Muestra pMuestra, string nombreTablaDestino, ArcGIS.Core.Geometry.Geometry geometria = null)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            return await QueuedTask.Run(() =>
            {
                EditOperation op = new EditOperation();
                op.Name = $"Insertar Muestra en {nombreTablaDestino}";

                // 1. Reutilizamos todo el mapeo de campos que ya escribimos
                var valoresAInsertar = MapearMuestraADiccionarioDeEdicion(pMuestra);
                valoresAInsertar["EditadoPor"] = $"{SesionApp.RolActual}/{SesionApp.UsuarioActual}";

                // 2. Intentamos buscar la capa en el mapa (para que se dibuje de inmediato)
                var capaActiva = AppDbContext.BuscarCapaEnMapa(nombreTablaDestino);

                using (var tablaBd = _gdb.OpenDataset<Table>(nombreTablaDestino))
                {
                    var valores = PrepararValores(tablaBd, valoresAInsertar);

                    // 3. Si hay geometría, va en el campo de forma real de la FC (SHAPE/Shape)
                    if (geometria != null && tablaBd is FeatureClass fcDestino)
                        valores[fcDestino.GetDefinition().GetShapeField()] = geometria;

                    if (capaActiva != null)
                        op.Create(capaActiva, valores);   // en el mapa → se dibuja de inmediato
                    else
                        op.Create(tablaBd, valores);      // directo en la base de datos
                }

                // 4. Se ejecuta el Insert y el Flush automáticamente
                return EjecutarOperacion(op, $"Insertar en {nombreTablaDestino}");
            });
        }
        // --- OBTENER MUESTRAS SELECCIONADAS EN EL MAPA ---
        public async Task<List<Muestra>> ObtenerMuestrasSeleccionadasAsync(string nombreCapa = null)
        {
            var listaMuestras = new List<Muestra>();
            nombreCapa ??= TBL_MUESTRAS_FINAL;

            return await QueuedTask.Run(() =>
            {
                // 1. Buscamos la capa directamente en el mapa
                var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                if (capa == null) return listaMuestras;

                // 2. Obtenemos la selección actual del usuario
                var seleccion = capa.GetSelection();

                // Si no hay nada seleccionado, devolvemos la lista vacía
                if (seleccion.GetCount() == 0) return listaMuestras;

                // 3. Creamos un filtro exclusivo para los ObjectIDs seleccionados
                var objectIDs = seleccion.GetObjectIDs();
                var queryFilter = new QueryFilter { ObjectIDs = objectIDs };

                // 4. Recorremos únicamente las filas seleccionadas
                using (var cursor = capa.Search(queryFilter))
                {
                    while (cursor.MoveNext())
                    {
                        using (var row = cursor.Current)
                        {
                            // ¡LA MAGIA DEL DRY! Reutilizamos el Mapeador que ya hicimos
                            var muestra = MapearFilaAMuestra(row);
                            listaMuestras.Add(muestra);
                        }
                    }
                }

                return listaMuestras;
            });
        }
        // --- MÉTODO PARA VALIDAR DUPLICADOS ---
        public async Task<bool> MuestraExisteEnFinalAsync(Muestra pMuestra)
        {
            return await QueuedTask.Run(() =>
            {
                // Definimos el filtro de búsqueda
                string where = $"CODIGO_PROVINCIA = '{pMuestra.CodigoProvincia}' " +
                               $"AND CODIGO_CANTON = '{pMuestra.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{pMuestra.CodigoDistrito}' " +
                               $"AND cod_zonaH = '{pMuestra.CodZonah}' " +
                               $"AND NU_MUESTRA = {pMuestra.NumeroMuestra}";

                // Abrimos el dataset usando nuestra constante de tabla
                using (var fc = _gdb.OpenDataset<FeatureClass>(TBL_MUESTRAS_FINAL))
                {
                    var filtro = new QueryFilter { WhereClause = where };

                    // Solo necesitamos saber si hay al menos 1 resultado
                    using (var cursor = fc.Search(filtro, false))
                    {
                        return cursor.MoveNext();
                    }
                }
            });
        }
        // ---------------------------------------------------------------
        //  ActualizarMuestraFinalValorZonalAsync
        //  Reemplaza: ActualizarMuestraFinalValorZonal(Muestra pMuestra)
        //
        //  DIFERENCIA con ActualizarMuestraGeneralAsync:
        //  Solo actualiza los 9 campos de valuación zonal del terreno.
        //  No toca construcción, valores económicos, imágenes, etc.
        //
        //  LÓGICA ESPECIAL mantenida del legacy:
        //  Si la muestra no existe en Final → la inserta antes de actualizar.
        // ---------------------------------------------------------------
        public async Task ActualizarMuestraFinalValorZonalAsync(Muestra pMuestra)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            // Si no existe en Final la insertamos primero
            // (igual que en el legacy, pero ahora async)
            bool existe = await MuestraExisteEnFinalAsync(pMuestra);
            if (!existe)
            {
                await InsertarMuestraGenericaAsync(pMuestra, TBL_MUESTRAS_FINAL);
                return;
            }

            await QueuedTask.Run(() =>
            {
                string where = $"CODIGO_PROVINCIA = '{pMuestra.CodigoProvincia}' " +
                               $"AND CODIGO_CANTON = '{pMuestra.CodigoCanton}' " +
                               $"AND CODIGO_DISTRITO = '{pMuestra.CodigoDistrito}' " +
                               $"AND cod_zonaH = '{pMuestra.CodZonah}' " +
                               $"AND NU_MUESTRA = {pMuestra.NumeroMuestra}";

                var op = new EditOperation
                { Name = "Actualizar Muestra Final - Valor Zonal" };

                using var fc = _gdb.OpenDataset<FeatureClass>(TBL_MUESTRAS_FINAL);
                using var cursor = fc.Search(new QueryFilter { WhereClause = where }, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;

                    // Solo los 9 campos de valuación zonal — nada más.
                    // La lógica -1 = null es la misma que tenía el legacy.
                    op.Modify(row, new Dictionary<string, object>
                    {
                        ["AREA_Terreno"] = pMuestra.Area == -1
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Area,

                        ["CAPACIDAD_USO_SUELO"] = string.IsNullOrEmpty(pMuestra.CapacidadUsoSuelo)
                                                 ? (object)DBNull.Value
                                                 : pMuestra.CapacidadUsoSuelo,

                        ["FRENTE"] = pMuestra.Frente == -1
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Frente,

                        ["HIDROLOGIA"] = string.IsNullOrEmpty(pMuestra.Hidrologia)
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Hidrologia,

                        ["NIVEL"] = pMuestra.Nivel == -1
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Nivel,

                        ["PENDIENTE"] = pMuestra.Pendiente == -1
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Pendiente,

                        ["REGULARIDAD"] = pMuestra.Regularidad == -1
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Regularidad,

                        ["TIPO_VIA"] = string.IsNullOrEmpty(pMuestra.TipoVia)
                                                 ? (object)DBNull.Value
                                                 : pMuestra.TipoVia,

                        ["UBICACION"] = string.IsNullOrEmpty(pMuestra.Ubicacion)
                                                 ? (object)DBNull.Value
                                                 : pMuestra.Ubicacion,

                        ["EditadoPor"] = $"{SesionApp.RolActual}/{SesionApp.UsuarioActual}"
                    });
                }

                if (!op.Execute())
                    throw new Exception(
                        $"Error al actualizar muestra zonal: {op.ErrorMessage}");
            });
        }
    }
}