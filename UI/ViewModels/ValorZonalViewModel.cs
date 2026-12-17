using ArcGIS.Desktop.Mapping;
using ArcGIS.Desktop.Mapping.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using ONT_Hacienda_Pro.Servicios;
using ONT_Hacienda_Pro.Utilidades;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.UI.ViewModels
{
    public partial class ValorZonalViewModel : ObservableObject
    {
        // ===============================================================
        //  COMBOS DE ZONA (cascada igual que LoteTipoViewModel)
        // ===============================================================
        [ObservableProperty] private ObservableCollection<string> _provincias      = new();
        [ObservableProperty] private ObservableCollection<string> _cantones        = new();
        [ObservableProperty] private ObservableCollection<string> _distritos       = new();
        [ObservableProperty] private ObservableCollection<string> _zonasHomogeneas = new();

        [ObservableProperty] private string _provinciaSeleccionada;
        [ObservableProperty] private string _cantonSeleccionado;
        [ObservableProperty] private string _distritoSeleccionado;
        [ObservableProperty] private string _zonaHomogeneaSeleccionada;

        // Tipo de zona: "1" = Urbano, "2" = Rural
        public ObservableCollection<string> TiposZona { get; } =
            new ObservableCollection<string> { "1 - Urbano", "2 - Rural" };
        [ObservableProperty] private string _tipoZonaSeleccionado = "1 - Urbano";

        // ===============================================================
        //  ZONA DUAL URBANA (ej: "U14/U25") — misma lógica que LoteTipo.
        //  El usuario debe elegir cuál sub-zona buscar en LOTESTIPO_TOTAL
        //  (el repositorio guarda una fila por sub-zona, no la dual completa).
        // ===============================================================
        [ObservableProperty] private bool   _esZonaDual;
        [ObservableProperty] private string _subZona1 = "";
        [ObservableProperty] private string _subZona2 = "";
        [ObservableProperty] private int    _indiceSubZona = -1;  // -1 ninguna, 0 SubZona1, 1 SubZona2

        // ===============================================================
        //  LOTES TIPO AGREGADOS — soporta múltiples zonas para análisis
        //  combinado. Cada uno es el "lote a valorar" de una zona homogénea.
        // ===============================================================
        [ObservableProperty] private ObservableCollection<LotesTipoTotal> _lotesAgregados = new();
        [ObservableProperty] private LotesTipoTotal _loteSeleccionadoEnLista;
        [ObservableProperty] private string _descripcionLoteTipo = "";

        // ===============================================================
        //  TABLA DE MUESTRAS CON FACTORES
        // ===============================================================
        [ObservableProperty] private ObservableCollection<FilaMuestraValor> _muestras = new();

        // Solo las muestras INCLUIDAS — alimenta el grid "Resultados". Al marcar
        // "No Incluir" en el grid de arriba, la fila desaparece de este grid.
        [ObservableProperty] private ObservableCollection<FilaMuestraValor> _muestrasResultado = new();

        // ===============================================================
        //  RESULTADOS ESTADÍSTICOS
        // ===============================================================
        [ObservableProperty] private double _valorZonal;
        [ObservableProperty] private double _promedioAjustado;
        [ObservableProperty] private double _desviacionAjustada;
        [ObservableProperty] private double _coefVarAjustado;
        [ObservableProperty] private double _limInferior;
        [ObservableProperty] private double _limSuperior;
        [ObservableProperty] private int    _cantMuestrasIncluidas;

        // ===============================================================
        //  ESTADO
        // ===============================================================
        [ObservableProperty] private string _mensajeEstado;
        [ObservableProperty] private bool   _estaOcupado;
        [ObservableProperty] private string _observaciones = "";

        // Controla visibilidad de la grilla Resultados y bloque de Estadísticas.
        // Se activa solo después de Calcular; se resetea al re-cargar.
        [ObservableProperty] private bool _mostrarResultados;

        // legacy rowLoteValorar: el ÚLTIMO lote del tipo seleccionado al "Cargar Muestras".
        // TODAS las muestras se comparan contra este lote al Calcular (aunque haya varias zonas).
        private LotesTipoTotal _loteAValorar;

        // legacy listaMuestrasGrid / listaMuestrasReporte: muestras releídas de MuestrasFinal
        // al Calcular (una consulta por fila del grid × cada lote de la lista). De acá salen el
        // valor de investigación y las muestras del reporte al Guardar.
        private readonly List<Muestra> _muestrasGrid = new();

        // ===============================================================
        //  CONSTRUCTOR
        // ===============================================================
        public ValorZonalViewModel()
        {
            // legacy dataGridView2_UserDeletingRow: borrar una fila del grid de muestras
            // la saca también del grid de Resultados (no recalcula estadísticas).
            Muestras.CollectionChanged += (s, e) =>
            {
                if (e.Action != System.Collections.Specialized.NotifyCollectionChangedAction.Remove || e.OldItems == null) return;
                foreach (FilaMuestraValor f in e.OldItems)
                {
                    f.PropertyChanged -= FilaMuestra_PropertyChanged;
                    MuestrasResultado.Remove(f);
                }
            };

            ActiveMapViewChangedEvent.Subscribe(OnActiveMapViewChanged);
            if (MapView.Active != null)
                _ = CargarProvinciasAsync();
        }

        private void OnActiveMapViewChanged(ActiveMapViewChangedEventArgs args)
        {
            if (args.IncomingView != null)
                _ = CargarProvinciasAsync();
        }

        // ===============================================================
        //  Reiniciar — deja la pestaña en blanco al reabrir el add-in.
        //  Limpia lotes, muestras, resultados y estadísticos. NO toca la
        //  lista de provincias (referencia).
        // ===============================================================
        public void Reiniciar()
        {
            LotesAgregados.Clear();
            LoteSeleccionadoEnLista = null;
            DescripcionLoteTipo = "";

            Muestras.Clear();
            MuestrasResultado.Clear();
            _loteAValorar = null;
            _muestrasGrid.Clear();

            ProvinciaSeleccionada = null;
            CantonSeleccionado = null;
            DistritoSeleccionado = null;
            ZonaHomogeneaSeleccionada = null;
            Cantones.Clear();
            Distritos.Clear();
            ZonasHomogeneas.Clear();

            TipoZonaSeleccionado = "1 - Urbano";
            EsZonaDual = false;
            SubZona1 = ""; SubZona2 = ""; IndiceSubZona = -1;

            ValorZonal = 0; PromedioAjustado = 0; DesviacionAjustada = 0; CoefVarAjustado = 0;
            LimInferior = 0; LimSuperior = 0; CantMuestrasIncluidas = 0;

            Observaciones = "";
            MostrarResultados = false;
            MensajeEstado = "";
        }

        // ===============================================================
        //  CASCADA PROVINCIA → CANTÓN → DISTRITO → ZONA
        // ===============================================================
        private async Task CargarProvinciasAsync()
        {
            try
            {
                var gdb  = await AppDbContext.TryObtenerConexionAsync();
                if (gdb == null) return; // mapa todavía no listo
                var repo = new RepositorioCatalogos(gdb);
                var data = await repo.ObtenerProvinciasAsync();
                Provincias.Clear();
                foreach (var kvp in data) Provincias.Add(kvp.Value);
            }
            catch { }
        }

        partial void OnProvinciaSeleccionadaChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            _ = CargarCantonesAsync(value.Split('-')[0]);
        }

        private async Task CargarCantonesAsync(string codProv)
        {
            try
            {
                Cantones.Clear(); Distritos.Clear(); ZonasHomogeneas.Clear();
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var data = await repo.ObtenerCantonesAsync(codProv);
                foreach (var kvp in data) Cantones.Add(kvp.Value);
            }
            catch { }
        }

        partial void OnCantonSeleccionadoChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            string codProv = ProvinciaSeleccionada?.Split('-')[0] ?? "";
            string codCant = value.Split('-')[0];
            _ = CargarDistritosAsync(codProv, codCant);
        }

        private async Task CargarDistritosAsync(string codProv, string codCant)
        {
            try
            {
                Distritos.Clear(); ZonasHomogeneas.Clear();
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var data = await repo.ObtenerDistritosAsync(codProv, codCant);
                foreach (var kvp in data) Distritos.Add(kvp.Value);
            }
            catch { }
        }

        partial void OnDistritoSeleccionadoChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            string codProv = ProvinciaSeleccionada?.Split('-')[0] ?? "";
            string codCant = CantonSeleccionado?.Split('-')[0] ?? "";
            string codDist = value.Split('-')[0];
            _ = CargarZonasAsync(codProv, codCant, codDist);
        }

        private async Task CargarZonasAsync(string codProv, string codCant, string codDist)
        {
            try
            {
                ZonasHomogeneas.Clear();
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var data = await repo.ObtenerZonasHomogeneasAsync(codProv, codCant, codDist);
                foreach (var kvp in data)
                    if (!string.IsNullOrEmpty(kvp.Value)) ZonasHomogeneas.Add(kvp.Value);
            }
            catch { }
        }

        partial void OnZonaHomogeneaSeleccionadaChanged(string value)
        {
            // Solo es "dual" cuando ambas sub-zonas son urbanas (U??/U??) —
            // misma condición que LoteTipoViewModel (legacy PostProceso.cs:4941-4948).
            EsZonaDual = false;
            SubZona1   = "";
            SubZona2   = "";

            if (!string.IsNullOrEmpty(value) && value.Contains('/'))
            {
                var partes = value.Split('/');
                if (partes.Length == 2 &&
                    partes[0].StartsWith("U") &&
                    partes[1].StartsWith("U"))
                {
                    SubZona1   = partes[0];
                    SubZona2   = partes[1];
                    EsZonaDual = true;
                }
            }
            IndiceSubZona = -1;
        }

        // Extrae el código numérico del tipo de zona ("1 - Urbano" → "1")
        private string CodTipoZona =>
            TipoZonaSeleccionado?.Split('-')[0].Trim() ?? "1";

        // ===============================================================
        //  AGREGAR ZONA — busca el LoteTipo de la zona seleccionada y lo
        //  agrega a la lista de "Lote a Valorar". Permite acumular varias.
        // ===============================================================
        [RelayCommand]
        private async Task AgregarZonaAsync()
        {
            if (string.IsNullOrEmpty(ProvinciaSeleccionada) ||
                string.IsNullOrEmpty(CantonSeleccionado)    ||
                string.IsNullOrEmpty(DistritoSeleccionado)  ||
                string.IsNullOrEmpty(ZonaHomogeneaSeleccionada))
            {
                MensajeEstado = "Seleccioná provincia, cantón, distrito y zona.";
                return;
            }

            // Solo Urbano + dual exige sub-zona — el legacy en Rural usa la zona
            // completa (PostProceso.cs:4473-4476).
            bool esUrbano = CodTipoZona == "1";
            if (EsZonaDual && esUrbano && IndiceSubZona < 0)
            {
                MensajeEstado = $"La zona es dual ({SubZona1}/{SubZona2}). Seleccioná {SubZona1} o {SubZona2} antes de agregar.";
                return;
            }

            EstaOcupado = true;
            MensajeEstado = "Buscando LoteTipo...";

            try
            {
                // Normaliza combos de la tabla Distritos nueva (acumulativos "601"/"60103")
                // a segmentos puros; el concatenado debe cuadrar con LOTESTIPO_TOTAL. ONT: idempotente.
                string codProv = UbicacionCodigo.Provincia(ProvinciaSeleccionada.Split('-')[0]);
                string codCant = UbicacionCodigo.Segmento(CantonSeleccionado.Split('-')[0]);
                string codDist = UbicacionCodigo.Segmento(DistritoSeleccionado.Split('-')[0]);
                // Para U/U+Urbano: usar la sub-zona seleccionada (LOTESTIPO_TOTAL
                // tiene una fila por sub-zona). Otros casos: la zona completa.
                string zonaEfectiva = (EsZonaDual && esUrbano && IndiceSubZona >= 0)
                    ? (IndiceSubZona == 0 ? SubZona1 : SubZona2)
                    : ZonaHomogeneaSeleccionada;
                string conc    = codProv + codCant + codDist + zonaEfectiva;
                string tipo    = CodTipoZona;

                if (LotesAgregados.Any(l => l.Concatenado == conc && l.CodTipoZona == tipo))
                {
                    MensajeEstado = $"La zona {conc} ya está en la lista.";
                    return;
                }

                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioLotesYPredios(gdb);

                var lotes = await repo.ObtenerLotesTipoTotalAsync("", conc, tipo);
                if (lotes.Count == 0)
                {
                    MensajeEstado = $"No se encontró LoteTipo para {conc} tipo {tipo}. Procesá primero la pestaña Lote Tipo.";
                    return;
                }

                // legacy btnConsultarLoteTipo_Click: limpiarCampos() (grids de muestras,
                // estadísticos, Valor Adoptado y Observaciones); agrega TODAS las filas que
                // devuelve LOTESTIPO_TOTAL y deja en Observaciones las del último lote.
                LimpiarCampos();
                var uso = tipo == "1"
                    ? await repo.ObtenerTipoUsoOficinaAsync(codProv + codCant + codDist, zonaEfectiva)
                    : null;
                foreach (var lote in lotes)
                {
                    // Tipo Residencia / Tipo Comercial desde TIPO_USO_OFICINA (solo urbano).
                    if (tipo == "1" && !string.IsNullOrEmpty(uso?.CodigoTipoConstruccion))
                    {
                        lote.CodigoTipoUsoZona      = uso.CodigoTipoUsoZona;
                        lote.CodigoTipoConstruccion = uso.CodigoTipoConstruccion;
                        if (uso.CodigoTipoUsoZona == "2") lote.TipoResidencia = uso.CodigoTipoConstruccion;
                        else                              lote.TipoComercial  = uso.CodigoTipoConstruccion; // 1 comercial / 3 industrial
                    }
                    LotesAgregados.Add(lote);
                    Observaciones = lote.Observaciones ?? "";
                }

                DescripcionLoteTipo = $"{LotesAgregados.Count} zona(s) en la lista.";
                MensajeEstado = $"Zona {conc} agregada. Total: {LotesAgregados.Count}. Hacé click en 'Cargar Muestras' para procesar.";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al cargar: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  QUITAR ZONA — saca el lote seleccionado de la lista
        // ===============================================================
        [RelayCommand]
        private void QuitarZona()
        {
            if (LoteSeleccionadoEnLista == null) return;
            var quitada = LoteSeleccionadoEnLista;
            LotesAgregados.Remove(quitada);
            LoteSeleccionadoEnLista = null;
            // Si era el lote a valorar, hay que volver a "Cargar Muestras" (en el legacy
            // borrar esa fila hacía fallar el Calcular).
            if (ReferenceEquals(quitada, _loteAValorar)) _loteAValorar = null;

            // Saca solo las muestras de la zona quitada — preserva las demás
            // para no perder el cálculo de factores ya hecho.
            var aQuitar = Muestras
                .Where(f => f.LoteTipoConcatenado == quitada.Concatenado
                         && f.LoteTipoCodTipoZona == quitada.CodTipoZona)
                .ToList();
            foreach (var f in aQuitar) Muestras.Remove(f);

            // Estadísticas quedan desactualizadas hasta el próximo Calcular.
            MostrarResultados = false;
            DescripcionLoteTipo = $"{LotesAgregados.Count} zona(s) en la lista.";
            MensajeEstado = aQuitar.Count > 0
                ? $"Zona removida. {aQuitar.Count} muestra(s) descartadas. Presioná 'Calcular' para actualizar estadísticas."
                : "Zona removida.";
        }

        // ===============================================================
        //  CARGAR MUESTRAS — réplica de btnAgregarMuestras_Click del legacy.
        //  limpiarCampos(); recorre los lotes del grid "Lote a Valorar" cuyo tipo
        //  (por ÁREA: <5000 urbano, >=5000 rural) es el del radio; el ÚLTIMO de
        //  ellos queda como lote a valorar (rowLoteValorar). Por cada uno trae
        //  MuestrasLoteTipo (para el "No Incluir" guardado) y MuestrasFinal.
        // ===============================================================
        [RelayCommand]
        private async Task CalcularDesdeFinalesAsync()
        {
            if (LotesAgregados.Count == 0)
            {
                MensajeEstado = "Primero agregá al menos una zona con 'Agregar'.";
                return;
            }

            EstaOcupado = true;
            MensajeEstado = "Cargando muestras finales...";
            LimpiarCampos();
            _loteAValorar = null;

            try
            {
                var gdb    = await AppDbContext.ObtenerConexionAsync();
                var repoM  = new RepositorioMuestras(gdb);
                var repoLP = new RepositorioLotesYPredios(gdb);

                string codTipoZonaSeleccionada = CodTipoZona;   // radio: "1" urbano / "2" rural

                foreach (var lote in LotesAgregados.ToList())
                {
                    string codigoTipoZona = TipoPorArea(lote.Area);
                    // Si no es del tipo seleccionado, saltar esta fila
                    if (codigoTipoZona != codTipoZonaSeleccionada) continue;

                    _loteAValorar = lote;
                    string concatenado = lote.Concatenado ?? "";
                    if (concatenado.Length < 5) continue;
                    string zonaHomogenea = concatenado.Substring(5);

                    // CARGAR MUESTRAS LOTETIPO (para marcar "No Incluir" como estaba guardado)
                    var listaMuestrasLoteTipo = await repoLP.ObtenerMuestrasLoteTipoAsync(concatenado, codigoTipoZona);

                    // CARGAR MUESTRAS FINALES de la zona del lote
                    var lista = await repoM.ObtenerMuestrasFinalAsync(
                        concatenado.Substring(0, 1), concatenado.Substring(1, 2), concatenado.Substring(3, 2), zonaHomogenea);

                    List<Muestra> listaNueva;
                    // Igual al legacy: mira la zona del COMBO (no la del lote).
                    if ((ZonaHomogeneaSeleccionada ?? "").Trim().Length == 3 && codigoTipoZona == "1")
                    {
                        listaNueva = new List<Muestra>();
                        foreach (var m in lista)
                            if (m.TipoZona == "1") { m.TipoZona = "U"; listaNueva.Add(m); }
                    }
                    else
                    {
                        listaNueva = ObtenerMuestrasRuralUrbano(codigoTipoZona, lista);
                    }

                    foreach (var m in listaNueva)
                    {
                        // legacy ObtenerIncluir: 1 en BD = "No Incluir" marcado.
                        var mlt = listaMuestrasLoteTipo?.FirstOrDefault(x => x.NuMuestra == m.NumeroMuestra);
                        bool noIncluir = mlt != null && mlt.Incluir == 1;

                        var fila = new FilaMuestraValor
                        {
                            NuMuestra      = (int)m.NumeroMuestra,
                            Concatenado    = concatenado,          // legacy: concatenado del lote
                            TipoZona       = m.TipoZona,           // "U" / "R"
                            UsoInmueble    = "",                   // legacy: vacío, lo escribe el valuador (R/C)
                            AreaLote       = m.Area,
                            FrenteLote     = m.Frente,
                            RegLote        = m.Regularidad,
                            PendienteLote  = m.Pendiente,
                            NivelLote      = m.Nivel,
                            ViaLote        = m.TipoVia,
                            Servicios1Lote = m.Servicios1,
                            Servicios2Lote = m.Servicios2,
                            UbicacionLote  = m.Ubicacion,
                            ClaseSueloLote = ClaseSueloATexto(m.CapacidadUsoSuelo),   // romano → número
                            HidrologiaLote = m.Hidrologia,
                            LoteTipoConcatenado = concatenado,
                            LoteTipoCodTipoZona = codigoTipoZona,
                            MuestraOrigen  = m,
                            Incluir        = !noIncluir
                        };
                        fila.PropertyChanged += FilaMuestra_PropertyChanged;
                        Muestras.Add(fila);
                    }
                }

                if (_loteAValorar == null)
                {
                    MensajeEstado = $"No hay lotes {(codTipoZonaSeleccionada == "1" ? "urbanos" : "rurales")} en la lista " +
                                    "(el tipo se determina por el área del lote: < 5000 urbano, >= 5000 rural).";
                    return;
                }

                MensajeEstado = $"{Muestras.Count} muestra(s) cargadas. Completá 'Residencial o Comercial' (R/C) de las muestras incluidas y presioná 'Calcular'.";
            }
            catch (Exception ex)
            {
                MensajeEstado = "Surgió un problema al agregar muestras. " + ex.Message;
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  CALCULAR — réplica de btnCalcular_Click del legacy:
        //  1. Guarda en MuestrasFinal lo editado en el grid de muestras.
        //  2. Relee cada muestra de MuestrasFinal (valor de investigación).
        //  3. Lee las características del lote a valorar (rowLoteValorar).
        //  4. Valida y calcula los factores con los valores del GRID.
        //  5. Estadísticos con 4 decimales.
        // ===============================================================
        [RelayCommand]
        private async Task CalcularValorAsync()
        {
            if (Muestras.Count == 0 || _loteAValorar == null)
            {
                MensajeEstado = "Primero cargá las muestras con 'Cargar Muestras'.";
                return;
            }

            EstaOcupado = true;
            var errores = new List<string>();
            try
            {
                var gdb   = await AppDbContext.ObtenerConexionAsync();
                var repoM = new RepositorioMuestras(gdb);

                // ---- 1 y 2: registrar los cambios de las muestras y releerlas ----
                try
                {
                    MensajeEstado = "Guardando cambios de las muestras...";
                    bool esRural = CodTipoZona == "2";
                    foreach (var fila in Muestras.ToList())
                    {
                        string conc = fila.Concatenado ?? "";
                        if (conc.Length < 5) continue;
                        var muestra = new Muestra
                        {
                            CodigoProvincia   = conc.Substring(0, 1),
                            CodigoCanton      = conc.Substring(1, 2),
                            CodigoDistrito    = conc.Substring(3, 2),
                            CodZonah          = conc.Substring(5),
                            NumeroMuestra     = fila.NuMuestra,
                            Area              = fila.AreaLote,
                            Frente            = fila.FrenteLote,
                            Regularidad       = fila.RegLote,
                            Pendiente         = fila.PendienteLote,
                            Nivel             = fila.NivelLote,
                            TipoVia           = fila.ViaLote,
                            // legacy: solo si NO es rural; en rural queda null → se borra.
                            Ubicacion         = esRural ? null : fila.UbicacionLote,
                            // legacy: se guarda lo que muestra el grid (número, no romano).
                            CapacidadUsoSuelo = fila.ClaseSueloLote,
                            Hidrologia        = fila.HidrologiaLote
                        };
                        await repoM.ActualizarMuestraFinalValorZonalAsync(muestra);
                    }

                    MensajeEstado = "Releyendo muestras...";
                    _muestrasGrid.Clear();
                    foreach (var fila in Muestras.ToList())
                        foreach (var lote in LotesAgregados.ToList())
                        {
                            string conc = lote.Concatenado ?? "";
                            if (conc.Length < 5) continue;
                            var m = await repoM.ObtenerMuestraEspecificaAsync(
                                conc.Substring(0, 5), conc.Substring(5), fila.NuMuestra.ToString(), esFinal: true);
                            if (m != null) _muestrasGrid.Add(m);
                        }
                }
                catch (Exception ex)
                {
                    errores.Add("Ha ocurrido un error al calcular los datos. " + ex.Message);
                }

                // ---- 4: validar ----
                string error = ValidarDatosCalculo();
                if (error != null)
                {
                    MensajeEstado = "No se puede realizar el cálculo. " + error;
                    MostrarResultados = false;
                    return;
                }

                // ---- 4: factores (sobre el lote a valorar, con los valores del grid) ----
                foreach (var fila in Muestras)
                {
                    var mGrid = _muestrasGrid.FirstOrDefault(x => x.NumeroMuestra == fila.NuMuestra);
                    double vit = Math.Round(mGrid?.ValorUnitario20 ?? 0, 2);
                    AplicarFactores(fila, _loteAValorar, vit);
                }

                // ---- 5: estadísticos ----
                RecalcularEstadisticas();
                ActualizarGridResultado();
                MostrarResultados = true;

                string aviso = "";
                if (CantMuestrasIncluidas > 0 && MuestrasResultado.All(m => m.ValorAjustado <= 0) && _loteAValorar.Regularidad <= 0)
                    aviso = " ATENCIÓN: el Lote a Valorar tiene Regularidad en 0 y anula el cálculo (valor ajustado 0).";

                MensajeEstado = (errores.Count > 0 ? string.Join(" ", errores) + " " : "") +
                    (CantMuestrasIncluidas > 0
                        ? $"Promedio: {PromedioAjustado:N4} | N={CantMuestrasIncluidas} | CV={CoefVarAjustado:N4}%. Ingresá el Valor Adoptado y guardá." + aviso
                        : "No hay muestras incluidas en el cálculo.");
            }
            catch (Exception ex)
            {
                MensajeEstado = "Error realizando los cálculos. " + ex.Message;
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  GUARDAR — réplica de btnGuardarValorZonal_Click del legacy:
        //  LotesTipoTotal (desde el grid "Lote a Valorar", solo el tipo del radio
        //  por área), TIPO_USO_OFICINA, MuestrasLoteTipo (desde el grid Resultados)
        //  y al final abre el reporte de Valor Zonal (Report6 rural / Report6U urbano).
        // ===============================================================
        [RelayCommand]
        private async Task GuardarAsync()
        {
            if (LotesAgregados.Count == 0)
            {
                MensajeEstado = "No hay zonas cargadas.";
                return;
            }
            if (ValorZonal <= 0)
            {
                MensajeEstado = "Ingresá el Valor Adoptado (mayor a 0) antes de guardar.";
                return;
            }

            EstaOcupado = true;
            try
            {
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioLotesYPredios(gdb);
                string codTipoZonaSeleccionada = CodTipoZona;

                // ---- Guardar en lotes tipo total ----
                var listaLotesTipoTotal = new List<LotesTipoTotal>();
                foreach (var lote in LotesAgregados.ToList())
                {
                    string codigoTipoZona = TipoPorArea(lote.Area);
                    if (codigoTipoZona != codTipoZonaSeleccionada) continue;

                    lote.Valor                = ValorZonal;
                    lote.Promedio             = PromedioAjustado;
                    lote.DesviacionEstandar   = DesviacionAjustada;
                    lote.CoeficienteVariacion = CoefVarAjustado;
                    lote.LimiteInferior       = LimInferior;
                    lote.LimiteSuperior       = LimSuperior;
                    lote.CantidadMuestras     = CantMuestrasIncluidas;
                    lote.Observaciones        = (Observaciones ?? "").Trim();

                    // Tipo de uso de la zona (legacy :3829): Comercial C* → 1, Industrial I* → 3;
                    // si no, Residencia → 2.
                    string com = (lote.TipoComercial  ?? "").Trim();
                    string res = (lote.TipoResidencia ?? "").Trim();
                    if (com.StartsWith("C", StringComparison.OrdinalIgnoreCase))
                    { lote.CodigoTipoUsoZona = "1"; lote.CodigoTipoConstruccion = com; }
                    else if (com.StartsWith("I", StringComparison.OrdinalIgnoreCase))
                    { lote.CodigoTipoUsoZona = "3"; lote.CodigoTipoConstruccion = com; }
                    else if (res != "")
                    { lote.CodigoTipoUsoZona = "2"; lote.CodigoTipoConstruccion = res; }

                    // El legacy arma un LotesTipoTotal NUEVO desde el grid: el tipo sale del
                    // área y, en rural, Nivel / Servicios 1 / Ubicación no se cargan (quedan 0 / vacío).
                    var g = lote.Clonar();
                    g.CodTipoZona    = codigoTipoZona;
                    g.CodigoTipoZona = codigoTipoZona;
                    if (codigoTipoZona != "1")
                    {
                        g.Nivel = 0;
                        g.Servicios1 = 0;
                        g.CodTipoUbicacionManzana = "";
                    }
                    listaLotesTipoTotal.Add(g);
                }

                if (listaLotesTipoTotal.Count == 0)
                {
                    MensajeEstado = $"No hay lotes {(codTipoZonaSeleccionada == "1" ? "urbanos" : "rurales")} en la lista para guardar.";
                    return;
                }

                // Igual al legacy: primero TIPO_USO_OFICINA, luego LOTESTIPO_TOTAL. Se omiten
                // los lotes sin tipo de uso (en el legacy esos daban error al actualizar).
                var conUso = listaLotesTipoTotal.Where(l => !string.IsNullOrEmpty(l.CodigoTipoUsoZona) &&
                                                            !string.IsNullOrEmpty(l.CodigoTipoConstruccion)).ToList();
                if (conUso.Count > 0)
                    await repo.ActualizarTipoUsoOficinaAsync(conUso);
                await repo.ActualizarLotesTipoTotalAsync(listaLotesTipoTotal);

                // ---- Guardar en muestras lote tipo (filas del grid Resultados, por N° muestra) ----
                var llistaMuestrasLotesTipo = MuestrasResultado
                    .OrderBy(f => f.NuMuestra)
                    .Select(f => f.AMuestrasLoteTipo(f.Concatenado, TipoPorArea(f.AreaLote)))
                    .ToList();
                if (llistaMuestrasLotesTipo.Count > 0)
                    await repo.ActualizarMuestrasLoteTipoAsync(llistaMuestrasLotesTipo);

                string tipoTxt = codTipoZonaSeleccionada == "1" ? "urbano" : "rural";
                DescripcionLoteTipo = $"{listaLotesTipoTotal.Count} zona(s) {tipoTxt} guardadas. Valor: {ValorZonal:N2}";
                MensajeEstado = "Se guardaron correctamente los cálculos.";

                // ---- Generar el reporte (legacy: ReporteCalculoValorZonal / U al guardar) ----
                try
                {
                    AbrirReporteValorZonal(listaLotesTipoTotal, llistaMuestrasLotesTipo, codTipoZonaSeleccionada);
                }
                catch (Exception ex)
                {
                    MensajeEstado = $"Se guardaron los cálculos, pero no se pudo generar el reporte: {ex.Message}";
                }
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Surgió un error al guardar los cálculos. Detalle: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // Réplica del final de btnGuardarValorZonal_Click + ctor de ReporteCalculoValorZonal/U.
        private void AbrirReporteValorZonal(List<LotesTipoTotal> lotes, List<MuestrasLoteTipo> muestrasLT, string codTipoZona)
        {
            // listaMuestrasReporte: muestras releídas al Calcular que están en MuestrasLoteTipo
            // (doble bucle del legacy, en el orden de la lista releída).
            var listaMuestrasReporte = new List<Muestra>();
            foreach (var m in _muestrasGrid)
                foreach (var mlt in muestrasLT)
                    if (mlt.NuMuestra == m.NumeroMuestra) listaMuestrasReporte.Add(m);

            // Clase de suelo en número para el reporte (no romano).
            var lotesReporte = lotes.Select(l => l.Clonar()).ToList();
            foreach (var l in lotesReporte)
                l.CodTipoUsoTierra = ClaseSueloATexto(l.CodTipoUsoTierra);

            // ctor: "INDICAR EL TIPO DE LOTE" (1 → U, si no → R). Si la muestra ya trae U/R
            // (por un guardado anterior en la misma sesión) se respeta.
            foreach (var m in listaMuestrasReporte)
                if (m.TipoZona != "U" && m.TipoZona != "R")
                    m.TipoZona = m.TipoZona == "1" ? "U" : "R";

            // ctor: MuestrasLoteTipo en el mismo orden que las muestras.
            var muestrasLT2 = new List<MuestrasLoteTipo>();
            foreach (var m in listaMuestrasReporte)
                muestrasLT2.AddRange(muestrasLT.Where(x => x.NuMuestra == (int)m.NumeroMuestra));

            byte[] bytes = codTipoZona == "1"
                ? Reportes.ServicioReportes.GenerarReporteValorZonalU(lotesReporte, listaMuestrasReporte, muestrasLT2)
                : Reportes.ServicioReportes.GenerarReporteValorZonal(lotesReporte, listaMuestrasReporte, muestrasLT2);

            string conc  = (lotes.FirstOrDefault()?.Concatenado ?? "").Replace("/", "-");
            string fecha = DateTime.Now.ToString("ddMMyyyy_HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            Reportes.ServicioReportes.AbrirExcel(bytes, $"ReporteCalculoValorZonal{conc}{(codTipoZona == "1" ? "U" : "R")}_{fecha}.xlsx");
        }

        // ===============================================================
        //  VER OBSERVACIONES — abre el diálogo de selección y concatena
        // ===============================================================
        [RelayCommand]
        private void VerObservaciones()
        {
            var dialog = new UI.Dialogs.ObservacionesDialog();
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.TextoConcatenado))
            {
                // Si ya hay texto, lo concatenamos al final
                Observaciones = string.IsNullOrWhiteSpace(Observaciones)
                    ? dialog.TextoConcatenado.Trim()
                    : $"{Observaciones.TrimEnd()} {dialog.TextoConcatenado.Trim()}";
            }
        }

        // ===============================================================
        //  MOTOR PRIVADO
        // ===============================================================
        // Réplica de ValidarDatosCalculo del legacy: solo las muestras incluidas
        // (sin "No Incluir"); uso R/C escrito en el grid, área/frente/regularidad ≠ 0.
        // El legacy se queda con el ÚLTIMO error encontrado.
        private string ValidarDatosCalculo()
        {
            string mensaje = null;
            foreach (var f in Muestras.Where(m => m.Incluir))
            {
                string uso = (f.UsoInmueble ?? "").Trim();
                if (uso != "R" && uso != "C") mensaje = $"Uso inmueble inválido para la muestra {f.NuMuestra}.";
                if (f.AreaLote   == 0) mensaje = $"Área inválida para la muestra {f.NuMuestra}.";
                if (f.FrenteLote == 0) mensaje = $"Frente inválido para la muestra {f.NuMuestra}.";
                if (f.RegLote    == 0) mensaje = $"Regularidad inválida para la muestra {f.NuMuestra}.";
            }
            return mensaje;
        }

        // Estadísticos sobre el grid Resultados (muestras incluidas), con las mismas
        // fórmulas y redondeos (4 decimales) del legacy.
        private void RecalcularEstadisticas()
        {
            double[] vals = Muestras
                .Where(m => m.Incluir)
                .Select(m => Math.Round(m.ValorAjustado, 4))
                .ToArray();

            CantMuestrasIncluidas = vals.Length;
            if (vals.Length == 0)
            {
                PromedioAjustado = DesviacionAjustada = CoefVarAjustado = 0;
                LimInferior = LimSuperior = 0;
                return;
            }

            double promedio = vals.Average();
            // n-1 como el legacy; con una sola muestra el legacy daba NaN → acá 0.
            double desviacion = vals.Length > 1
                ? Math.Sqrt(vals.Sum(d => Math.Pow(d - promedio, 2)) / (vals.Length - 1))
                : 0;
            double coef = (desviacion == 0 && promedio == 0) ? 0 : (desviacion / promedio) * 100;

            PromedioAjustado   = Math.Round(promedio, 4);
            DesviacionAjustada = Math.Round(desviacion, 4);
            CoefVarAjustado    = Math.Round(coef, 4);
            LimInferior        = Math.Round(LimiteLegacy(vals, inferior: true), 4);
            LimSuperior        = Math.Round(LimiteLegacy(vals, inferior: false), 4);
            // El Valor Adoptado NO se auto-setea: lo ingresa el valuador.
        }

        // legacy ObtenerLimiteInferior / ObtenerLimiteSuperior (con su particularidad: si el
        // primer valor es <= 0 ya no lo reemplaza).
        private static double LimiteLegacy(double[] v, bool inferior)
        {
            double lim = v[0];
            for (int t = 1; t < v.Length; t++)
            {
                if (lim <= 0) continue;
                if (inferior ? lim > v[t] : lim < v[t]) lim = v[t];
            }
            return lim;
        }

        // Grid "Resultados" = muestras incluidas del último Calcular (legacy dataGridView3).
        private void ActualizarGridResultado()
        {
            MuestrasResultado.Clear();
            foreach (var m in Muestras.Where(m => m.Incluir))
                MuestrasResultado.Add(m);
        }

        // Igual al legacy: marcar/desmarcar "No Incluir" NO recalcula nada; hay que
        // volver a presionar Calcular.
        private void FilaMuestra_PropertyChanged(object sender, PropertyChangedEventArgs e) { }

        // Limpia Muestras + Resultados desuscribiendo el handler de cada fila.
        private void LimpiarMuestras()
        {
            foreach (var f in Muestras) f.PropertyChanged -= FilaMuestra_PropertyChanged;
            Muestras.Clear();
            MuestrasResultado.Clear();
            _muestrasGrid.Clear();
        }

        // legacy limpiarCampos(): grids de muestras, estadísticos, Valor Adoptado y Observaciones.
        private void LimpiarCampos()
        {
            LimpiarMuestras();
            PromedioAjustado = DesviacionAjustada = CoefVarAjustado = 0;
            LimInferior = LimSuperior = 0;
            CantMuestrasIncluidas = 0;
            ValorZonal = 0;
            Observaciones = "";
            MostrarResultados = false;
        }

        // ===============================================================
        //  FACTORES de una fila — réplica del bucle de btnCalcular_Click.
        //  Usa los valores del GRID de muestras (editables) contra el lote a
        //  valorar; la rama urbana/rural la decide la columna "Tipo Lote a
        //  Valorar" (U / R) de la fila. Factores redondeados a 4 decimales
        //  (como quedaban en el grid); el valor ajustado usa el total sin redondear.
        // ===============================================================
        private static void AplicarFactores(FilaMuestraValor fila, LotesTipoTotal lote, double valorInv)
        {
            fila.ValorInvestigacionLote = valorInv;
            if (!fila.Incluir) return;   // "No Incluir": no se calcula (sale de Resultados)

            string tz = (fila.TipoZona ?? "").Trim();
            double areaM = fila.AreaLote, areaLote = lote.Area;

            double fArea = 0, fAreaAj = 0, fFrente = 0, fS1 = 0, fNivel = 0, fUbic = 0, fSuelo = 0, fHidro = 0;

            if (tz == "U")
            {
                fArea   = ServicioCalculos.FactorAreaUrbano(areaM, areaLote);
                fAreaAj = ServicioCalculos.FactorAreaUrbanoAjustado(areaM, areaLote);
                fFrente = ServicioCalculos.FactorFrenteUrbano(fila.FrenteLote, lote.Frente);
                fS1     = ServicioCalculos.FactorServicios1Urbano(lote.Servicios1, fila.Servicios1Lote);
                fNivel  = ServicioCalculos.FactorNivel(lote.Nivel, fila.NivelLote);
                fUbic   = ServicioCalculos.FactorUbicacion(
                              ParseI(fila.UbicacionLote), ParseI(lote.CodTipoUbicacionManzana),
                              areaM, areaLote, (fila.UsoInmueble ?? "").Trim());
                fSuelo  = 1;
                fHidro  = 1;
            }
            else if (tz == "R")
            {
                fArea   = ServicioCalculos.FactorAreaRural(areaM, areaLote);
                fFrente = ServicioCalculos.FactorFrenteRural(fila.FrenteLote, lote.Frente);
                fNivel  = 1;
                fS1     = 1;
                fUbic   = 1;
                fSuelo  = ServicioCalculos.FactorCapacidadUsoSuelo(
                              ClaseSueloANumero(lote.CodTipoUsoTierra), ClaseSueloANumero(fila.ClaseSueloLote));
                fHidro  = ServicioCalculos.FactorHidrologia(
                              ParseD(lote.CodTipoHidrologia), ParseD(fila.HidrologiaLote));
            }

            double fReg  = ServicioCalculos.FactorRegularidad(areaM, areaLote, fila.RegLote, lote.Regularidad);
            double fPend = tz == "U"
                ? ServicioCalculos.FactorPendienteUrbano(fila.PendienteLote, lote.Pendiente)
                : ServicioCalculos.FactorPendiente(fila.PendienteLote, lote.Pendiente);
            double fVia  = ServicioCalculos.FactorTipoVia(ParseD(fila.ViaLote), ParseD(lote.CodTipovia));
            double fS2   = ServicioCalculos.FactorServicios2(lote.Servicios2, fila.Servicios2Lote);

            // Rural incluye clase de suelo e hidrología; el resto (urbano) no.
            // El área del total es la NO ajustada.
            double total = tz == "R"
                ? fArea * fFrente * fReg * fPend * fNivel * fVia * fS1 * fS2 * fUbic * fSuelo * fHidro
                : fArea * fFrente * fReg * fPend * fNivel * fVia * fS1 * fS2 * fUbic;

            fila.FactorPorArea         = R4(fArea);
            fila.FactorPorAreaAjustado = tz == "U" ? R4(fAreaAj) : 0f;   // rural: columna vacía en el legacy
            fila.FactorFrente          = R4(fFrente);
            fila.FactorRegularidad     = R4(fReg);
            fila.FactorPendiente       = R4(fPend);
            fila.FactorNivel           = R4(fNivel);
            fila.FactorTipoVia         = R4(fVia);
            fila.FactorServicios1      = R4(fS1);
            fila.FactorServicios2      = R4(fS2);
            fila.FactorUbicacion       = R4(fUbic);
            fila.FactorClaseSuelo      = R4(fSuelo);
            fila.FactorHidrologia      = R4(fHidro);
            fila.FactorAjusteTotal     = R4(total);
            fila.ValorAjustado         = Math.Round(valorInv * total, 2);
        }

        private static float R4(double v) => (float)Math.Round(v, 4);

        // Tipo de lote por área, como el legacy (fila del grid): < 5000 urbano "1", si no rural "2".
        private static string TipoPorArea(double area) => area < 5000 ? "1" : "2";

        // legacy obtenerMuestrasRuralUrbano: "2" rural → Area >= 5000 o 0; urbano →
        // 0 < Area < 5000 o 0. Marca TipoZona R/U y ordena por número de muestra.
        private static List<Muestra> ObtenerMuestrasRuralUrbano(string codTipoZona, List<Muestra> lista)
        {
            var nueva = new List<Muestra>();
            foreach (var m in lista ?? new List<Muestra>())
            {
                if (codTipoZona == "2")
                {
                    if (m.Area >= 5000 || m.Area == 0.0) { m.TipoZona = "R"; nueva.Add(m); }
                }
                else if ((m.Area < 5000 && m.Area > 0) || m.Area == 0.0) { m.TipoZona = "U"; nueva.Add(m); }
            }
            return nueva.OrderBy(x => x.NumeroMuestra).ToList();
        }

        // Clase de suelo para mostrar en el grid / reporte: romano I..VIII → "1".."8".
        // (Si ya viene en número —el legacy la guarda así al Calcular— se deja igual.)
        private static string ClaseSueloATexto(string s)
        {
            string v = (s ?? "").Trim();
            int i = Array.IndexOf(new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" }, v.ToUpperInvariant());
            return i >= 0 ? (i + 1).ToString() : v;
        }

        private static double ParseD(string s) =>
            double.TryParse(s, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0;

        private static int ParseI(string s) =>
            int.TryParse(s, out int v) ? v : 0;

        // Extrae el número de zona del código (quita prefijo R/U y toma solo dígitos).
        // Ej: "R17" → "17", "U03" → "03", "R17/U17" → "17".
        private static string NumeroZona(string codZona) =>
            new string((codZona ?? "").Split('/')[0].Where(char.IsDigit).ToArray());

        // La capacidad de uso de suelo se guarda en ROMANO (I..VIII) tanto en el lote
        // (CODIGO_TIPO_USO_TIERRA) como en la muestra (CAPACIDAD_USO_SUELO). El legacy la
        // convierte a numérico antes de calcular el factor de suelo (PostProceso.cs:3649
        // y 4978). Sin esto, ParseD("III") daba 0 y el factor de suelo salía mal.
        private static double ClaseSueloANumero(string s)
        {
            switch ((s ?? "").Trim().ToUpperInvariant())
            {
                case "I":    return 1;
                case "II":   return 2;
                case "III":  return 3;
                case "IV":   return 4;
                case "V":    return 5;
                case "VI":   return 6;
                case "VII":  return 7;
                case "VIII": return 8;
                default:     return ParseD(s);   // por si ya viniera numérico
            }
        }
    }

    // ========================================================================
    //  FilaMuestraValor — DTO observable para el DataGrid del valor zonal
    //  Incluir y Justificacion son editables por el usuario.
    // ========================================================================
    public partial class FilaMuestraValor : ObservableObject
    {
        public int    NuMuestra              { get; set; }
        public double ValorInvestigacionLote  { get; set; }
        public float  FactorPorArea          { get; set; }
        public float  FactorPorAreaAjustado  { get; set; }
        public float  FactorFrente           { get; set; }
        public float  FactorRegularidad      { get; set; }
        public float  FactorPendiente        { get; set; }
        public float  FactorNivel            { get; set; }
        public float  FactorTipoVia          { get; set; }
        public float  FactorServicios1       { get; set; }
        public float  FactorServicios2       { get; set; }
        public float  FactorUbicacion        { get; set; }
        public float  FactorClaseSuelo       { get; set; }
        public float  FactorHidrologia       { get; set; }
        public float  FactorAjusteTotal      { get; set; }
        public double ValorAjustado          { get; set; }
        public string Concatenado            { get; set; }
        public string TipoZona               { get; set; }
        public string UsoInmueble            { get; set; }

        // Datos físicos de la muestra — para el DataGrid "Lote Tipo"
        public double AreaLote               { get; set; }
        public double FrenteLote             { get; set; }
        public double RegLote                { get; set; }
        public double PendienteLote          { get; set; }
        public double NivelLote              { get; set; }
        public string ViaLote               { get; set; }
        public long   Servicios1Lote         { get; set; }
        public int    Servicios2Lote         { get; set; }
        public string UbicacionLote          { get; set; }
        public string ClaseSueloLote         { get; set; }
        public string HidrologiaLote         { get; set; }

        // Identidad del LoteTipo origen — para agrupar al guardar
        public string LoteTipoConcatenado    { get; set; }
        public string LoteTipoCodTipoZona    { get; set; }

        // Muestra cruda de origen — para recalcular los factores al presionar Calcular
        // con las características del lote editadas (igual que el legacy relee el grid).
        public Muestra MuestraOrigen         { get; set; }

        [ObservableProperty] private bool   _incluir = true;
        [ObservableProperty] private string _justificacion = "";

        public static FilaMuestraValor DesdeMuestrasLoteTipo(MuestrasLoteTipo m) => new()
        {
            NuMuestra              = m.NuMuestra,
            ValorInvestigacionLote  = m.ValorInvestigacionLote,
            FactorPorArea          = m.FactorPorArea,
            FactorPorAreaAjustado  = m.FactorPorAreaAjustado,
            FactorFrente           = m.FactorFrente,
            FactorRegularidad      = m.FactorRegularidad,
            FactorPendiente        = m.FactorPendiente,
            FactorNivel            = m.FactorNivel,
            FactorTipoVia          = m.FactorTipoVia,
            FactorServicios1       = m.FactorServicios1,
            FactorServicios2       = m.FactorServicios2,
            FactorUbicacion        = m.FactorUbicacion,
            FactorClaseSuelo       = m.FactorClaseSuelo,
            FactorHidrologia       = m.FactorHidrologia,
            FactorAjusteTotal      = m.FactorAjusteTotal,
            ValorAjustado          = m.ValorAjustado,
            Incluir                = m.Incluir != 1,   // BD: 1 = "No Incluir" (legacy)
            Justificacion          = m.Justificacion ?? ""
        };

        public MuestrasLoteTipo AMuestrasLoteTipo(string concatenado, string codigoTipoZona) => new()
        {
            NuMuestra              = NuMuestra,
            Concatenado            = concatenado,
            ValorInvestigacionLote  = ValorInvestigacionLote,
            FactorAjusteTotal      = FactorAjusteTotal,
            ValorAjustado          = ValorAjustado,
            FactorPorArea          = FactorPorArea,
            // Rural no usa área ajustada — el legacy guarda 0 (PostProceso.cs:3898).
            FactorPorAreaAjustado  = codigoTipoZona == "1" ? FactorPorAreaAjustado : 0f,
            FactorFrente           = FactorFrente,
            FactorRegularidad      = FactorRegularidad,
            FactorPendiente        = FactorPendiente,
            FactorNivel            = FactorNivel,
            FactorTipoVia          = FactorTipoVia,
            FactorServicios1       = FactorServicios1,
            FactorServicios2       = FactorServicios2,
            FactorUbicacion        = FactorUbicacion,
            FactorClaseSuelo       = FactorClaseSuelo,
            FactorHidrologia       = FactorHidrologia,
            Incluir                = Incluir ? 0 : 1,   // BD: 1 = "No Incluir" (legacy ObtenerIncluirDelGridView)
            Justificacion          = Justificacion,
            CodigoTipoZona         = codigoTipoZona
        };


    }

}
