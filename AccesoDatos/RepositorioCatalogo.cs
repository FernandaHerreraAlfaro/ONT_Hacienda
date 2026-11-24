using ArcGIS.Core.Data;
using ArcGIS.Core.Geometry;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace ONT_Hacienda_Pro.AccesoDatos
{
    public class RepositorioCatalogos
    {
        private readonly Geodatabase _gdb;

        // Nombres de FC: prioridad → FcXxx (resuelto al guardar) → CapaXxx (nombre de capa = nombre FC en la mayoría de casos) → hardcoded default
        private string FcDistritos =>
            !string.IsNullOrEmpty(SesionApp.FcDistritos)  ? SesionApp.FcDistritos  :
            !string.IsNullOrEmpty(SesionApp.CapaDistritos) ? SesionApp.CapaDistritos :
            "Distritos";

        private string FcZonasHomogeneas =>
            !string.IsNullOrEmpty(SesionApp.FcZonasH)    ? SesionApp.FcZonasH     :
            !string.IsNullOrEmpty(SesionApp.CapaZonasH)  ? SesionApp.CapaZonasH   :
            "ZonasHomogeneas";

        public RepositorioCatalogos(Geodatabase gdb)
        {
            _gdb = gdb;
        }

        // --- 1. MÉTODOS PÚBLICOS (Para la Interfaz de Usuario) ---

        // Los combos Provincia/Cantón/Distrito salen de la capa Distritos, que puede tener
        // DOS esquemas distintos (el cliente usa cualquiera de las dos):
        //   Legacy "ONT":  COD_PROV/NOM_PROV, COD_CANT/NOM_CANT, COD_DIST/NOM_DIST  (códigos TEXTO)
        //   Nueva:         CÓDIGO_PRO/PROVINCIA, CÓDIGO_CAN/CANTÓN, CÓDIGO_DTA/DISTRITO (códigos NUMÉRICOS, con tildes)
        // Por eso resolvemos los campos por ROL (ver ResolverCampo), no por nombre fijo.
        public async Task<Dictionary<string, string>> ObtenerProvinciasAsync()
        {
            return await ExtraerCatalogoDistritosAsync(CampoRol.ProvCod, CampoRol.ProvNom);
        }

        public async Task<Dictionary<string, string>> ObtenerCantonesAsync(string codProvincia)
        {
            return await ExtraerCatalogoDistritosAsync(CampoRol.CantCod, CampoRol.CantNom,
                (CampoRol.ProvCod, codProvincia));
        }

        public async Task<Dictionary<string, string>> ObtenerDistritosAsync(string codProvincia, string codCanton)
        {
            return await ExtraerCatalogoDistritosAsync(CampoRol.DistCod, CampoRol.DistNom,
                (CampoRol.ProvCod, codProvincia), (CampoRol.CantCod, codCanton));
        }

        public async Task<Dictionary<string, string>> ObtenerZonasHomogeneasAsync(string codProvincia, string codCanton, string codDistrito)
        {
            // La tabla Distritos nueva entrega cantón/distrito ACUMULATIVOS ("601"/"60103");
            // ZonasHomogeneas los guarda como SEGMENTOS ("01"/"03"), así que normalizamos
            // antes de comparar. Idempotente para la tabla ONT (ya vienen como segmentos).
            codCanton   = UbicacionCodigo.Segmento(codCanton);
            codDistrito = UbicacionCodigo.Segmento(codDistrito);

            // Aun normalizados, matcheamos tolerante a cero-relleno por si ZonasHomogeneas
            // guardara la provincia sin padding ("6" vs "06").
            string where = $"{CondicionCodigoFlexible("CODIGO_PRO", codProvincia)} " +
                           $"AND {CondicionCodigoFlexible("CODIGO_CAN", codCanton)} " +
                           $"AND {CondicionCodigoFlexible("CODIGO_DIS", codDistrito)}";
            return await ExtraerCatalogoOrdenadoAsync(FcZonasHomogeneas, "CODIGO_ZON", "CODIGO_ZON", where, concatenarValor: false);
        }

        public async Task<(string Prov, string Cant, string Dist)> ObtenerNombresUbicacionAsync(
            string codProv, string codCant, string codDist)
        {
            return await QueuedTask.Run(() =>
            {
                try
                {
                    using var fc = _gdb.OpenDataset<FeatureClass>(FcDistritos);

                    // Resolvemos nombres de campo por rol (soporta ambos esquemas).
                    var (cProvNom, _) = ResolverCampo(fc, CampoRol.ProvNom);
                    var (cCantNom, _) = ResolverCampo(fc, CampoRol.CantNom);
                    var (cDistNom, _) = ResolverCampo(fc, CampoRol.DistNom);

                    string where = string.Join(" AND ", new[]
                    {
                        Condicion(fc, CampoRol.ProvCod, codProv),
                        Condicion(fc, CampoRol.CantCod, codCant),
                        Condicion(fc, CampoRol.DistCod, codDist),
                    });

                    var filtro = new QueryFilter { SubFields = SubfieldsSinGeometria(fc), WhereClause = where };
                    using var cursor = fc.Search(filtro, false);

                    if (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        string p = row[cProvNom]?.ToString().Trim() ?? "";
                        string c = row[cCantNom]?.ToString().Trim() ?? "";
                        string d = row[cDistNom]?.ToString().Trim() ?? "";
                        return (p, c, d);
                    }
                }
                catch { }
                return ("", "", "");
            });
        }

        public async Task<string> ObtenerNombreZonaHomogeneaAsync(string concatenado)
        {
            return await ObtenerValorUnicoAsync(FcZonasHomogeneas, "NOMBRE_ZON", $"CONCATENAD = '{concatenado}'");
        }

        // ---------------------------------------------------------------
        //  ObtenerGeometriaZonaHomogeneaAsync
        //  Devuelve la geometría (polígono) de la zona homogénea para usar
        //  como filtro espacial en consultas sobre Predios.
        //  Reemplaza la dependencia del campo CODIGO_ZONA_HOMEGENEA en Predios.
        // ---------------------------------------------------------------
        public async Task<Geometry> ObtenerGeometriaZonaHomogeneaAsync(
            string codProv, string codCant, string codDist, string codZona)
        {
            // Normaliza cantón/distrito acumulativos de la tabla Distritos nueva ("601"/"60103")
            // a los segmentos ("01"/"03") que guarda ZonasHomogeneas. Idempotente para ONT.
            codCant = UbicacionCodigo.Segmento(codCant);
            codDist = UbicacionCodigo.Segmento(codDist);

            return await QueuedTask.Run(() =>
            {
                string where = $"{CondicionCodigoFlexible("CODIGO_PRO", codProv)} " +
                               $"AND {CondicionCodigoFlexible("CODIGO_CAN", codCant)} " +
                               $"AND {CondicionCodigoFlexible("CODIGO_DIS", codDist)} " +
                               $"AND CODIGO_ZON = '{codZona}'";

                using var fc = _gdb.OpenDataset<FeatureClass>(FcZonasHomogeneas);

                // Solo el campo de geometría: evita arrastrar SHAPE.STArea()/STLength()
                // (campos computados de eGDB SQL Server que el cursor no materializa).
                var filtro = new QueryFilter
                {
                    SubFields = fc.GetDefinition().GetShapeField(),
                    WhereClause = where
                };

                using var cursor = fc.Search(filtro, false);

                if (cursor.MoveNext())
                {
                    using var feature = (Feature)cursor.Current;
                    return feature.GetShape();
                }
                return (Geometry)null;
            });
        }

        public async Task<string> ObtenerColorZonaHomogeneaAsync(string concatenado)
        {
            return await ObtenerValorUnicoAsync(FcZonasHomogeneas, "COLOR", $"CONCATENAD = '{concatenado}'");
        }

        // ---------------------------------------------------------------
        //  ObtenerRolUsuarioAsync
        //  Resuelve el rol del usuario (Windows) desde la tabla UsuariosApp,
        //  igual al legacy (Conexion.cs EsUsuarioValuador/Poscampo:
        //  "WHERE Nombre = usuario"). Devuelve "r_poscampo" / "r_valuador",
        //  o null si la tabla UsuariosApp no existe o el usuario no está.
        // ---------------------------------------------------------------
        public async Task<string> ObtenerRolUsuarioAsync(string usuario)
        {
            return await QueuedTask.Run<string>(() =>
            {
                if (string.IsNullOrWhiteSpace(usuario)) return null;

                // UsuariosApp NO es una capa del mapa. En eGDB SQL Server, OpenDataset
                // EXIGE el nombre calificado (OWNER.UsuariosApp): con autenticación de BD
                // el usuario suele ser el dueño y el nombre pelado resuelve, pero con
                // Autenticación SO el principal Windows NO es el dueño → el nombre pelado
                // "UsuariosApp" da "does not exist" → sin rol para todos.
                // Probamos varios candidatos en orden hasta que uno abra:
                //   1) prefijo de esquema derivado de una FC ya configurada
                //      (ej. FcFinal "SDE.Muestras_Final" → "SDE.UsuariosApp"). DETERMINISTA.
                //   2) nombre calificado hallado en las definiciones de la GDB.
                //   3) nombre pelado (File GDB / caso en que el usuario es el dueño).
                var candidatos = new List<string>();

                string fcRef = !string.IsNullOrEmpty(SesionApp.FcFinal) ? SesionApp.FcFinal
                             : !string.IsNullOrEmpty(SesionApp.FcCampo) ? SesionApp.FcCampo
                             : !string.IsNullOrEmpty(SesionApp.FcDistritos) ? SesionApp.FcDistritos
                             : null;
                if (!string.IsNullOrEmpty(fcRef) && fcRef.Contains('.'))
                    candidatos.Add(fcRef.Substring(0, fcRef.LastIndexOf('.') + 1) + "UsuariosApp");

                try
                {
                    string def = _gdb.GetDefinitions<TableDefinition>()
                        .Select(d => d.GetName())
                        .FirstOrDefault(n => n.Split('.').Last()
                            .Equals("UsuariosApp", StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrEmpty(def)) candidatos.Add(def);
                }
                catch { /* GetDefinitions puede fallar bajo SO; seguimos con los otros */ }

                candidatos.Add("UsuariosApp");

                foreach (var nombreTabla in candidatos.Distinct())
                {
                    try
                    {
                        var filtro = new QueryFilter
                        {
                            SubFields   = "Rol",
                            WhereClause = $"Nombre = '{usuario}'"
                        };
                        using var tabla  = _gdb.OpenDataset<Table>(nombreTabla);
                        using var cursor = tabla.Search(filtro, false);
                        if (cursor.MoveNext())
                        {
                            using var row = cursor.Current;
                            return row["Rol"]?.ToString()?.Trim();
                        }
                        return null;   // tabla abierta OK pero el usuario no tiene fila
                    }
                    catch (Exception ex)
                    {
                        // Este candidato no abrió (nombre no resuelve bajo esta conexión);
                        // probamos el siguiente.
                        System.Diagnostics.Debug.WriteLine(
                            $"[ObtenerRolUsuarioAsync] candidato '{nombreTabla}' falló: {ex.Message}");
                    }
                }
                return null;   // ningún nombre resolvió / usuario no registrado
            });
        }

        // --- 2. LOS MOTORES PRIVADOS (La magia DRY) ---

        /// <summary>
        /// Motor principal que lee cualquier tabla y devuelve un diccionario ordenado alfabéticamente por el valor.
        /// </summary>
        private async Task<Dictionary<string, string>> ExtraerCatalogoOrdenadoAsync(
            string nombreTabla, string campoCodigo, string campoNombre, string whereClause, bool concatenarValor = true)
        {
            var diccionarioCrudo = new Dictionary<string, string>();

            await QueuedTask.Run(() =>
            {
                try
                {
                    using (var fc = _gdb.OpenDataset<FeatureClass>(nombreTabla))
                    {
                        // Pedimos TODOS los campos reales MENOS la geometría. Dos motivos:
                        // (1) SubFields="*" en eGDB SQL Server arrastra los campos computados
                        //     SHAPE.STArea()/SHAPE.STLength() que el cursor no materializa →
                        //     "An expected Field was not found or could not be retrieved properly".
                        // (2) Restringir a solo campoCodigo/campoNombre rompe cuando el WhereClause
                        //     referencia otro campo (p.ej. COD_PROV al filtrar cantones): ese campo
                        //     debe estar en los SubFields o SDE SQL Server tira el mismo error.
                        //     Por eso Provincia (WHERE vacío) cargaba y Cantón (WHERE COD_PROV) no.
                        var filtro = new QueryFilter
                        {
                            SubFields = SubfieldsSinGeometria(fc),
                            WhereClause = whereClause
                        };

                        using (var cursor = fc.Search(filtro, false))
                        {
                            while (cursor.MoveNext())
                            {
                                using (var row = cursor.Current)
                                {
                                    var valCod = row[campoCodigo];
                                    var valNom = row[campoNombre];

                                    // Validación de nulos
                                    string codigo = valCod == DBNull.Value || valCod == null ? "" : valCod.ToString().Trim();
                                    string nombre = valNom == DBNull.Value || valNom == null ? "" : valNom.ToString().Trim();

                                    if (!string.IsNullOrEmpty(codigo) && !diccionarioCrudo.ContainsKey(codigo))
                                    {
                                        // Tu formato original era "01-SAN JOSE", a menos que sea la Zona que solo es "01"
                                        string valorFinal = concatenarValor ? $"{codigo}-{nombre}" : nombre;
                                        diccionarioCrudo.Add(codigo, valorFinal);
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Diagnóstico: el error crudo del SDK ("An expected Field was not found…",
                    // "table not found", etc.) no dice QUÉ tabla/campos. Lo enriquecemos con el
                    // nombre REAL resuelto en la GDB y la lista de campos reales, para saber en
                    // la máquina del cliente si es nombre/casing de campo, otra FC o permisos.
                    throw new Exception(
                        DiagnosticoCatalogo(nombreTabla, ex, campoCodigo, campoNombre), ex);
                }
            });

            // Retornamos el diccionario ordenado alfabéticamente por el valor (Value)
            return diccionarioCrudo.OrderBy(x => x.Value)
                                   .ToDictionary(x => x.Key, x => x.Value);
        }

        /// <summary>
        /// Extrae un solo campo de texto (útil para el Color o Nombre de la Zona).
        /// </summary>
        private async Task<string> ObtenerValorUnicoAsync(string nombreTabla, string campoRetorno, string whereClause)
        {
            return await QueuedTask.Run(() =>
            {
                try
                {
                    using (var fc = _gdb.OpenDataset<FeatureClass>(nombreTabla))
                    {
                        var filtro = new QueryFilter
                        {
                            SubFields = SubfieldsSinGeometria(fc),   // todos los campos menos geometría (evita computed + incluye campo del WHERE)
                            WhereClause = whereClause
                        };

                        using (var cursor = fc.Search(filtro, false))
                        {
                            if (cursor.MoveNext())
                            {
                                var valor = cursor.Current[campoRetorno];
                                return valor == DBNull.Value || valor == null ? "" : valor.ToString().Trim();
                            }
                        }
                    }
                    return "";
                }
                catch (Exception ex)
                {
                    throw new Exception(DiagnosticoCatalogo(nombreTabla, ex, campoRetorno), ex);
                }
            });
        }

        // =====================================================================
        //  RESOLUCIÓN DE CAMPOS POR ROL (soporta las 2 tablas Distritos)
        // =====================================================================

        private enum CampoRol { ProvCod, ProvNom, CantCod, CantNom, DistCod, DistNom }

        // Candidatos por rol (sin tildes: la comparación es sin acentos y sin importar
        // mayúsculas). Orden = prioridad. "ONT"/legacy primero, luego el esquema nuevo.
        private static readonly Dictionary<CampoRol, string[]> _candidatos = new()
        {
            [CampoRol.ProvCod] = new[] { "COD_PROV", "CODIGO_PRO", "COD_PRO" },
            [CampoRol.ProvNom] = new[] { "NOM_PROV", "PROVINCIA" },
            [CampoRol.CantCod] = new[] { "COD_CANT", "CODIGO_CAN", "COD_CAN" },
            [CampoRol.CantNom] = new[] { "NOM_CANT", "CANTON" },
            // OJO: en la tabla nueva el código de distrito se asume CÓDIGO_DTA (patrón _PRO/_CAN).
            // Si el combo Distrito sale vacío/mal, mover "CODIGO" antes que "CODIGO_DTA".
            [CampoRol.DistCod] = new[] { "COD_DIST", "CODIGO_DTA", "COD_DTA", "COD_DIS", "CODIGO" },
            [CampoRol.DistNom] = new[] { "NOM_DIST", "DISTRITO" },
        };

        /// <summary>
        /// Resuelve el nombre REAL de un campo (y si es numérico) probando los candidatos del rol
        /// contra los campos de la FC, sin importar tildes ni mayúsculas. Debe correr en QueuedTask.
        /// </summary>
        private static (string Nombre, bool EsNumerico) ResolverCampo(FeatureClass fc, CampoRol rol)
        {
            var campos = fc.GetDefinition().GetFields();
            foreach (var cand in _candidatos[rol])
            {
                var match = campos.FirstOrDefault(f => NormalizarNombre(f.Name) == NormalizarNombre(cand));
                if (match != null)
                    return (match.Name, EsCampoNumerico(match.FieldType));
            }
            throw new Exception(
                $"No se encontró ningún campo para el rol '{rol}'. " +
                $"Candidatos probados: [{string.Join(", ", _candidatos[rol])}]. " +
                $"Campos reales: [{string.Join(", ", campos.Select(f => f.Name))}].");
        }

        /// <summary>Arma una condición WHERE respetando el tipo: numérico sin comillas, texto con comillas.</summary>
        private static string Condicion(FeatureClass fc, CampoRol rolCodigo, string valor)
        {
            var (campo, esNum) = ResolverCampo(fc, rolCodigo);
            return esNum ? $"{campo} = {valor}" : $"{campo} = '{valor}'";
        }

        /// <summary>
        /// Condición WHERE tolerante a cero-relleno para códigos de texto (prov/cantón/distrito)
        /// contra ZonasHomogeneas, que los guarda como texto de 2 chars ("06","01"). Desde la
        /// tabla Distritos nueva (numérica) llegan sin relleno ("6","1"); generamos un IN con
        /// ambas formas para que ambas tablas matcheen. No sobre-matchea: "6" y "06" son el mismo nº.
        /// </summary>
        private static string CondicionCodigoFlexible(string campo, string valor)
        {
            string limpio = (valor ?? "").Trim();
            var variantes = new HashSet<string>(StringComparer.Ordinal);
            if (limpio.Length > 0) variantes.Add(limpio);
            if (int.TryParse(limpio, out int n))
            {
                variantes.Add(n.ToString());       // sin relleno: "6"
                variantes.Add(n.ToString("D2"));   // 2 dígitos:   "06"
                variantes.Add(n.ToString("D3"));   // 3 dígitos por si algún código los usa
            }
            if (variantes.Count == 0) return $"{campo} = '{limpio}'";
            string inList = string.Join(", ", variantes.Select(v => $"'{v}'"));
            return $"{campo} IN ({inList})";
        }

        private static bool EsCampoNumerico(FieldType t) =>
            t == FieldType.SmallInteger || t == FieldType.Integer ||
            t == FieldType.BigInteger  || t == FieldType.Single   ||
            t == FieldType.Double      || t == FieldType.OID;

        /// <summary>Normaliza un nombre de campo: quita tildes y pasa a mayúsculas (CÓDIGO_PRO → CODIGO_PRO).</summary>
        private static string NormalizarNombre(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var formD = s.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var ch in formD)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC).ToUpperInvariant();
        }

        /// <summary>
        /// Motor de catálogos de la capa Distritos, resolviendo campos por ROL para soportar
        /// los dos esquemas posibles. Devuelve diccionario {codigo → "codigo-nombre"} ordenado.
        /// </summary>
        private async Task<Dictionary<string, string>> ExtraerCatalogoDistritosAsync(
            CampoRol rolCodigo, CampoRol rolNombre, params (CampoRol rol, string valor)[] filtros)
        {
            var diccionarioCrudo = new Dictionary<string, string>();
            string nombreTabla = FcDistritos;

            await QueuedTask.Run(() =>
            {
                try
                {
                    using var fc = _gdb.OpenDataset<FeatureClass>(nombreTabla);

                    var (campoCod, _) = ResolverCampo(fc, rolCodigo);
                    var (campoNom, _) = ResolverCampo(fc, rolNombre);

                    string where = string.Join(" AND ",
                        filtros.Select(f => Condicion(fc, f.rol, f.valor)));

                    var filtro = new QueryFilter
                    {
                        SubFields = SubfieldsSinGeometria(fc),
                        WhereClause = where
                    };

                    using var cursor = fc.Search(filtro, false);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        var valCod = row[campoCod];
                        var valNom = row[campoNom];

                        string codigo = valCod == DBNull.Value || valCod == null ? "" : valCod.ToString().Trim();
                        string nombre = valNom == DBNull.Value || valNom == null ? "" : valNom.ToString().Trim();

                        if (!string.IsNullOrEmpty(codigo) && !diccionarioCrudo.ContainsKey(codigo))
                            diccionarioCrudo.Add(codigo, $"{codigo}-{nombre}");
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception(
                        DiagnosticoCatalogo(nombreTabla, ex, rolCodigo.ToString(), rolNombre.ToString()), ex);
                }
            });

            return diccionarioCrudo.OrderBy(x => x.Value)
                                   .ToDictionary(x => x.Key, x => x.Value);
        }

        /// <summary>
        /// Devuelve los SubFields = todos los campos reales de la FC MENOS la geometría
        /// (y sin los pseudo-campos computados SHAPE.STArea()/STLength() que no aparecen en
        /// la definición). Garantiza que cualquier campo usado en el WhereClause esté incluido.
        /// </summary>
        private static string SubfieldsSinGeometria(FeatureClass fc)
        {
            var campos = fc.GetDefinition().GetFields()
                .Where(f => f.FieldType != FieldType.Geometry
                         && !f.Name.Contains('(')   // SHAPE.STArea() / SHAPE.STLength()
                         && !f.Name.Contains('.'))   // cualquier campo calificado/computado
                .Select(f => f.Name);
            return string.Join(", ", campos);
        }

        /// <summary>
        /// Construye un mensaje de error enriquecido para fallos de lectura de catálogos.
        /// Reabre la tabla SOLO para introspección (nombre real calificado + lista de campos
        /// reales) y lo añade al detalle del SDK. Debe llamarse DENTRO de QueuedTask.Run.
        /// </summary>
        private string DiagnosticoCatalogo(string nombreTabla, Exception ex, params string[] camposPedidos)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"Fallo al leer catálogo. Tabla configurada: '{nombreTabla}'. ");
            sb.Append($"Campos solicitados: {string.Join(", ", camposPedidos)}. ");
            try
            {
                // Abrimos como Table (una FeatureClass también lo es) para que funcione
                // aunque el dataset no sea espacial o tenga metadatos incompletos.
                using var tabla = _gdb.OpenDataset<Table>(nombreTabla);
                var def = tabla.GetDefinition();
                string nombreReal = def.GetName();
                var campos = def.GetFields().Select(f => f.Name);
                sb.Append($"Nombre REAL en la GDB: '{nombreReal}'. ");
                sb.Append($"Campos REALES: [{string.Join(", ", campos)}]. ");
            }
            catch (Exception exIntro)
            {
                // Si ni abrir para introspección se pudo, es tabla inexistente / sin permiso.
                sb.Append($"No se pudo abrir la tabla para inspección (¿nombre incorrecto o sin permiso SELECT?): {exIntro.Message}. ");
            }
            sb.Append($"Detalle SDK: {ex.Message}");

            string mensaje = sb.ToString();

            // Además del mensaje en la barra de estado (que puede truncarse), dejamos el texto
            // COMPLETO en un log por usuario para diagnosticar en la máquina del cliente.
            try
            {
                string dir = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ONT_Hacienda");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(dir, "diagnostico.log"),
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {mensaje}{Environment.NewLine}");
            }
            catch { /* el log es best-effort; nunca debe tapar el error real */ }

            return mensaje;
        }
        // --- EXTRACTOR DE DOMINIOS DE LA GEODATABASE ---
        public async Task<Dictionary<string, string>> ObtenerValoresDominioAsync(string nombreDominio)
        {
            return await QueuedTask.Run(() =>
            {
                var valoresDominio = new Dictionary<string, string>();

                try
                {
                    // 1. Obtenemos todos los dominios de la conexión actual
                    var dominios = _gdb.GetDomains();

                    // 2. Buscamos el dominio específico ignorando mayúsculas/minúsculas
                    var dominioEncontrado = dominios.FirstOrDefault(d => d.GetName().Equals(nombreDominio, StringComparison.OrdinalIgnoreCase));

                    // 3. Si existe y es de tipo "Valores Codificados" (Coded Value)
                    if (dominioEncontrado is CodedValueDomain codedValueDomain)
                    {
                        // En Pro, GetCodedValuePairs() ya devuelve una lista ordenada llave-valor
                        var pares = codedValueDomain.GetCodedValuePairs();

                        foreach (var par in pares)
                        {
                            string codigo = par.Key?.ToString().Trim() ?? "";
                            string descripcion = par.Value?.Trim() ?? "";

                            if (!string.IsNullOrEmpty(codigo) && !valoresDominio.ContainsKey(codigo))
                            {
                                valoresDominio.Add(codigo, descripcion);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // En lugar de un MessageBox que interrumpa el sistema, lanzamos la excepción
                    // para que la ventana que lo llamó lo maneje adecuadamente.
                    throw new Exception($"Error al extraer el dominio '{nombreDominio}': {ex.Message}", ex);
                }

                return valoresDominio;
            });
        }
        // ---------------------------------------------------------------
        //  ObtenerObservacionesAsync
        //  Reemplaza: ObtenerObservaciones(string tipo)
        //
        //  CAMBIOS:
        //  - ICursor + IRow → RowCursor con using
        //  - Si tipo está vacío devuelve TODAS las observaciones
        //    (mismo comportamiento que el legacy — WhereClause vacío = sin filtro)
        //  - MessageBox → excepción al ViewModel
        // ---------------------------------------------------------------
        public async Task<List<ObservacionesObj>> ObtenerObservacionesAsync(
            string tipo = "")
        {
            var lista = new List<ObservacionesObj>();

            await QueuedTask.Run(() =>
            {
                // Si tipo está vacío devuelve todo — mismo comportamiento que el legacy
                string where = string.IsNullOrWhiteSpace(tipo)
                    ? ""
                    : $"tipo = '{tipo.Trim()}'";

                var filtro = new QueryFilter
                {
                    SubFields = "id_observacion, observacion, tipo",
                    WhereClause = where
                };

                // Calificada (ej "SDE.Observaciones"): bajo autenticación SO el nombre
                // pelado da "the table was not found".
                using var tabla = _gdb.OpenDataset<Table>(SesionApp.Calificar("Observaciones"));
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;

                    lista.Add(new ObservacionesObj
                    {
                        Id_observacion = ObtenerIntSeguro(row, "id_observacion"),
                        Observacion = ObtenerStringSeguro(row, "observacion"),
                        Tipo = ObtenerStringSeguro(row, "tipo")
                    });
                }
            });

            return lista;
        }
        // Helpers de conversión — mismo patrón que los otros repositorios
        private static string ObtenerStringSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? "" : v.ToString().Trim();
        }

        private static int ObtenerIntSeguro(Row row, string campo)
        {
            var v = row[campo];
            return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v);
        }
    }
}