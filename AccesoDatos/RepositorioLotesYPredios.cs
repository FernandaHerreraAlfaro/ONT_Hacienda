using ArcGIS.Core.Data;
using ArcGIS.Core.Geometry;
using ArcGIS.Desktop.Editing;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.AccesoDatos
{
    public class RepositorioLotesYPredios
    {
        // ---------------------------------------------------------------
        //  Constantes de tablas
        // ---------------------------------------------------------------
        // Calificadas con el esquema (ej "SDE.LOTESTIPO_TOTAL") vía SesionApp.Calificar:
        // bajo autenticación SO el nombre pelado da "the table was not found".
        private static string TBL_LOTES_TIPO_TOTAL   => SesionApp.Calificar("LOTESTIPO_TOTAL");
        private static string TBL_MUESTRAS_LOTE_TIPO => SesionApp.Calificar("MUESTRAS_LOTE_TIPO");
        private static string TBL_TIPO_USO_OFICINA   => SesionApp.Calificar("TIPO_USO_OFICINA");

        private readonly Geodatabase _gdb;

        // Reemplaza featureClassPredios / Predios2 / Predios3 (copia-pega ×3)
        // Se reciben los nombres de las capas de predios que estén en el mapa.
        // Pueden ser 1, 2 o 3 — el loop las recorre todas igual.
        private readonly List<string> _nombresPredios;

        public RepositorioLotesYPredios(
            Geodatabase gdb,
            List<string> nombresPredios = null)
        {
            _gdb = gdb;
            _nombresPredios = nombresPredios ?? new List<string> { "Predios" };
        }

        // ===============================================================
        //  PREDIOS — Áreas y Frentes
        //  Reemplaza la cadena triplicada:
        //  ObtenerAreasPredios → ObtenerAreasPredios2 → ObtenerAreasPredios3
        //  ObtenerFrentesPredios → ObtenerFrentesPredios2 → ObtenerFrentesPredios3
        // ===============================================================

        // ---------------------------------------------------------------
        //  ObtenerAreasPrediosAsync
        //  Recorre TODAS las capas de predios en un solo loop.
        //  El bug de CultureInfo con decimales desaparece porque Pro SDK
        //  devuelve doubles reales, no strings que hay que parsear.
        // ---------------------------------------------------------------
        public async Task<List<double>> ObtenerAreasPrediosAsync(
            string codigoZona, string tipoZona, int tipoUrbano)
        {
            var datos = new List<double>();

            await QueuedTask.Run(() =>
            {
                string where = ConstruirWherePredios(codigoZona, tipoZona, tipoUrbano);

                foreach (var nombreCapa in _nombresPredios)
                {
                    var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                    if (capa == null) continue;

                    var filtro = new QueryFilter
                    {
                        WhereClause = where,
                        SubFields = "Area_Terreno"
                    };

                    using var cursor = capa.Search(filtro);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        double d = ObtenerDoubleSeguro(row, "Area_Terreno");
                        if (d != 0)
                            datos.Add(Math.Round(d, 2));
                    }
                }
            });

            return datos;
        }

        // ---------------------------------------------------------------
        //  ObtenerAreasPrediosPorGeometriaAsync
        //  Variante espacial: usa el polígono de la Zona Homogénea como
        //  filtro en lugar de depender del campo CODIGO_ZONA_HOMEGENEA
        //  (que puede no estar poblado en todas las GDB).
        // ---------------------------------------------------------------
        public async Task<List<double>> ObtenerAreasPrediosPorGeometriaAsync(
            Geometry geomZona, string codigoZona, string tipoZona, int tipoUrbano = 0)
        {
            var datos = new List<double>();
            if (geomZona == null) return datos;

            await QueuedTask.Run(() =>
            {
                // Mismo filtro de área/ID_ONT que el path por campo (respeta el caso
                // Length==10 urbano single = sin filtro, y U/U = solo ID_ONT).
                string whereArea = FiltroAreaPredios(codigoZona, tipoZona, tipoUrbano);

                foreach (var nombreCapa in _nombresPredios)
                {
                    var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                    if (capa == null) continue;

                    var filtro = new SpatialQueryFilter
                    {
                        FilterGeometry      = geomZona,
                        SpatialRelationship = SpatialRelationship.Intersects,
                        WhereClause         = whereArea,
                        SubFields           = tipoUrbano > 0 ? "Area_Terreno,ID_ONT" : "Area_Terreno"
                    };

                    using var cursor = capa.Search(filtro);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        double d = ObtenerDoubleSeguro(row, "Area_Terreno");
                        if (d != 0) datos.Add(Math.Round(d, 2));
                    }
                }
            });

            return datos;
        }

        // ---------------------------------------------------------------
        //  ObtenerFrentesPrediosPorGeometriaAsync — variante espacial
        // ---------------------------------------------------------------
        public async Task<List<double>> ObtenerFrentesPrediosPorGeometriaAsync(
            Geometry geomZona, string codigoZona, string tipoZona, int tipoUrbano = 0)
        {
            var datos = new List<double>();
            if (geomZona == null) return datos;

            await QueuedTask.Run(() =>
            {
                // Mismo filtro que el path por campo (respeta Length==10 y U/U).
                string whereArea = FiltroAreaPredios(codigoZona, tipoZona, tipoUrbano);

                foreach (var nombreCapa in _nombresPredios)
                {
                    var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                    if (capa == null) continue;

                    var filtro = new SpatialQueryFilter
                    {
                        FilterGeometry      = geomZona,
                        SpatialRelationship = SpatialRelationship.Intersects,
                        WhereClause         = whereArea,
                        SubFields           = tipoUrbano > 0 ? "Frente,ID_ONT" : "Frente"
                    };

                    using var cursor = capa.Search(filtro);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        double d = ObtenerDoubleSeguro(row, "Frente");
                        if (d != 0) datos.Add(Math.Round(d, 2));
                    }
                }
            });

            return datos;
        }

        // ---------------------------------------------------------------
        //  ObtenerFrentesPrediosAsync
        //  Mismo patrón que Áreas — un loop, sin cadena triplicada.
        // ---------------------------------------------------------------
        public async Task<List<double>> ObtenerFrentesPrediosAsync(
            string codigoZona, string tipoZona, int tipoUrbano)
        {
            var datos = new List<double>();

            await QueuedTask.Run(() =>
            {
                string where = ConstruirWherePredios(codigoZona, tipoZona, tipoUrbano);

                foreach (var nombreCapa in _nombresPredios)
                {
                    var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                    if (capa == null) continue;

                    var filtro = new QueryFilter
                    {
                        WhereClause = where,
                        SubFields = "Frente"
                    };

                    using var cursor = capa.Search(filtro);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        double d = ObtenerDoubleSeguro(row, "Frente");
                        if (d != 0)
                            datos.Add(Math.Round(d, 2));
                    }
                }
            });

            return datos;
        }

        // ---------------------------------------------------------------
        //  ObtenerParesPrediosAsync
        //  Devuelve (Área, Frente) POR PREDIO, en una sola lectura, para no
        //  perder la relación entre ambos valores. Lo usa "Generar Frentes":
        //  el frente del lote tipo debe salir de los MISMOS predios cuya área
        //  quedó en la clase modal. (El legacy leía áreas y frentes en dos
        //  consultas separadas, cada una descartando sus ceros, y luego los
        //  emparejaba por posición de fila → frentes de otros predios.)
        //  Valores en 0 se conservan (el llamador decide qué descartar).
        //  geomZona != null → variante espacial (fallback cuando el campo
        //  CODIGO_ZONA_HOMEGENEA no está poblado); mismo filtro de área/ID_ONT.
        // ---------------------------------------------------------------
        public async Task<List<(double Area, double Frente)>> ObtenerParesPrediosAsync(
            string codigoZona, string tipoZona, int tipoUrbano, Geometry geomZona = null)
        {
            var datos = new List<(double Area, double Frente)>();

            await QueuedTask.Run(() =>
            {
                string where = geomZona == null
                    ? ConstruirWherePredios(codigoZona, tipoZona, tipoUrbano)
                    : FiltroAreaPredios(codigoZona, tipoZona, tipoUrbano);

                foreach (var nombreCapa in _nombresPredios)
                {
                    var capa = AppDbContext.BuscarCapaEnMapa(nombreCapa);
                    if (capa == null) continue;

                    QueryFilter filtro = geomZona == null
                        ? new QueryFilter { WhereClause = where }
                        : new SpatialQueryFilter
                        {
                            FilterGeometry      = geomZona,
                            SpatialRelationship = SpatialRelationship.Intersects,
                            WhereClause         = where
                        };
                    filtro.SubFields = "Area_Terreno,Frente";

                    using var cursor = capa.Search(filtro);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        double a = Math.Round(ObtenerDoubleSeguro(row, "Area_Terreno"), 2);
                        double f = Math.Round(ObtenerDoubleSeguro(row, "Frente"), 2);
                        if (a != 0 || f != 0)
                            datos.Add((a, f));
                    }
                }
            });

            return datos;
        }

        // ===============================================================
        //  LOTES TIPO TOTAL
        // ===============================================================

        public async Task<List<LotesTipoTotal>> ObtenerLotesTipoTotalAsync(
            string codDistrito, string concatenado, string codTipoZona)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            var lista = new List<LotesTipoTotal>();

            await QueuedTask.Run(() =>
            {
                string where = ConstruirWhereLotesTipoTotal(
                    codDistrito, concatenado, codTipoZona);

                var filtro = new QueryFilter
                {
                    WhereClause = where,
                    SubFields = "*"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_LOTES_TIPO_TOTAL);
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    lista.Add(MapearFilaALotesTipoTotal(row));
                }
            });

            return lista;
        }

        public async Task<bool> ConsultarExisteEnLotesTipoTotalAsync(string concatenado)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            return await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"CONCATENADO = '{concatenado}'",
                    SubFields = "OBJECTID"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_LOTES_TIPO_TOTAL);
                using var cursor = tabla.Search(filtro, false);
                return cursor.MoveNext();
            });
        }

        // ---------------------------------------------------------------
        //  ActualizarLotesTipoTotalAsync
        //  Reemplaza: ActualizarLotesTipoTotal(List<LotesTipoTotal>)
        //  CAMBIO: IEditor + lRow.Store() → EditOperation transaccional
        // ---------------------------------------------------------------
        public async Task ActualizarLotesTipoTotalAsync(
            List<LotesTipoTotal> lista)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation
                { Name = "Actualizar LotesTipoTotal" };

                using var tabla = _gdb.OpenDataset<Table>(TBL_LOTES_TIPO_TOTAL);

                foreach (var lote in lista)
                {
                    bool existe = ExisteEnTabla(tabla,
                        $"CONCATENADO = '{lote.Concatenado}' " +
                        $"AND CODIGO_TIPO_ZONA = '{lote.CodTipoZona}'");

                    if (existe)
                    {
                        // Actualizar — busca la fila y la modifica
                        var filtro = new QueryFilter
                        {
                            WhereClause = $"CONCATENADO = '{lote.Concatenado}' " +
                                          $"AND CODIGO_TIPO_ZONA = '{lote.CodTipoZona}'"
                        };
                        using var cursor = tabla.Search(filtro, false);
                        while (cursor.MoveNext())
                        {
                            using var row = cursor.Current;
                            op.Modify(row, MapearLotesTipoTotalADiccionario(lote));
                        }
                    }
                    // Si no existe no insertamos — igual que el código legacy
                    // que tenía el Insert comentado.
                }

                if (!op.Execute())
                    throw new Exception(
                        $"Error al actualizar LotesTipoTotal: {op.ErrorMessage}");
            });
        }

        // ---------------------------------------------------------------
        //  AgregarAreaLoteTipoAsync
        //  Reemplaza: AgregarAreaLoteTipo(LotesTipoTotal)
        // ---------------------------------------------------------------
        public async Task AgregarAreaLoteTipoAsync(LotesTipoTotal area)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation { Name = "Agregar Área LoteTipo" };
                using var tabla = _gdb.OpenDataset<Table>(TBL_LOTES_TIPO_TOTAL);

                bool existe = ExisteEnTabla(tabla,
                    $"CONCATENADO = '{area.Concatenado}' " +
                    $"AND CODIGO_TIPO_ZONA = '{area.CodTipoZona}'");

                if (existe)
                {
                    // Solo actualiza AREA_TIPO y OBSERVACIONES
                    var filtro = new QueryFilter
                    {
                        WhereClause = $"CONCATENADO = '{area.Concatenado}' " +
                                      $"AND CODIGO_TIPO_ZONA = '{area.CodTipoZona}'"
                    };
                    using var cursor = tabla.Search(filtro, false);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        op.Modify(row, new Dictionary<string, object>
                        {
                            ["AREA_TIPO"] = area.Area,
                            ["OBSERVACIONES"] = area.Observaciones
                        });
                    }
                }
                else
                {
                    op.Create(tabla, new Dictionary<string, object>
                    {
                        ["CODIGO_PROVINCIA"]      = area.CodProvincia,
                        ["CODIGO_CANTON"]         = area.CodCanton,
                        ["CODIGO_DISTRITO"]       = area.CodDistrito,
                        ["CODIGO_ZONA_HOMOGENEA"] = area.CodZonaHomogenea,
                        ["CODIGO_TIPO_ZONA"]     = area.CodTipoZona,
                        ["CONCATENADO"]           = area.Concatenado,
                        ["AREA_TIPO"]             = area.Area,
                        ["FRENTE"]                = area.Frente,
                        ["PROMEDIO"]              = area.Promedio,
                        ["DESVIACION_ESTANDAR"]   = area.DesviacionEstandar,
                        ["COEFICIENTE_VARIACION"] = area.CoeficienteVariacion,
                        ["LIMITE_INFERIOR"]       = area.LimiteInferior,
                        ["LIMITE_SUPERIOR"]       = area.LimiteSuperior,
                        ["CANTIDAD_MUESTRAS"]     = area.CantidadMuestras,
                        ["OBSERVACIONES"]         = area.Observaciones ?? "",
                        ["ACTIVA"]                = area.Activa
                    });
                }

                if (!op.Execute())
                    throw new Exception($"Error al guardar Área LoteTipo: {op.ErrorMessage}");
            });
        }

        // ---------------------------------------------------------------
        //  AgregarFrenteLoteTipoAsync
        //  Reemplaza: AgregarFrenteLoteTipo(LotesTipoTotal)
        // ---------------------------------------------------------------
        public async Task AgregarFrenteLoteTipoAsync(LotesTipoTotal frente)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation { Name = "Agregar Frente LoteTipo" };
                using var tabla = _gdb.OpenDataset<Table>(TBL_LOTES_TIPO_TOTAL);

                bool existe = ExisteEnTabla(tabla,
                    $"CONCATENADO = '{frente.Concatenado}' " +
                    $"AND CODIGO_TIPO_ZONA = '{frente.CodTipoZona}'");

                if (existe)
                {
                    var filtro = new QueryFilter
                    {
                        WhereClause = $"CONCATENADO = '{frente.Concatenado}' " +
                                      $"AND CODIGO_TIPO_ZONA = '{frente.CodTipoZona}'"
                    };
                    using var cursor = tabla.Search(filtro, false);
                    while (cursor.MoveNext())
                    {
                        using var row = cursor.Current;
                        op.Modify(row, new Dictionary<string, object>
                        { ["FRENTE"] = frente.Frente });
                    }
                }
                else
                {
                    op.Create(tabla, new Dictionary<string, object>
                    {
                        ["CODIGO_PROVINCIA"] = frente.CodProvincia,
                        ["CODIGO_CANTON"] = frente.CodCanton,
                        ["CODIGO_DISTRITO"] = frente.CodDistrito,
                        ["CODIGO_ZONA_HOMOGENEA"] = frente.CodZonaHomogenea,
                        ["CODIGO_TIPO_ZONA"] = frente.CodTipoZona,
                        ["FRENTE"] = frente.Frente,
                        ["CONCATENADO"] = frente.Concatenado
                    });
                }

                if (!op.Execute())
                    throw new Exception($"Error al guardar Frente LoteTipo: {op.ErrorMessage}");
            });
        }

        // ---------------------------------------------------------------
        //  EliminarAreaLoteTipoAsync
        // ---------------------------------------------------------------
        public async Task EliminarAreaLoteTipoAsync(string concatenado)
        {
            await EliminarFilasAsync(TBL_LOTES_TIPO_TOTAL,
                $"CONCATENADO = '{concatenado}'",
                "Eliminar Área LoteTipo");
        }

        // ---------------------------------------------------------------
        //  EliminarFrenteLoteTipoAsync
        //  BUG FIX: el legacy filtraba por "CODIGO_ZONA" pero la tabla
        //  usa "CONCATENADO" — nunca borraba nada.
        // ---------------------------------------------------------------
        public async Task EliminarFrenteLoteTipoAsync(string concatenado)
        {
            await EliminarFilasAsync(TBL_LOTES_TIPO_TOTAL,
                $"CONCATENADO = '{concatenado}'",
                "Eliminar Frente LoteTipo");
        }

        // ===============================================================
        //  MUESTRAS LOTE TIPO
        // ===============================================================

        public async Task<List<MuestrasLoteTipo>> ObtenerMuestrasLoteTipoAsync(
            string concatenado, string codigoTipoZona)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            var lista = new List<MuestrasLoteTipo>();

            await QueuedTask.Run(() =>
            {
                var filtro = new QueryFilter
                {
                    WhereClause = $"CONCATENADO = '{concatenado}' " +
                                  $"AND CODIGO_TIPO_ZONA = '{codigoTipoZona}'",
                    SubFields = "*"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_MUESTRAS_LOTE_TIPO);
                using var cursor = tabla.Search(filtro, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    lista.Add(MapearFilaAMuestrasLoteTipo(row));
                }
            });

            return lista;
        }

        // ---------------------------------------------------------------
        //  ActualizarMuestrasLoteTipoAsync
        //  BUG FIX 1: lista[1] sin validar → lista[0] con guard clause
        //  BUG FIX 2: lRow.Fields.FindField().ToString() devolvía el
        //             índice int, no el valor del campo.
        // ---------------------------------------------------------------
        public async Task ActualizarMuestrasLoteTipoAsync(
            List<MuestrasLoteTipo> lista)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            // BUG FIX: validamos antes de acceder a cualquier índice
            if (lista == null || lista.Count == 0) return;

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation
                { Name = "Actualizar MuestrasLoteTipo" };

                using var tabla = _gdb.OpenDataset<Table>(TBL_MUESTRAS_LOTE_TIPO);

                // Primero eliminamos todas las muestras de esa zona/tipo
                // BUG FIX: usamos lista[0] (el primero seguro) en vez de lista[1]
                string concatenado = lista[0].Concatenado;
                string codigoTipoZona = lista[0].CodigoTipoZona;

                var filtroEliminar = new QueryFilter
                {
                    WhereClause = $"CONCATENADO = '{concatenado}' " +
                                  $"AND CODIGO_TIPO_ZONA = '{codigoTipoZona}'"
                };

                using (var cursorEliminar = tabla.Search(filtroEliminar, false))
                {
                    while (cursorEliminar.MoveNext())
                    {
                        using var row = cursorEliminar.Current;
                        op.Delete(row);
                    }
                }

                // Luego insertamos la lista nueva completa
                foreach (var muestra in lista)
                    op.Create(tabla, MapearMuestrasLoteTipoADiccionario(muestra));

                if (!op.Execute())
                    throw new Exception(
                        $"Error al actualizar MuestrasLoteTipo: {op.ErrorMessage}");
            });
        }

        public async Task EliminarMuestrasLoteTipoAsync(
            string codigoZona, int nuMuestra)
        {
            await EliminarFilasAsync(TBL_MUESTRAS_LOTE_TIPO,
                $"CONCATENADO = '{codigoZona}' AND NU_MUESTRA = {nuMuestra}",
                "Eliminar MuestrasLoteTipo");
        }

        public async Task EliminarMuestrasLoteTipoTotalAsync(
            string codigoZona, string codigoTipoZona)
        {
            await EliminarFilasAsync(TBL_MUESTRAS_LOTE_TIPO,
                $"CONCATENADO = '{codigoZona}' " +
                $"AND CODIGO_TIPO_ZONA = '{codigoTipoZona}'",
                "Eliminar MuestrasLoteTipo por zona");
        }

        // ===============================================================
        //  TIPO USO OFICINA
        // ===============================================================

        public async Task<LotesTipoTotal> ObtenerTipoUsoOficinaAsync(
            string concatenado, string codigoZona)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            return await QueuedTask.Run(() =>
            {
                if (string.IsNullOrWhiteSpace(concatenado))
                    return new LotesTipoTotal();

                string codProv = concatenado.Substring(0, 1);
                string codCant = concatenado.Substring(1, 2);
                string codDist = concatenado.Substring(3, 2);

                var filtro = new QueryFilter
                {
                    WhereClause = $"CODIGO_PROVINCIA = {codProv} " +
                                  $"AND CODIGO_CANTON = {codCant} " +
                                  $"AND CODIGO_DISTRITO = {codDist} " +
                                  $"AND CODIGO_ZONA_HOMOGENEA = '{codigoZona}'",
                    SubFields = "*"
                };

                using var tabla = _gdb.OpenDataset<Table>(TBL_TIPO_USO_OFICINA);
                using var cursor = tabla.Search(filtro, false);

                if (!cursor.MoveNext()) return new LotesTipoTotal();

                using var row = cursor.Current;
                return new LotesTipoTotal
                {
                    ObjectId = ObtenerIntSeguro(row, "OBJECTID"),
                    CodigoTipoUsoZona = ObtenerStringSeguro(row, "CODIGO_TIPO_USO_ZONA"),
                    CodigoTipoConstruccion = ObtenerStringSeguro(row, "CODIGO_TIPO_CONSTRUCCION")
                };
            });
        }

        public async Task ActualizarTipoUsoOficinaAsync(
            List<LotesTipoTotal> lista)
        {
            if (!SesionApp.EstaAutenticado)
                throw new UnauthorizedAccessException(
                    "Usuario no autorizado para utilizar la aplicación.");

            await QueuedTask.Run(() =>
            {
                var op = new EditOperation { Name = "Actualizar TipoUsoOficina" };

                using var tabla = _gdb.OpenDataset<Table>(TBL_TIPO_USO_OFICINA);

                foreach (var lote in lista)
                {
                    // Solo procesamos registros que NO sean tipo "2"
                    if (lote.CodigoTipoZona == "2") continue;

                    string where = ConstruirWhereTipoUsoOficina(
                        lote.Concatenado, lote.CodTipoZona);

                    bool existe = ExisteEnTabla(tabla, where);

                    if (existe)
                    {
                        var filtro = new QueryFilter { WhereClause = where };
                        using var cursor = tabla.Search(filtro, false);
                        while (cursor.MoveNext())
                        {
                            using var row = cursor.Current;
                            op.Modify(row, new Dictionary<string, object>
                            {
                                ["CODIGO_TIPO_ZONA"] = lote.CodTipoZona,
                                ["CODIGO_TIPO_USO_ZONA"] = lote.CodigoTipoUsoZona,
                                ["CODIGO_TIPO_CONSTRUCCION"] = lote.CodigoTipoConstruccion
                                                                  .ToUpper()
                            });
                        }
                    }
                    else
                    {
                        string codProv = lote.Concatenado.Substring(0, 1);
                        string codCant = lote.Concatenado.Substring(1, 2);
                        string codDist = lote.Concatenado.Substring(3, 2);
                        string codZonaH = lote.Concatenado.Substring(5,
                                             lote.Concatenado.Length - 5);

                        op.Create(tabla, new Dictionary<string, object>
                        {
                            ["CODIGO_PROVINCIA"] = codProv,
                            ["CODIGO_CANTON"] = codCant,
                            ["CODIGO_DISTRITO"] = codDist,
                            ["CODIGO_TIPO_ZONA"] = lote.CodigoTipoZona,
                            ["CODIGO_ZONA_HOMOGENEA"] = codZonaH,
                            ["CODIGO_TIPO_USO_ZONA"] = lote.CodigoTipoUsoZona,
                            ["CODIGO_TIPO_CONSTRUCCION"] = lote.CodigoTipoConstruccion
                        });
                    }
                }

                if (!op.Execute())
                    throw new Exception(
                        $"Error al actualizar TipoUsoOficina: {op.ErrorMessage}");
            });
        }

        // ===============================================================
        //  MOTORES PRIVADOS
        // ===============================================================

        // ---------------------------------------------------------------
        //  ConstruirWherePredios — centraliza las 6 copias del filtro
        //  Reemplaza: el mismo if/else triplicado en Áreas1/2/3 y Frentes1/2/3
        // ---------------------------------------------------------------
        private static string ConstruirWherePredios(
            string codigoZona, string tipoZona, int tipoUrbano)
        {
            string baseWhere  = $"CODIGO_ZONA_HOMEGENEA = '{codigoZona}'";
            string filtroArea = FiltroAreaPredios(codigoZona, tipoZona, tipoUrbano);
            return string.IsNullOrEmpty(filtroArea) ? baseWhere : $"{baseWhere} AND {filtroArea}";
        }

        // Parte de área/ID_ONT del filtro de predios (SIN CODIGO_ZONA_HOMEGENEA), para
        // reusar en el path por campo (ConstruirWherePredios) y en el fallback espacial.
        // Réplica de los 4 casos del legacy ObtenerAreasPredios (Conexion.cs:3096-3128):
        //   R                      → Area_Terreno >= 5000
        //   U single, Length==10   → (sin filtro de área)
        //   U/U (tipoUrbano 1|2)   → ID_ONT = '{tipoUrbano}'   (sin filtro de área)
        //   U single (otro largo)  → Area_Terreno < 5000
        private static string FiltroAreaPredios(
            string codigoZona, string tipoZona, int tipoUrbano)
        {
            if (tipoZona == "R")
                return "Area_Terreno >= 5000";
            if (tipoUrbano > 0)
                return $"ID_ONT = '{tipoUrbano}'";
            if ((codigoZona?.Length ?? 0) == 10)
                return "";
            return "Area_Terreno < 5000";
        }

        // ---------------------------------------------------------------
        //  ConstruirWhereLotesTipoTotal
        //  Reemplaza: el if/else anidado en ObtenerLotesTipoTotal
        // ---------------------------------------------------------------
        private static string ConstruirWhereLotesTipoTotal(
            string codDistrito, string concatenado, string codTipoZona)
        {
            // Caso zona U/U (concatenado de 12 chars con U en pos 5 y 9)
            if (string.IsNullOrEmpty(codDistrito) &&
                concatenado?.Length == 12 &&
                concatenado.Substring(5, 1) == "U" &&
                concatenado.Substring(9, 1) == "U")
            {
                return $"CONCATENADO = '{concatenado.Substring(0, 8)}' " +
                       $"OR CONCATENADO = '{concatenado.Substring(0, 5)}" +
                                          $"{concatenado.Substring(9, 3)}'";
            }

            // Caso zona R/U o solo U o solo R
            if (string.IsNullOrEmpty(codDistrito))
                return $"CONCATENADO = '{concatenado}' " +
                       $"AND CODIGO_TIPO_ZONA = '{codTipoZona}'";

            // Caso por distrito
            string prov = codDistrito.Substring(0, 1);
            string cant = codDistrito.Substring(1, 2);
            string dist = codDistrito.Substring(3, 2);
            return $"CODIGO_PROVINCIA = {prov} " +
                   $"AND CODIGO_CANTON = {cant} " +
                   $"AND CODIGO_DISTRITO = {dist}";
        }

        private static string ConstruirWhereTipoUsoOficina(
            string concatenado, string codTipoZona)
        {
            if (string.IsNullOrWhiteSpace(concatenado)) return "1=0";

            string codProv = concatenado.Substring(0, 1);
            string codCant = concatenado.Substring(1, 2);
            string codDist = concatenado.Substring(3, 2);
            string codZonaH = concatenado.Substring(5, concatenado.Length - 5);

            return $"CODIGO_PROVINCIA = {codProv} " +
                   $"AND CODIGO_CANTON = {codCant} " +
                   $"AND CODIGO_DISTRITO = {codDist} " +
                   $"AND CODIGO_TIPO_ZONA = '{codTipoZona}' " +
                   $"AND CODIGO_ZONA_HOMOGENEA = '{codZonaH}'";
        }

        // ---------------------------------------------------------------
        //  EliminarFilasAsync — motor genérico de borrado con EditOperation
        //  Reemplaza: row.Delete() directo sin transacción en 4 métodos
        // ---------------------------------------------------------------
        private async Task EliminarFilasAsync(
            string nombreTabla, string whereClause, string nombreOperacion)
        {
            await QueuedTask.Run(() =>
            {
                var op = new EditOperation { Name = nombreOperacion };

                using var tabla = _gdb.OpenDataset<Table>(nombreTabla);
                using var cursor = tabla.Search(
                    new QueryFilter
                    {
                        WhereClause = whereClause,
                        SubFields = "OBJECTID"
                    }, false);

                while (cursor.MoveNext())
                {
                    using var row = cursor.Current;
                    op.Delete(row);
                }

                // Nada que borrar → operación vacía: Execute() daría false con
                // "No edits producing database changes were found", pero no es un error.
                if (op.IsEmpty)
                    return;

                if (!op.Execute())
                    throw new Exception(
                        $"Error en '{nombreOperacion}': {op.ErrorMessage}");
            });
        }

        // Helper sync para verificar existencia DENTRO de QueuedTask
        private static bool ExisteEnTabla(Table tabla, string whereClause)
        {
            using var cursor = tabla.Search(
                new QueryFilter
                {
                    WhereClause = whereClause,
                    SubFields = "OBJECTID"
                }, false);
            return cursor.MoveNext();
        }

        // ===============================================================
        //  MAPEADORES
        // ===============================================================

        private static LotesTipoTotal MapearFilaALotesTipoTotal(Row row) => new()
        {
            ObjectId = ObtenerIntSeguro(row, "OBJECTID"),
            CodProvincia = ObtenerStringSeguro(row, "CODIGO_PROVINCIA"),
            CodCanton = ObtenerStringSeguro(row, "CODIGO_CANTON"),
            CodDistrito = ObtenerStringSeguro(row, "CODIGO_DISTRITO"),
            CodZonaHomogenea = ObtenerStringSeguro(row, "CODIGO_ZONA_HOMOGENEA"),
            Anno = ObtenerStringSeguro(row, "ANNO"),
            CodTipoZona = ObtenerStringSeguro(row, "CODIGO_TIPO_ZONA"),
            CodTipoHidrologia = ObtenerStringSeguro(row, "CODIGO_TIPO_HIDROLOGIA"),
            CodTipoUsoTierra = ObtenerStringSeguro(row, "CODIGO_TIPO_USO_TIERRA"),
            CodTipoUbicacionManzana = ObtenerStringSeguro(row, "CODIGO_TIPO_UBICACION_MANZANA"),
            CodTipovia = ObtenerStringSeguro(row, "CODIGO_TIPO_VIA"),
            Area = ObtenerDoubleSeguro(row, "AREA_TIPO"),
            Frente = ObtenerDoubleSeguro(row, "FRENTE"),
            Regularidad = ObtenerDoubleSeguro(row, "REGULARIDAD"),
            Nivel = ObtenerDoubleSeguro(row, "NIVEL"),
            Pendiente = ObtenerDoubleSeguro(row, "PENDIENTE"),
            Servicios1 = ObtenerIntSeguro(row, "SERVICIOS_1"),
            Servicios2 = ObtenerIntSeguro(row, "SERVICIOS_2"),
            Valor = ObtenerDoubleSeguro(row, "VALOR"),
            Promedio = ObtenerDoubleSeguro(row, "PROMEDIO"),
            DesviacionEstandar = ObtenerDoubleSeguro(row, "DESVIACION_ESTANDAR"),
            CoeficienteVariacion = ObtenerDoubleSeguro(row, "COEFICIENTE_VARIACION"),
            LimiteInferior = ObtenerDoubleSeguro(row, "LIMITE_INFERIOR"),
            LimiteSuperior = ObtenerDoubleSeguro(row, "LIMITE_SUPERIOR"),
            CantidadMuestras = ObtenerIntSeguro(row, "CANTIDAD_MUESTRAS"),
            Observaciones = ObtenerStringSeguro(row, "OBSERVACIONES"),
            UbicacionArchivo = ObtenerStringSeguro(row, "UBICACION_ARCHIVO"),
            FechaAlta = ObtenerStringSeguro(row, "FECHA_ALTA"),
            FechaBaja = ObtenerStringSeguro(row, "FECHA_BAJA"),
            Activa = ObtenerIntSeguro(row, "ACTIVA"),
            LoteFincaTipoId = ObtenerIntSeguro(row, "LOTE_FINCA_TIPO_ID"),
            ZonaId = ObtenerIntSeguro(row, "ZONA_ID"),
            Concatenado = ObtenerStringSeguro(row, "CONCATENADO"),
            FincaTipoId = ObtenerStringSeguro(row, "FincaTipo_ID"),
            UsoConcatenado = ObtenerStringSeguro(row, "USO_CONCATENADO"),
            ValorAnterior = ObtenerDoubleSeguro(row, "VALOR_ANTERIOR")
        };

        // ---------------------------------------------------------------
        //  MapearFilaAMuestrasLoteTipo
        //  BUG FIX: CodigoTipoZona = lRow.Fields.FindField().ToString()
        //  devolvía el índice int como string, no el valor del campo.
        // ---------------------------------------------------------------
        private static MuestrasLoteTipo MapearFilaAMuestrasLoteTipo(Row row) => new()
        {
            ObjectId = ObtenerIntSeguro(row, "OBJECTID"),
            Incluir = ObtenerIntSeguro(row, "INCLUIR"),
            Justificacion = ObtenerStringSeguro(row, "JUSTIFICACION"),
            Concatenado = ObtenerStringSeguro(row, "CONCATENADO"),
            NuMuestra = ObtenerIntSeguro(row, "NU_MUESTRA"),
            ValorInvestigacionLote = ObtenerDoubleSeguro(row, "VALOR_INVESTIGACION_LOTE"),
            FactorAjusteTotal = ObtenerFloatSeguro(row, "FACTOR_AJUSTE_TOTAL"),
            ValorAjustado = ObtenerDoubleSeguro(row, "VALOR_AJUSTADO"),
            FactorPorArea = ObtenerFloatSeguro(row, "FACTOR_X_AREA"),
            FactorPorAreaAjustado = ObtenerFloatSeguro(row, "FACTOR_AREA_AJUSTADO"),
            FactorFrente = ObtenerFloatSeguro(row, "FACTOR_FRENTE"),
            FactorRegularidad = ObtenerFloatSeguro(row, "FACTOR_REGULARIDAD"),
            FactorPendiente = ObtenerFloatSeguro(row, "FACTOR_PENDIENTE"),
            FactorNivel = ObtenerFloatSeguro(row, "FACTOR_NIVEL"),
            FactorTipoVia = ObtenerFloatSeguro(row, "FACTOR_TIPO_VIA"),
            FactorServicios1 = ObtenerFloatSeguro(row, "FACTOR_SERVICIOS1"),
            FactorServicios2 = ObtenerFloatSeguro(row, "FACTOR_SERVICIOS2"),
            FactorUbicacion = ObtenerFloatSeguro(row, "FACTOR_UBICACION"),
            FactorClaseSuelo = ObtenerFloatSeguro(row, "FACTOR_CLASE_SUELO"),
            FactorHidrologia = ObtenerFloatSeguro(row, "FACTOR_HIDROLOGIA"),
            // BUG FIX: row["CAMPO"] en vez de row.Fields.FindField("CAMPO").ToString()
            CodigoTipoZona = ObtenerStringSeguro(row, "CODIGO_TIPO_ZONA")
        };

        private static Dictionary<string, object> MapearLotesTipoTotalADiccionario(
            LotesTipoTotal l) => new()
            {
                ["CODIGO_TIPO_ZONA"] = l.CodTipoZona,
                ["AREA_TIPO"] = l.Area,
                ["FRENTE"] = l.Frente,
                ["REGULARIDAD"] = l.Regularidad,
                ["NIVEL"] = l.CodTipoZona == "1"
                                                 ? (object)l.Nivel
                                                 : DBNull.Value,
                ["PENDIENTE"] = l.Pendiente,
                ["SERVICIOS_1"] = l.CodTipoZona == "1"
                                                 ? (object)l.Servicios1
                                                 : DBNull.Value,
                ["SERVICIOS_2"] = l.Servicios2,
                ["CODIGO_TIPO_UBICACION_MANZANA"] = l.CodTipoZona == "1"
                                                 ? (object)l.CodTipoUbicacionManzana
                                                 : DBNull.Value,
                ["CODIGO_TIPO_HIDROLOGIA"] = l.CodTipoHidrologia,
                ["CODIGO_TIPO_USO_TIERRA"] = l.CodTipoUsoTierra,
                ["CODIGO_TIPO_VIA"] = l.CodTipovia,
                ["VALOR"] = l.Valor,
                ["PROMEDIO"] = l.Promedio,
                ["DESVIACION_ESTANDAR"] = l.DesviacionEstandar,
                ["COEFICIENTE_VARIACION"] = l.CoeficienteVariacion,
                ["LIMITE_INFERIOR"] = l.LimiteInferior,
                ["LIMITE_SUPERIOR"] = l.LimiteSuperior,
                ["CANTIDAD_MUESTRAS"] = l.CantidadMuestras,
                ["OBSERVACIONES"] = l.Observaciones,
                ["VALOR_ANTERIOR"] = l.ValorAnterior
            };

        private static Dictionary<string, object> MapearMuestrasLoteTipoADiccionario(
            MuestrasLoteTipo m) => new()
            {
                ["INCLUIR"] = m.Incluir,
                ["JUSTIFICACION"] = m.Justificacion,
                ["CONCATENADO"] = m.Concatenado,
                ["NU_MUESTRA"] = m.NuMuestra,
                ["VALOR_INVESTIGACION_LOTE"] = m.ValorInvestigacionLote,
                ["FACTOR_AJUSTE_TOTAL"] = m.FactorAjusteTotal,
                ["VALOR_AJUSTADO"] = m.ValorAjustado,
                ["FACTOR_X_AREA"] = m.FactorPorArea,
                ["FACTOR_AREA_AJUSTADO"] = m.FactorPorAreaAjustado,
                ["FACTOR_FRENTE"] = m.FactorFrente,
                ["FACTOR_REGULARIDAD"] = m.FactorRegularidad,
                ["FACTOR_PENDIENTE"] = m.FactorPendiente,
                ["FACTOR_NIVEL"] = m.FactorNivel,
                ["FACTOR_TIPO_VIA"] = m.FactorTipoVia,
                ["FACTOR_SERVICIOS1"] = m.FactorServicios1,
                ["FACTOR_SERVICIOS2"] = m.FactorServicios2,
                ["FACTOR_UBICACION"] = m.FactorUbicacion,
                ["FACTOR_CLASE_SUELO"] = m.FactorClaseSuelo,
                ["FACTOR_HIDROLOGIA"] = m.FactorHidrologia,
                ["CODIGO_TIPO_ZONA"] = m.CodigoTipoZona
            };

        // ===============================================================
        //  HELPERS DE CONVERSIÓN SEGURA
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