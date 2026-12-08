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

        // ===============================================================
        //  CONSTRUCTOR
        // ===============================================================
        public ValorZonalViewModel()
        {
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

                // Tipo Residencia / Tipo Comercial desde TIPO_USO_OFICINA (solo urbano),
                // igual al legacy btnConsultarLoteTipo_Click (PostProceso.cs:3683).
                var lote = lotes[0];
                if (tipo == "1")
                {
                    var uso = await repo.ObtenerTipoUsoOficinaAsync(codProv + codCant + codDist, zonaEfectiva);
                    if (!string.IsNullOrEmpty(uso?.CodigoTipoConstruccion))
                    {
                        lote.CodigoTipoUsoZona      = uso.CodigoTipoUsoZona;
                        lote.CodigoTipoConstruccion = uso.CodigoTipoConstruccion;
                        if (uso.CodigoTipoUsoZona == "2") lote.TipoResidencia = uso.CodigoTipoConstruccion;
                        else                              lote.TipoComercial  = uso.CodigoTipoConstruccion; // 1 comercial / 3 industrial
                    }
                }

                LotesAgregados.Add(lote);

                // Al agregar/quitar zonas, las muestras y resultados previos
                // dejan de ser válidos. Forzamos al usuario a recargar.
                LimpiarMuestras();
                MostrarResultados = false;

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
        //  CALCULAR DESDE FINALES — para cada Lote en la lista, carga
        //  MuestrasFinal y computa factores. Las muestras de todas las
        //  zonas quedan combinadas en una sola tabla.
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
            // Al recargar muestras, los resultados anteriores se ocultan
            // hasta que el usuario presione Calcular nuevamente.
            MostrarResultados = false;

            try
            {
                var gdb   = await AppDbContext.ObtenerConexionAsync();
                var repoM = new RepositorioMuestras(gdb);

                LimpiarMuestras();
                int zonasSinMuestras = 0;

                // Igual al legacy (radio rural/urbano): se procesa SOLO el tipo
                // seleccionado. Rural y urbano se valoran por separado — no se mezclan
                // en un mismo promedio (escalas de valor distintas).
                var lotesDelTipo = LotesAgregados.Where(l => l.CodTipoZona == CodTipoZona).ToList();
                if (lotesDelTipo.Count == 0)
                {
                    MensajeEstado = $"No hay lotes {(CodTipoZona == "1" ? "urbanos" : "rurales")} en la lista. " +
                                    "Cambiá el radio Rural/Urbano al tipo que agregaste, o agregá zonas de este tipo.";
                    return;
                }

                foreach (var lote in lotesDelTipo)
                {
                    // Las muestras guardan la zona COMPLETA (dual) en cod_ZonaH — p.ej.
                    // "R07/U07" — igual que lote.CodZonaHomogenea, así que se consulta directo.
                    var muestras = await repoM.ObtenerMuestrasFinalAsync(
                        lote.CodProvincia, lote.CodCanton, lote.CodDistrito, lote.CodZonaHomogenea);

                    if (muestras == null || muestras.Count == 0)
                    {
                        zonasSinMuestras++;
                        continue;
                    }

                    // Separar rural/urbano por ÁREA (legacy obtenerMuestrasRuralUrbano):
                    // rural (CodTipoZona="2") → Area>=5000; urbano ("1") → Area<5000.
                    // Area==0 entra en ambos.
                    // Excepción legacy (PostProceso.cs:4951): zona NO dual (código de 3, ej. "U03")
                    // valorada como urbana → todas las muestras con TipoZona "1", sin filtro de área.
                    // No se descartan muestras por valor (el legacy no lo hace).
                    bool loteRural = lote.CodTipoZona != "1";
                    bool urbanaSimple = !loteRural && (lote.CodZonaHomogenea ?? "").Trim().Length == 3;
                    foreach (var m in muestras)
                    {
                        if (urbanaSimple)
                        {
                            if ((m.TipoZona ?? "").Trim() != "1") continue;
                        }
                        else if (m.Area != 0)
                        {
                            if (loteRural && m.Area < 5000) continue;    // urbana en lote rural
                            if (!loteRural && m.Area >= 5000) continue;  // rural en lote urbano
                        }

                        var fila = CalcularFactoresMuestra(m, lote);
                        fila.LoteTipoConcatenado = lote.Concatenado;
                        fila.LoteTipoCodTipoZona = lote.CodTipoZona;
                        fila.MuestraOrigen       = m;
                        fila.PropertyChanged += FilaMuestra_PropertyChanged;
                        Muestras.Add(fila);
                    }
                }

                string suffix = zonasSinMuestras > 0
                    ? $" ({zonasSinMuestras} zona(s) sin muestras)"
                    : "";
                MensajeEstado = $"{Muestras.Count} muestra(s) cargadas desde {LotesAgregados.Count} zona(s){suffix}. Presioná 'Calcular' para ver los resultados.";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  CALCULAR VALOR ZONAL — estadísticas de muestras incluidas
        // ===============================================================
        [RelayCommand]
        private void CalcularValor()
        {
            // Igual que el legacy: Calcular relee las características del lote (que el
            // usuario pudo editar en "Lote a Valorar") y recalcula los factores.
            // Validación previa del legacy (ValidarDatosCalculo, PostProceso.cs:4476):
            // cada muestra incluida debe tener uso R/C y área, frente y regularidad ≠ 0.
            string error = ValidarDatosCalculo();
            if (error != null)
            {
                MensajeEstado = "No se puede realizar el cálculo. " + error;
                MostrarResultados = false;
                return;
            }

            RecalcularFactoresDesdeLotes();
            RecalcularEstadisticas();

            if (CantMuestrasIncluidas == 0 || Muestras.Where(m => m.Incluir).All(m => m.ValorAjustado <= 0))
            {
                // Caso típico: el Lote a Valorar tiene Regularidad en 0, lo que anula el
                // factor total (POWER(0,x)=0 → ValorAjustado=0), igual que el legacy.
                bool hayMuestras   = Muestras.Count > 0;
                bool hayIncluidas  = Muestras.Any(m => m.Incluir);
                bool loteSinCaract = LotesAgregados.Any(l => l.Regularidad <= 0);

                if (hayMuestras && hayIncluidas && loteSinCaract)
                    MensajeEstado = "El Lote a Valorar tiene Regularidad en 0, lo que anula el cálculo " +
                                    "(el valor ajustado da 0). Completá las características del lote " +
                                    "(Regularidad, Pendiente, Nivel, etc.) en el grid 'Lote a Valorar' y volvé a Calcular.";
                else if (hayMuestras && hayIncluidas)
                    MensajeEstado = "Las muestras incluidas dan valor ajustado 0. Revisá las características del Lote a Valorar.";
                else
                    MensajeEstado = "No hay muestras marcadas como incluidas.";

                MostrarResultados = false;
                return;
            }

            MostrarResultados = true;
            ActualizarGridResultado();
            MensajeEstado = $"Promedio: {PromedioAjustado:N2} | N={CantMuestrasIncluidas} | CV={CoefVarAjustado:N2}%. Ingresá el Valor Adoptado y guardá.";
        }

        // ===============================================================
        //  GUARDAR — MuestrasLoteTipo + VALOR en LotesTipoTotal.
        //  Cada zona recibe el mismo ValorZonal calculado del combinado
        //  (es el resultado del análisis multi-zona).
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

                // 1. Guardar muestras con factores agrupadas por su LoteTipo origen.
                //    Igual al legacy (PostProceso.cs:3862): solo las que entraron al cálculo;
                //    las marcadas "No Incluir" no se guardan (el reporte AE se arma con estas).
                var muestrasPorLote = Muestras
                    .Where(f => f.Incluir && !string.IsNullOrEmpty(f.LoteTipoConcatenado))
                    .GroupBy(f => new { f.LoteTipoConcatenado, f.LoteTipoCodTipoZona });

                foreach (var grupo in muestrasPorLote)
                {
                    var lista = grupo
                        .Select(f => f.AMuestrasLoteTipo(grupo.Key.LoteTipoConcatenado, grupo.Key.LoteTipoCodTipoZona))
                        .ToList();
                    if (lista.Count > 0)
                        await repo.ActualizarMuestrasLoteTipoAsync(lista);
                }

                // 2. Actualizar valor + estadísticas SOLO en los lotes del tipo
                //    seleccionado (rural/urbano por separado, igual al legacy que guarda
                //    solo el tipo del radio: PostProceso.cs:3743).
                var lotesDelTipo = LotesAgregados.Where(l => l.CodTipoZona == CodTipoZona).ToList();
                foreach (var lote in lotesDelTipo)
                {
                    lote.Valor                = ValorZonal;
                    lote.Promedio             = PromedioAjustado;
                    lote.DesviacionEstandar   = DesviacionAjustada;
                    // En porcentaje (ej. 12.34), como el legacy (tbxCoeficienteVariacion).
                    lote.CoeficienteVariacion = CoefVarAjustado;
                    lote.LimiteInferior       = LimInferior;
                    lote.LimiteSuperior       = LimSuperior;
                    lote.CantidadMuestras     = CantMuestrasIncluidas;
                    lote.Observaciones        = Observaciones;
                    lote.CodigoTipoZona       = lote.CodTipoZona;

                    // Tipo de uso de la zona (legacy PostProceso.cs:3829): Comercial C* → 1,
                    // Industrial I* → 3; si no, Residencia → 2. La clase de suelo ya queda en
                    // romano vía ClaseSueloNumero (lo que se editó en el grid).
                    string com = (lote.TipoComercial  ?? "").Trim();
                    string res = (lote.TipoResidencia ?? "").Trim();
                    if (com.StartsWith("C", StringComparison.OrdinalIgnoreCase))
                    { lote.CodigoTipoUsoZona = "1"; lote.CodigoTipoConstruccion = com; }
                    else if (com.StartsWith("I", StringComparison.OrdinalIgnoreCase))
                    { lote.CodigoTipoUsoZona = "3"; lote.CodigoTipoConstruccion = com; }
                    else if (res != "")
                    { lote.CodigoTipoUsoZona = "2"; lote.CodigoTipoConstruccion = res; }
                }

                // Igual al legacy: primero TIPO_USO_OFICINA, luego LOTESTIPO_TOTAL. El repo
                // ignora los rurales (CodigoTipoZona "2"). Se omiten los lotes sin tipo de
                // uso para no sobrescribir con vacío lo que ya hay en la BD.
                var conUso = lotesDelTipo.Where(l => !string.IsNullOrEmpty(l.CodigoTipoUsoZona) &&
                                                     !string.IsNullOrEmpty(l.CodigoTipoConstruccion)).ToList();
                if (conUso.Count > 0)
                    await repo.ActualizarTipoUsoOficinaAsync(conUso);

                await repo.ActualizarLotesTipoTotalAsync(lotesDelTipo);

                string tipoTxt = CodTipoZona == "1" ? "urbano" : "rural";
                DescripcionLoteTipo = $"{lotesDelTipo.Count} zona(s) {tipoTxt} guardadas. Valor: {ValorZonal:N2}";
                MensajeEstado = $"Guardado ({tipoTxt}). Valor Zonal: {ValorZonal:N2} aplicado a {lotesDelTipo.Count} zona(s) ({CantMuestrasIncluidas} muestras incluidas).";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al guardar: {ex.Message}";
            }
            finally { EstaOcupado = false; }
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
        //  MOTOR PRIVADO — recalcula estadísticas de muestras incluidas
        // ===============================================================
        // Réplica de ValidarDatosCalculo del legacy: solo revisa las muestras incluidas.
        // Devuelve null si todo está bien, o el mensaje de la primera muestra inválida.
        private string ValidarDatosCalculo()
        {
            foreach (var f in Muestras.Where(m => m.Incluir))
            {
                string uso = (f.UsoInmueble ?? "").Trim();
                if (uso != "R" && uso != "C") return $"Uso inmueble inválido para la muestra {f.NuMuestra}.";
                if (f.AreaLote   == 0) return $"Área inválida para la muestra {f.NuMuestra}.";
                if (f.FrenteLote == 0) return $"Frente inválido para la muestra {f.NuMuestra}.";
                if (f.RegLote    == 0) return $"Regularidad inválida para la muestra {f.NuMuestra}.";
            }
            return null;
        }

        private void RecalcularEstadisticas()
        {
            double[] vals = Muestras
                .Where(m => m.Incluir)   // como el legacy: todas las incluidas, aunque den 0
                .Select(m => m.ValorAjustado)
                .ToArray();

            if (vals.Length == 0)
            {
                PromedioAjustado = DesviacionAjustada = CoefVarAjustado = 0;
                LimInferior = LimSuperior = 0;   // no se toca ValorZonal (valor adoptado del usuario)
                CantMuestrasIncluidas = 0;
                return;
            }

            PromedioAjustado      = Math.Round(Estadisticas.Promedio(vals), 2);
            DesviacionAjustada    = Math.Round(Estadisticas.DesviacionEstandar(vals), 2);
            CoefVarAjustado       = Math.Round(Estadisticas.CoeficienteVariacion(vals) * 100, 2);
            LimInferior           = Math.Round(vals.Min(), 2);
            LimSuperior           = Math.Round(vals.Max(), 2);
            CantMuestrasIncluidas = vals.Length;
            // El Valor Adoptado NO se auto-setea al promedio: lo ingresa el valuador
            // (igual que el legacy tbxValorAdoptado) y puede diferir del promedio
            // (p.ej. promedio 2700 → adoptado 3200 por criterio pericial).
        }

        // Reconstruye el grid "Resultados" con SOLO las muestras incluidas (ValorAjustado>0).
        private void ActualizarGridResultado()
        {
            MuestrasResultado.Clear();
            foreach (var m in Muestras.Where(m => m.Incluir))
                MuestrasResultado.Add(m);
        }

        // Al togglear "No Incluir" en el grid de arriba: recalcula estadística, refresca
        // el grid Resultados (la fila excluida desaparece) y actualiza el mensaje.
        private void FilaMuestra_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(FilaMuestraValor.Incluir)) return;
            if (!MostrarResultados) return;

            RecalcularEstadisticas();
            ActualizarGridResultado();

            MensajeEstado = CantMuestrasIncluidas > 0
                ? $"Promedio: {PromedioAjustado:N2} | N={CantMuestrasIncluidas} | CV={CoefVarAjustado:N2}%. Ingresá el Valor Adoptado y guardá."
                : "No hay muestras marcadas como incluidas.";
        }

        // Limpia Muestras + Resultados desuscribiendo el handler de cada fila.
        private void LimpiarMuestras()
        {
            foreach (var f in Muestras) f.PropertyChanged -= FilaMuestra_PropertyChanged;
            Muestras.Clear();
            MuestrasResultado.Clear();
        }

        // Recalcula los FACTORES de cada muestra desde las características ACTUALES del
        // lote (el usuario pudo editarlas en el grid "Lote a Valorar"). Igual que el
        // legacy, que en Calcular relee rowLoteValorar. Los factores/ValorAjustado se
        // actualizan en la misma fila; el grid Resultados se refresca al reconstruirse.
        private void RecalcularFactoresDesdeLotes()
        {
            foreach (var fila in Muestras)
            {
                if (fila.MuestraOrigen == null) continue;
                var lote = LotesAgregados.FirstOrDefault(
                    l => l.Concatenado == fila.LoteTipoConcatenado && l.CodTipoZona == fila.LoteTipoCodTipoZona);
                if (lote == null) continue;

                var r = CalcularFactoresMuestra(fila.MuestraOrigen, lote);
                fila.ValorInvestigacionLote = r.ValorInvestigacionLote;
                fila.FactorPorArea          = r.FactorPorArea;
                fila.FactorPorAreaAjustado  = r.FactorPorAreaAjustado;
                fila.FactorFrente           = r.FactorFrente;
                fila.FactorRegularidad      = r.FactorRegularidad;
                fila.FactorPendiente        = r.FactorPendiente;
                fila.FactorNivel            = r.FactorNivel;
                fila.FactorTipoVia          = r.FactorTipoVia;
                fila.FactorServicios1       = r.FactorServicios1;
                fila.FactorServicios2       = r.FactorServicios2;
                fila.FactorUbicacion        = r.FactorUbicacion;
                fila.FactorClaseSuelo       = r.FactorClaseSuelo;
                fila.FactorHidrologia       = r.FactorHidrologia;
                fila.FactorAjusteTotal      = r.FactorAjusteTotal;
                fila.ValorAjustado          = r.ValorAjustado;
            }
        }

        // ===============================================================
        //  MOTOR PRIVADO — calcular factores para una muestra
        // ===============================================================
        private static FilaMuestraValor CalcularFactoresMuestra(Muestra m, LotesTipoTotal lote)
        {
            bool esUrbano = lote.CodTipoZona == "1";

            double areaLote   = lote.Area;
            double areaM      = m.Area;
            double frenteLote = lote.Frente;
            double frenteM    = m.Frente;

            float fArea, fAreaAj, fFrente, fReg, fPend, fNivel, fVia, fS1, fS2, fUbic, fSuelo, fHidro;

            // ORDEN LEGACY: los factores se calculan f(muestra, lote) — la MUESTRA va
            // PRIMERO. El legacy pasa dataGridView2=muestra y rowLoteValorar=lote
            // (PostProceso.cs:4149-4171 lote, 4223+ muestra). El Pro los tenía al revés
            // en TODOS los factores → salían recíprocos. Se intercambiaron los argumentos.
            if (esUrbano)
            {
                fArea   = (float)ServicioCalculos.FactorAreaUrbano(areaM, areaLote);
                fAreaAj = (float)ServicioCalculos.FactorAreaUrbanoAjustado(areaM, areaLote);
                fFrente = (float)ServicioCalculos.FactorFrenteUrbano(frenteM, frenteLote);
                fReg    = (float)ServicioCalculos.FactorRegularidad(areaM, areaLote, m.Regularidad, lote.Regularidad);
                fPend   = (float)ServicioCalculos.FactorPendienteUrbano(m.Pendiente, lote.Pendiente);
                fNivel  = (float)ServicioCalculos.FactorNivel(lote.Nivel, m.Nivel);
                fVia    = (float)ServicioCalculos.FactorTipoVia(ParseD(m.TipoVia), ParseD(lote.CodTipovia));
                fS1     = (float)ServicioCalculos.FactorServicios1Urbano(lote.Servicios1, m.Servicios1);
                fS2     = (float)ServicioCalculos.FactorServicios2(lote.Servicios2, m.Servicios2);
                // Ubicación: uso = usoInmueble de la muestra (C→-0.111, resto→-0.0255).
                fUbic   = (float)ServicioCalculos.FactorUbicacion(
                              ParseI(m.Ubicacion), ParseI(lote.CodTipoUbicacionManzana),
                              areaM, areaLote, m.UsoInmueble);
                fSuelo  = 1f;
                fHidro  = 1f;
            }
            else
            {
                fArea   = (float)ServicioCalculos.FactorAreaRural(areaM, areaLote);
                fAreaAj = fArea;
                fFrente = (float)ServicioCalculos.FactorFrenteRural(frenteM, frenteLote);
                // Regularidad SÍ aplica a rural (legacy PostProceso.cs:4330-4337).
                fReg    = (float)ServicioCalculos.FactorRegularidad(areaM, areaLote, m.Regularidad, lote.Regularidad);
                fPend   = (float)ServicioCalculos.FactorPendiente(m.Pendiente, lote.Pendiente);
                fNivel  = 1f;
                fVia    = (float)ServicioCalculos.FactorTipoVia(ParseD(m.TipoVia), ParseD(lote.CodTipovia));
                fS1     = 1f;
                fS2     = (float)ServicioCalculos.FactorServicios2(lote.Servicios2, m.Servicios2);
                fUbic   = 1f;
                fSuelo  = (float)ServicioCalculos.FactorCapacidadUsoSuelo(
                              ClaseSueloANumero(lote.CodTipoUsoTierra), ClaseSueloANumero(m.CapacidadUsoSuelo));
                fHidro  = (float)ServicioCalculos.FactorHidrologia(
                              ParseD(lote.CodTipoHidrologia), ParseD(m.Hidrologia));
            }

            // El factor total usa el factor de área NO ajustado (fArea), igual que el
            // legacy (PostProceso.cs:4230 facArea = facUrbanoArea, y total en :4387).
            // fAreaAj (tope 1.2) es solo para mostrar en su columna, NO entra al total.
            float factorTotal = fArea * fFrente * fReg * fPend * fNivel * fVia * fS1 * fS2 * fUbic * fSuelo * fHidro;
            // Valor de investigación = valor unitario −20% (ValorUnitario20), igual al legacy
            // (ObtenerValorInvestigacion, PostProceso.cs:4524), redondeado a 2 como su grid.
            double valorInv   = Math.Round(m.ValorUnitario20, 2);
            double valorAj    = Math.Round(valorInv * factorTotal, 2);

            return new FilaMuestraValor
            {
                NuMuestra              = (int)m.NumeroMuestra,
                ValorInvestigacionLote = valorInv,
                FactorPorArea          = fArea,
                FactorPorAreaAjustado  = fAreaAj,
                FactorFrente           = fFrente,
                FactorRegularidad      = fReg,
                FactorPendiente        = fPend,
                FactorNivel            = fNivel,
                FactorTipoVia          = fVia,
                FactorServicios1       = fS1,
                FactorServicios2       = fS2,
                FactorUbicacion        = fUbic,
                FactorClaseSuelo       = fSuelo,
                FactorHidrologia       = fHidro,
                FactorAjusteTotal      = factorTotal,
                ValorAjustado          = valorAj,
                Incluir                = true,
                Justificacion          = "",
                // Datos físicos de la muestra (para el DataGrid Lote Tipo)
                // Zona = prov+cant+dist + (R si rural / U si urbano) + número de zona.
                // Ej: 6 + 10 + 01 + R + 17 = "61001R17".
                Concatenado            = $"{m.CodigoProvincia}{m.CodigoCanton}{m.CodigoDistrito}{(esUrbano ? "U" : "R")}{NumeroZona(m.CodZonah)}",
                TipoZona               = m.TipoZona,
                UsoInmueble            = m.UsoInmueble,
                AreaLote               = m.Area,
                FrenteLote             = m.Frente,
                RegLote                = m.Regularidad,
                PendienteLote          = m.Pendiente,
                NivelLote              = m.Nivel,
                ViaLote                = m.TipoVia,
                Servicios1Lote         = m.Servicios1,
                Servicios2Lote         = m.Servicios2,
                UbicacionLote          = m.Ubicacion,
                ClaseSueloLote         = m.CapacidadUsoSuelo,
                HidrologiaLote         = m.Hidrologia
            };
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
