using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using ArcGIS.Desktop.Mapping.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using ONT_Hacienda_Pro.Reportes;
using ONT_Hacienda_Pro.Utilidades;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.UI.ViewModels
{
    public partial class LoteTipoViewModel : ObservableObject
    {
        // ===============================================================
        //  COMBOS DE ZONA (cascada)
        // ===============================================================
        [ObservableProperty] private ObservableCollection<string> _provincias      = new();
        [ObservableProperty] private ObservableCollection<string> _cantones        = new();
        [ObservableProperty] private ObservableCollection<string> _distritos       = new();
        [ObservableProperty] private ObservableCollection<string> _zonasHomogeneas = new();

        [ObservableProperty] private string _provinciaSeleccionada;
        [ObservableProperty] private string _cantonSeleccionado;
        [ObservableProperty] private string _distritoSeleccionado;
        [ObservableProperty] private string _zonaHomogeneaSeleccionada;

        // Tipo de zona: Rural (true) o Urbano (false) — igual al original
        [ObservableProperty] private bool _esRuralLT = true;

        // ===============================================================
        //  ZONA DUAL URBANA (ej: "U14/U25")
        //  Cuando la ZH tiene "/", se descompone en dos sub-zonas y el usuario
        //  debe elegir una. tipoUrbano (1 o 2) viaja con la fila a Predios para
        //  filtrar por ID_ONT en Catastro.
        // ===============================================================
        [ObservableProperty] private bool   _esZonaDual;
        [ObservableProperty] private string _subZona1 = "";
        [ObservableProperty] private string _subZona2 = "";
        [ObservableProperty] private int    _indiceSubZona = -1;  // -1 ninguna, 0 SubZona1, 1 SubZona2

        // ===============================================================
        //  ZONAS AGREGADAS AL ANÁLISIS
        // ===============================================================
        [ObservableProperty] private ObservableCollection<ZonaLoteTipo> _zonasAgregadas = new();
        [ObservableProperty] private ZonaLoteTipo _zonaSeleccionadaEnLista;

        // ===============================================================
        //  DISTRIBUCIÓN — ÁREAS
        // ===============================================================
        [ObservableProperty] private ObservableCollection<DistribucionItem> _distribucionAreas = new();
        [ObservableProperty] private string _cantClasesArea  = "10";
        [ObservableProperty] private double _areaMin;
        [ObservableProperty] private double _areaMax;
        [ObservableProperty] private double _rangoArea;
        [ObservableProperty] private double _intervaloArea;
        [ObservableProperty] private double _promedioArea;
        [ObservableProperty] private double _desviacionArea;
        [ObservableProperty] private double _coefVarArea;
        [ObservableProperty] private string _areaLoteTipo    = "";
        [ObservableProperty] private int    _numIterArea     = 0;
        // Radio "Iteración #1/#2" (como rBtnIteracion1/2 del legacy): al Guardar decide en
        // qué bloque del reporte DF queda la distribución actual. Se sugiere según la
        // iteración calculada, pero el usuario lo puede cambiar.
        [ObservableProperty] private int    _iterGuardarArea = 1;

        // Filas seleccionadas en el DataGrid de Áreas — se setea desde code-behind
        public List<DistribucionItem> FilasSeleccionadasAreas { get; set; } = new();

        // ===============================================================
        //  DISTRIBUCIÓN — FRENTES
        // ===============================================================
        [ObservableProperty] private ObservableCollection<DistribucionItem> _distribucionFrente = new();
        [ObservableProperty] private string _cantClasesFrente = "10";
        [ObservableProperty] private double _frenteMin;
        [ObservableProperty] private double _frenteMax;
        [ObservableProperty] private double _rangoFrente;
        [ObservableProperty] private double _intervaloFrente;
        [ObservableProperty] private double _promedioFrente;
        [ObservableProperty] private double _desviacionFrente;
        [ObservableProperty] private double _coefVarFrente;
        [ObservableProperty] private string _frenteLoteTipo  = "";
        [ObservableProperty] private int    _numIterFrente   = 0;
        // Radio "Iteración #1/#2" de frentes (rBtnIteracion1F/2F del legacy). El DF solo
        // usa la #1 de frentes; la #2 solo guarda en la BD, igual que el legacy.
        [ObservableProperty] private int    _iterGuardarFrente = 1;

        // Filas seleccionadas en el DataGrid de Frentes — se setea desde code-behind
        public List<DistribucionItem> FilasSeleccionadasFrente { get; set; } = new();

        // ===============================================================
        //  ESTADO
        // ===============================================================
        [ObservableProperty] private string _mensajeEstado;
        [ObservableProperty] private bool   _estaOcupado;
        [ObservableProperty] private string _observaciones = "";

        // Datos brutos cargados desde Predios — se conservan para iteraciones
        private double[] _areasRaw     = Array.Empty<double>();
        private double[] _frentesRaw   = Array.Empty<double>();
        private double[] _areasActual  = Array.Empty<double>();
        private double[] _frentesActual = Array.Empty<double>();
        // Pares (Área, Frente) por predio: "Generar Frentes" toma los frentes de los
        // MISMOS predios cuya área quedó en la clase seleccionada (ver GenerarFrente).
        private List<(double Area, double Frente)> _paresPredios = new();

        // Snapshots por iteración para el reporte DF (Área/Frente).
        // _areaPI = áreas iter.1, _areaSI = áreas iter.2, _frentePI = frentes iter.1
        private SnapDistribucion _areaPI, _areaSI, _frentePI;

        // Captura de una iteración: la fila (arrays) + sus estadísticos.
        // AreaRow se usa en snapshots de área; FrenteRow en el de frente.
        private sealed class SnapDistribucion
        {
            public AreasLoteTipo   AreaRow;
            public FrentesLoteTipo FrenteRow;
            // Copia de las filas del grid (valor, rango, frecuencia) para el DF del legacy.
            public List<DistribucionItem> Filas;
            public double Max, Min, Rango, Intervalo;
            public int    Clases;
        }

        // ===============================================================
        //  CONSTRUCTOR
        // ===============================================================
        public LoteTipoViewModel()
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
        //  Limpia zonas, distribuciones, estadísticos y datos brutos de
        //  iteración. NO toca la lista de provincias (referencia).
        // ===============================================================
        public void Reiniciar()
        {
            ZonasAgregadas.Clear();
            ZonaSeleccionadaEnLista = null;
            DistribucionAreas.Clear();
            DistribucionFrente.Clear();

            ProvinciaSeleccionada = null;
            CantonSeleccionado = null;
            DistritoSeleccionado = null;
            ZonaHomogeneaSeleccionada = null;
            Cantones.Clear();
            Distritos.Clear();
            ZonasHomogeneas.Clear();

            EsRuralLT = true;
            EsZonaDual = false;
            SubZona1 = ""; SubZona2 = ""; IndiceSubZona = -1;

            CantClasesArea = "10"; AreaMin = 0; AreaMax = 0; RangoArea = 0; IntervaloArea = 0;
            PromedioArea = 0; DesviacionArea = 0; CoefVarArea = 0; AreaLoteTipo = ""; NumIterArea = 0; IterGuardarArea = 1;

            CantClasesFrente = "10"; FrenteMin = 0; FrenteMax = 0; RangoFrente = 0; IntervaloFrente = 0;
            PromedioFrente = 0; DesviacionFrente = 0; CoefVarFrente = 0; FrenteLoteTipo = ""; NumIterFrente = 0; IterGuardarFrente = 1;

            // Datos brutos y snapshots de iteración
            _areasRaw = Array.Empty<double>();
            _frentesRaw = Array.Empty<double>();
            _areasActual = Array.Empty<double>();
            _frentesActual = Array.Empty<double>();
            _paresPredios = new();
            _areaPI = null; _areaSI = null; _frentePI = null;

            Observaciones = "";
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
            _ = CargarDistritosAsync(codProv, value.Split('-')[0]);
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
            _ = CargarZonasAsync(codProv, codCant, value.Split('-')[0]);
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
            // Solo es "dual" cuando ambas sub-zonas son urbanas (U??/U??)
            // — replica la condición del legacy (PostProceso.cs:4941-4948).
            // Casos R/U, U/R, R/R o zonas simples NO disparan los sub-radios.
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

        // ===============================================================
        //  AGREGAR / QUITAR ZONA
        // ===============================================================
        [RelayCommand]
        private void AgregarZona()
        {
            if (string.IsNullOrEmpty(ProvinciaSeleccionada) ||
                string.IsNullOrEmpty(CantonSeleccionado)    ||
                string.IsNullOrEmpty(DistritoSeleccionado)  ||
                string.IsNullOrEmpty(ZonaHomogeneaSeleccionada))
            {
                MensajeEstado = "Seleccioná provincia, cantón, distrito y zona antes de agregar.";
                return;
            }

            if (EsZonaDual && IndiceSubZona < 0)
            {
                MensajeEstado = $"La zona es dual ({SubZona1}/{SubZona2}). Seleccioná {SubZona1} o {SubZona2} antes de agregar.";
                return;
            }

            // Normaliza los combos de la tabla Distritos nueva (acumulativos "601"/"60103")
            // a segmentos puros; así el concatenado y los códigos que se guardan en
            // ZonaLoteTipo cuadran con LOTESTIPO/Muestras. Idempotente para ONT.
            string codProv = UbicacionCodigo.Provincia(ProvinciaSeleccionada.Split('-')[0]);
            string codCant = UbicacionCodigo.Segmento(CantonSeleccionado.Split('-')[0]);
            string codDist = UbicacionCodigo.Segmento(DistritoSeleccionado.Split('-')[0]);
            string zona    = ZonaHomogeneaSeleccionada;
            string conc    = codProv + codCant + codDist;
            int    tipoUrb = EsZonaDual ? IndiceSubZona + 1 : 0;

            if (ZonasAgregadas.Any(z => z.Concatenado == conc &&
                                        z.CodZonaHomogenea == zona &&
                                        z.TipoUrbano == tipoUrb))
            {
                MensajeEstado = "Esa zona ya está en la lista.";
                return;
            }

            string sufijo = EsZonaDual ? $" ({(IndiceSubZona == 0 ? SubZona1 : SubZona2)})" : "";

            ZonasAgregadas.Add(new ZonaLoteTipo
            {
                CodProvincia     = codProv,
                CodCanton        = codCant,
                CodDistrito      = codDist,
                CodZonaHomogenea = zona,
                Concatenado      = conc,
                TipoUrbano       = tipoUrb,
                // Formato del grid igual al legacy btnAgregarZonas_Click (4888):
                // "{prov}{cant}-{dist}-{zona}" (ej. "610-01-R07"). El sufijo " (U14)"
                // solo aparece en dual U/U, para distinguir las filas por sub-zona.
                Descripcion      = $"{codProv}{codCant}-{codDist}-{zona}{sufijo}"
            });

            MensajeEstado = $"{ZonasAgregadas.Count} zona(s) en la lista.";
        }

        [RelayCommand]
        private void QuitarZona()
        {
            if (ZonaSeleccionadaEnLista == null) return;
            ZonasAgregadas.Remove(ZonaSeleccionadaEnLista);
            ZonaSeleccionadaEnLista = null;
        }

        // ===============================================================
        //  CONSULTAR — carga datos desde Predios (= "Consultar" en el original)
        // ===============================================================
        [RelayCommand]
        private async Task ObtenerDatosAsync()
        {
            if (ZonasAgregadas.Count == 0)
            {
                MensajeEstado = "Agregá al menos una zona antes de cargar datos.";
                return;
            }

            EstaOcupado = true;
            MensajeEstado = "Cargando datos desde Predios...";

            try
            {
                var gdb    = await AppDbContext.ObtenerConexionAsync();
                var predios = new List<string>();
                if (!string.IsNullOrEmpty(SesionApp.CapaPredios1)) predios.Add(SesionApp.CapaPredios1);
                if (!string.IsNullOrEmpty(SesionApp.CapaPredios2)) predios.Add(SesionApp.CapaPredios2);
                if (!string.IsNullOrEmpty(SesionApp.CapaPredios3)) predios.Add(SesionApp.CapaPredios3);
                if (predios.Count == 0) predios.Add("Predios");

                var repo        = new RepositorioLotesYPredios(gdb, predios);
                var repoCat     = new RepositorioCatalogos(gdb);
                string tipoZona = EsRuralLT ? "R" : "U";

                var todosPares = new List<(double Area, double Frente)>();

                foreach (var zona in ZonasAgregadas)
                {
                    // Selección por CAMPO CODIGO_ZONA_HOMEGENEA, igual que el legacy
                    // (ObtenerAreasPredios: pCodigoZona = prov+cant+"-"+dist+"-"+zona,
                    //  p.ej. "613-01-R03"). El umbral 5000 / ID_ONT / caso Length==10
                    //  los aplica ConstruirWherePredios, réplica fiel del legacy.
                    string codigoZonaField =
                        $"{zona.CodProvincia}{zona.CodCanton}-{zona.CodDistrito}-{zona.CodZonaHomogenea}";

                    // Una sola lectura por predio (Área + Frente juntos) para conservar
                    // la relación predio→frente que necesita "Generar Frentes".
                    var pares = await repo.ObtenerParesPrediosAsync(codigoZonaField, tipoZona, zona.TipoUrbano);

                    // Fallback ESPACIAL: si el campo CODIGO_ZONA_HOMEGENEA no está poblado
                    // en Predios (da 0), usar el polígono de la Zona Homogénea como filtro.
                    // No cambia ningún cálculo posterior: solo determina qué predios entran.
                    if (pares.Count == 0)
                    {
                        var geomZona = await repoCat.ObtenerGeometriaZonaHomogeneaAsync(
                            zona.CodProvincia, zona.CodCanton, zona.CodDistrito, zona.CodZonaHomogenea);
                        if (geomZona != null)
                            pares = await repo.ObtenerParesPrediosAsync(codigoZonaField, tipoZona, zona.TipoUrbano, geomZona);
                    }

                    todosPares.AddRange(pares);
                }

                // Mismos conjuntos que antes (áreas > 0 y frentes > 0, cada uno por su lado):
                // el histograma/iteraciones de áreas y la 1ª pasada de frentes no cambian.
                _paresPredios = todosPares;
                _areasRaw    = todosPares.Where(p => p.Area > 0).Select(p => p.Area).OrderBy(a => a).ToArray();
                _frentesRaw  = todosPares.Where(p => p.Frente > 0).Select(p => p.Frente).OrderBy(f => f).ToArray();
                _areasActual  = _areasRaw;
                _frentesActual = _frentesRaw;
                // Arranca en 1 como el legacy (numeroIteracion = 1): la primera pasada
                // ya es "Iteración 1"; al refinar con selección pasa a 2.
                NumIterArea   = 1;
                NumIterFrente = 1;
                IterGuardarArea = IterGuardarFrente = 1;
                _areaPI = _areaSI = _frentePI = null;

                // Mostrar la lista CRUDA en ambos grids al consultar, igual que el
                // legacy button2_Click (llena dgvLoteTipo y dgvLoteTipoFrentes con las
                // áreas/frentes completos). Rango/Frecuencia quedan en 0 hasta que el
                // usuario dé "Calcular Lote Tipo" (mismo patrón que GenerarFrente).
                DistribucionAreas.Clear();
                foreach (var a in _areasRaw)
                    DistribucionAreas.Add(new DistribucionItem { Valor = Math.Round(a, 2), Rango = 0, Frecuencia = 0 });
                DistribucionFrente.Clear();
                foreach (var f in _frentesRaw)
                    DistribucionFrente.Add(new DistribucionItem { Valor = Math.Round(f, 2), Rango = 0, Frecuencia = 0 });

                MensajeEstado = $"Cargados: {_areasRaw.Length} áreas, {_frentesRaw.Length} frentes.";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al cargar datos: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  AUTO-CARGA: si no hay datos y no hay zonas agregadas manualmente,
        //  popula ZonasAgregadas con todas las zonas del distrito y carga
        //  Predios. Le evita al usuario tener que Agregar zona a zona.
        // ===============================================================
        private async Task AsegurarDatosCargadosAsync(bool paraAreas)
        {
            bool yaHayDatos = paraAreas ? _areasRaw.Length > 0 : _frentesRaw.Length > 0;
            if (yaHayDatos) return;

            if (ZonasAgregadas.Count == 0)
            {
                if (string.IsNullOrEmpty(ProvinciaSeleccionada) ||
                    string.IsNullOrEmpty(CantonSeleccionado)    ||
                    string.IsNullOrEmpty(DistritoSeleccionado))
                {
                    MensajeEstado = "Seleccioná provincia, cantón y distrito.";
                    return;
                }
                if (ZonasHomogeneas.Count == 0)
                {
                    MensajeEstado = "El distrito no tiene zonas homogéneas para procesar.";
                    return;
                }

                // Normaliza combos de la tabla Distritos nueva a segmentos puros (ver arriba).
                string codProv = UbicacionCodigo.Provincia(ProvinciaSeleccionada.Split('-')[0]);
                string codCant = UbicacionCodigo.Segmento(CantonSeleccionado.Split('-')[0]);
                string codDist = UbicacionCodigo.Segmento(DistritoSeleccionado.Split('-')[0]);
                string conc    = codProv + codCant + codDist;

                foreach (var zona in ZonasHomogeneas)
                {
                    if (string.IsNullOrEmpty(zona)) continue;
                    ZonasAgregadas.Add(new ZonaLoteTipo
                    {
                        CodProvincia     = codProv,
                        CodCanton        = codCant,
                        CodDistrito      = codDist,
                        CodZonaHomogenea = zona,
                        Concatenado      = conc,
                        Descripcion      = $"{conc}/{zona}"
                    });
                }
            }

            await ObtenerDatosAsync();
        }

        // ===============================================================
        //  CALCULAR LOTE TIPO — ÁREAS
        //  Si hay filas seleccionadas en el DataGrid → filtra por ese rango
        //  Si no hay selección → recalcula con datos actuales
        //  (equivalente a btnCargarRangos_Click del legado)
        // ===============================================================
        [RelayCommand]
        private async Task CalcularLoteTipoAreaAsync()
        {
            await AsegurarDatosCargadosAsync(paraAreas: true);
            if (_areasRaw.Length == 0) return;

            // 2ª iteración: refina al rango de las filas de CLASE seleccionadas, igual que
            // el legacy (btnCargarRangos_Click con filasSeleccionadas > 1). Solo se toman
            // filas con Rango > 0: las filas de relleno (más allá de las K clases) tienen
            // Rango=0 y, si entraban al Min(), colapsaban el filtro a [0, max] → recalculaba
            // sobre TODAS las áreas en vez de acotar.
            var clasesSelArea = FilasSeleccionadasAreas.Where(f => f.Rango > 0).ToList();
            bool refinarArea = clasesSelArea.Count > 1;
            if (refinarArea)
            {
                double min = clasesSelArea.Min(f => f.Rango);
                double max = clasesSelArea.Max(f => f.Rango);
                // Acumulativo (igual al legacy): cada iteración refina el conjunto
                // ANTERIOR (_areasActual), no el raw completo.
                _areasActual = Estadisticas.FiltrarRango(_areasActual, min, max);
                NumIterArea++;
            }

            CalcularDistribucion(
                _areasActual,
                int.TryParse(CantClasesArea, out int cc) ? cc : 10,
                DistribucionAreas,
                out double aMin, out double aMax, out double rango,
                out double intervalo, out double prom, out double desv, out double cv);

            AreaMin = aMin; AreaMax = aMax; RangoArea = rango; IntervaloArea = intervalo;
            PromedioArea   = Math.Round(prom, 2);
            DesviacionArea = Math.Round(desv, 2);
            CoefVarArea    = Math.Round(cv * 100, 2);

            // El snapshot para el DF ya NO se toma aquí: se toma al "Guardar Iteración"
            // según el radio #1/#2, como el legacy. Solo se sugiere el radio.
            IterGuardarArea = NumIterArea >= 2 ? 2 : 1;

            MensajeEstado  = $"Áreas calculadas — Iteración {NumIterArea}. N={_areasActual.Length}";
        }

        // ===============================================================
        //  CALCULAR LOTE TIPO — FRENTES
        //  Equivalente a btnCalcularLoteTipoFrente_Click del legado
        // ===============================================================
        [RelayCommand]
        private async Task CalcularLoteTipoFrenteAsync()
        {
            await AsegurarDatosCargadosAsync(paraAreas: false);
            if (_frentesRaw.Length == 0) return;

            // Solo filas de CLASE reales (Rango > 0); ver nota en CalcularLoteTipoAreaAsync:
            // las filas de relleno (Rango=0) colapsaban el filtro a [0, max] → tomaba todo.
            var clasesSelFrente = FilasSeleccionadasFrente.Where(f => f.Rango > 0).ToList();
            bool refinarFrente = clasesSelFrente.Count > 1;
            if (refinarFrente)
            {
                double min = clasesSelFrente.Min(f => f.Rango);
                double max = clasesSelFrente.Max(f => f.Rango);
                // Acumulativo (igual al legacy): refina el conjunto ANTERIOR.
                _frentesActual = Estadisticas.FiltrarRango(_frentesActual, min, max);
                NumIterFrente++;
            }

            CalcularDistribucion(
                _frentesActual,
                int.TryParse(CantClasesFrente, out int cc) ? cc : 10,
                DistribucionFrente,
                out double fMin, out double fMax, out double rango,
                out double intervalo, out double prom, out double desv, out double cv);

            FrenteMin = fMin; FrenteMax = fMax; RangoFrente = rango; IntervaloFrente = intervalo;
            PromedioFrente   = Math.Round(prom, 2);
            DesviacionFrente = Math.Round(desv, 2);
            CoefVarFrente    = Math.Round(cv * 100, 2);

            // Snapshot del DF: se toma al "Guardar Iteración" con radio #1 (ver GuardarFrenteAsync).
            IterGuardarFrente = NumIterFrente >= 2 ? 2 : 1;

            MensajeEstado    = $"Frentes calculados — Iteración {NumIterFrente}. N={_frentesActual.Length}";
        }

        // ===============================================================
        //  GENERAR FRENTES — transfiere el análisis al panel de frentes
        //  Equivalente a btnObtenerFrentesAreas_Click del legado
        // ===============================================================
        [RelayCommand]
        private void GenerarFrente()
        {
            // CORRECCIÓN respecto al legacy (btnObtenerFrentesAreas_Click). El legacy tomaba
            // las POSICIONES de las filas seleccionadas en el grid de áreas y extraía los
            // frentes en esas mismas posiciones del grid de frentes. Pero áreas y frentes
            // venían de consultas separadas (cada una descartando sus ceros) y en distinto
            // orden: la fila i de áreas NO era el mismo predio que la fila i de frentes →
            // frentes de otros predios (en el Pro, con ambas listas ordenadas, siempre los
            // MÁS CHICOS de la zona). Ahora: frentes de los MISMOS predios cuya área cae en
            // la clase seleccionada. Sigue siendo en 2 pasos (luego "Calcular Lote Tipo Frente").
            if (_paresPredios.Count == 0 || _areasActual.Length == 0)
            {
                MensajeEstado = "No hay datos cargados. Usá 'Consultar' y 'Calcular Lote Tipo Área' primero.";
                return;
            }

            // Rango de áreas = conjunto vigente tras las iteraciones de área; si además hay
            // >1 filas de CLASE seleccionadas (Rango > 0), se acota a esos límites (mismo
            // criterio que la iteración de áreas).
            double min = _areasActual.Min();
            double max = _areasActual.Max();
            var clasesSel = (FilasSeleccionadasAreas ?? new List<DistribucionItem>())
                .Where(f => f.Rango > 0).ToList();
            if (clasesSel.Count > 1)
            {
                min = Math.Max(min, clasesSel.Min(f => f.Rango));
                max = Math.Min(max, clasesSel.Max(f => f.Rango));
            }

            var predios   = _paresPredios.Where(p => p.Area > 0 && p.Area >= min && p.Area <= max).ToList();
            var extraidos = predios.Where(p => p.Frente > 0).Select(p => p.Frente).OrderBy(f => f).ToList();
            int sinFrente = predios.Count - extraidos.Count;

            if (extraidos.Count == 0)
            {
                MensajeEstado = $"Ningún predio con área entre {min:N2} y {max:N2} tiene frente.";
                return;
            }

            // Dejar ese subconjunto como el conjunto de trabajo del grid de Frentes.
            _frentesActual = extraidos.ToArray();
            NumIterFrente = 1;
            IterGuardarFrente = 1;
            FilasSeleccionadasFrente = new List<DistribucionItem>();

            DistribucionFrente.Clear();
            foreach (var f in extraidos)
                DistribucionFrente.Add(new DistribucionItem { Valor = Math.Round(f, 2), Rango = 0, Frecuencia = 0 });

            MensajeEstado = $"Frentes de {extraidos.Count} predios con área entre {min:N2} y {max:N2}" +
                            (sinFrente > 0 ? $" ({sinFrente} sin frente, omitidos)" : "") +
                            ". Ahora dale 'Calcular Lote Tipo Frente'.";
        }

        // ===============================================================
        //  VER REPORTE COMPLETO — exporta los 2 Excel de Lote Tipo,
        //  para el tipoZona seleccionado (rural EsRuralLT / urbano):
        //    DF-...xlsx = Área/Frente (ReportAreaFrenteLT.rdlc del legacy)
        //    AE-...xlsx = Valores con factores (Report6/6U + subreportes Report7/8)
        //  Pide una carpeta, auto-nombra ambos archivos y los abre.
        //  Equivalente a btnReporteAreasLoteTipo_Click del legacy.
        // ===============================================================
        [RelayCommand]
        private async Task VerReporteCompletoAsync()
        {
            // El legacy solo arma el DF con las 2 iteraciones de área guardadas
            // (cantidadIteracionesAreas == 2); si no, el reporte salía vacío.
            if (_areaPI == null || _areaSI == null)
            {
                MensajeEstado = "Guardá la Iteración #1 y la Iteración #2 de áreas (radio + 'Guardar Iteración') antes de generar el reporte.";
                return;
            }
            if (ZonasAgregadas.Count == 0)
            {
                MensajeEstado = "No hay zonas en la lista.";
                return;
            }

            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Seleccioná la carpeta donde guardar los reportes (DF y AE)"
            };
            if (dialog.ShowDialog() != true) return;

            var z = ZonasAgregadas[0];
            string zonaEfectiva = z.TipoUrbano > 0
                ? z.CodZonaHomogenea.Split('/')[z.TipoUrbano - 1]
                : z.CodZonaHomogenea;
            string codigoDistrito = $"{z.CodProvincia}{z.CodCanton}{z.CodDistrito}";
            // Fecha ddMMyyyy al final del nombre, igual al legacy ObtenerFecha()
            // (PostProceso.cs:4845) para no sobrescribir al re-generar el mismo día.
            string fecha = DateTime.Now.ToString("ddMMyyyy", CultureInfo.InvariantCulture);
            string sufijo = $"{z.CodProvincia}{z.CodCanton}-{z.CodDistrito}-{(zonaEfectiva ?? "").Replace("/", "")}";
            string rutaDF = Path.Combine(dialog.FolderName, $"DF-{sufijo}_{fecha}.xlsx");
            string rutaAE = Path.Combine(dialog.FolderName, $"AE-{sufijo}_{fecha}.xlsx");

            EstaOcupado = true;
            MensajeEstado = "Generando reportes...";
            try
            {
                // Igual al legacy (btnReporteAreasLoteTipo_Click): SOLO el tipoZona
                // seleccionado, con las plantillas RDLC originales. (La versión con 2 hojas
                // y fórmulas vivas — GeneradorDF/GeneradorAE, GenerarAEDosHojasAsync,
                // RecomputarDFOtroTipoAsync — queda en el código sin usar, por si el
                // cliente la pide como mejora.)

                // ---- DF (Área/Frente) — ReportAreaFrenteLT.rdlc con los snapshots de iteración ----
                string codZonaDF = $"{z.CodProvincia}{z.CodCanton}-{z.CodDistrito}-{zonaEfectiva}";
                byte[] bytesDF = ServicioReportes.GenerarReporteDFLegacy(ConstruirDatosDF(codZonaDF));
                File.WriteAllBytes(rutaDF, bytesDF);

                // ---- AE (Valores con factores) — Report6/6U + Report7/8, datos desde la BD ----
                // 1 = urbano, 2 = rural (igual al legacy).
                byte[] bytesAE = await GenerarAELegacyAsync(z, codigoDistrito, EsRuralLT ? "2" : "1");

                var generados = new List<string> { rutaDF };
                if (bytesAE != null)
                {
                    File.WriteAllBytes(rutaAE, bytesAE);
                    generados.Add(rutaAE);
                    MensajeEstado = $"Reportes DF y AE guardados en: {dialog.FolderName}";
                }
                else
                {
                    MensajeEstado = "DF generado. El AE no se pudo generar: no hay Lote Tipo guardado para esta zona/tipo (usá 'Guardar Iteración' primero).";
                }

                foreach (var ruta in generados)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName        = ruta,
                        UseShellExecute = true
                    });
            }
            catch (Exception ex)
            {
                string msg = $"{ex.GetType().Name}: {ex.Message}";
                if (ex.InnerException != null) msg += $" | Inner: {ex.InnerException.Message}";
                MensajeEstado = $"Error: {msg}";
            }
            finally { EstaOcupado = false; }
        }

        // Arma el DTO del DF a partir de los snapshots de iteración capturados al calcular.
        private DatosAreaFrenteLT ConstruirDatosDF(string codZona)
        {
            if (_areaPI?.AreaRow != null)   { _areaPI.AreaRow.CodZona = codZona; _areaPI.AreaRow.AreaFinal = AreaLoteTipo ?? ""; }
            if (_areaSI?.AreaRow != null)   { _areaSI.AreaRow.CodZona = codZona; _areaSI.AreaRow.AreaFinal = AreaLoteTipo ?? ""; }
            if (_frentePI?.FrenteRow != null) { _frentePI.FrenteRow.CodZona = codZona; _frentePI.FrenteRow.FrenteFinal = FrenteLoteTipo ?? ""; }

            return new DatosAreaFrenteLT
            {
                CodZona       = codZona,
                AreaFinal     = AreaLoteTipo ?? "",
                FrenteFinal   = FrenteLoteTipo ?? "",
                Observaciones = Observaciones ?? "",
                AreaIter1     = _areaPI?.AreaRow,
                AreaIter2     = _areaSI?.AreaRow,
                FrenteIter1   = _frentePI?.FrenteRow,
                FilasArea1    = _areaPI?.Filas,
                FilasArea2    = _areaSI?.Filas,
                FilasFrente1  = _frentePI?.Filas,
                AreaMaxPI = _areaPI?.Max ?? 0,   AreaMinPI = _areaPI?.Min ?? 0,
                RangoAreaPI = _areaPI?.Rango ?? 0, CClasesAreaPI = _areaPI?.Clases ?? 0, IntervaloAPI = _areaPI?.Intervalo ?? 0,
                AreaMaxSI = _areaSI?.Max ?? 0,   AreaMinSI = _areaSI?.Min ?? 0,
                RangoAreaSI = _areaSI?.Rango ?? 0, CClasesAreaSI = _areaSI?.Clases ?? 0, IntervaloASI = _areaSI?.Intervalo ?? 0,
                FrenteMaxPI = _frentePI?.Max ?? 0, FrenteMinPI = _frentePI?.Min ?? 0,
                RangoFrentePI = _frentePI?.Rango ?? 0, CClasesFrentePI = _frentePI?.Clases ?? 0, IntervaloFrentePI = _frentePI?.Intervalo ?? 0
            };
        }

        // Recalcula el DF (iteración 1, pase completo) de un tipoZona desde Predios,
        // para llenar la hoja del tipo que el usuario NO calculó en pantalla. Selección
        // por campo CODIGO_ZONA_HOMEGENEA, igual que la carga normal.
        private async Task<DatosAreaFrenteLT> RecomputarDFOtroTipoAsync(
            ZonaLoteTipo z, string tipoZona, string zonaEfectiva, string codZonaDisplay)
        {
            var datos = new DatosAreaFrenteLT { CodZona = codZonaDisplay };
            if (string.IsNullOrWhiteSpace(zonaEfectiva)) return datos;

            var gdb = await AppDbContext.ObtenerConexionAsync();
            var predios = new List<string>();
            if (!string.IsNullOrEmpty(SesionApp.CapaPredios1)) predios.Add(SesionApp.CapaPredios1);
            if (!string.IsNullOrEmpty(SesionApp.CapaPredios2)) predios.Add(SesionApp.CapaPredios2);
            if (!string.IsNullOrEmpty(SesionApp.CapaPredios3)) predios.Add(SesionApp.CapaPredios3);
            if (predios.Count == 0) predios.Add("Predios");
            var repo = new RepositorioLotesYPredios(gdb, predios);

            string codigoZonaField = $"{z.CodProvincia}{z.CodCanton}-{z.CodDistrito}-{zonaEfectiva}";
            var listaAreas   = await repo.ObtenerAreasPrediosAsync(codigoZonaField, tipoZona, z.TipoUrbano);
            var listaFrentes = await repo.ObtenerFrentesPrediosAsync(codigoZonaField, tipoZona, z.TipoUrbano);

            // Fallback espacial si el campo CODIGO_ZONA_HOMEGENEA no está poblado (da 0).
            if (listaAreas.Count == 0 && listaFrentes.Count == 0)
            {
                var repoCat  = new RepositorioCatalogos(gdb);
                // La geometría se busca por el código COMPLETO de la zona (ej. "R17/U17",
                // que es el CODIGO_ZON de ZonasHomogeneas), no por la sub-zona.
                var geomZona = await repoCat.ObtenerGeometriaZonaHomogeneaAsync(
                    z.CodProvincia, z.CodCanton, z.CodDistrito, z.CodZonaHomogenea);
                if (geomZona != null)
                {
                    listaAreas   = await repo.ObtenerAreasPrediosPorGeometriaAsync(geomZona,  codigoZonaField, tipoZona, z.TipoUrbano);
                    listaFrentes = await repo.ObtenerFrentesPrediosPorGeometriaAsync(geomZona, codigoZonaField, tipoZona, z.TipoUrbano);
                }
            }

            var areas   = listaAreas.Where(a => a > 0).OrderBy(a => a).ToArray();
            var frentes = listaFrentes.Where(f => f > 0).OrderBy(f => f).ToArray();

            const int clases = 10;
            var da  = DistribuirDF(areas, clases);
            var dfr = DistribuirDF(frentes, clases);

            datos.AreaIter1   = new AreasLoteTipo   { CodZona = codZonaDisplay, Areas = da.valores,  Rangos = da.rangos,  Frecuencia = da.frecuencia };
            datos.AreaMaxPI   = da.max;  datos.AreaMinPI = da.min;  datos.RangoAreaPI = da.rango;  datos.CClasesAreaPI = clases;  datos.IntervaloAPI = da.intervalo;
            datos.FrenteIter1 = new FrentesLoteTipo { CodZona = codZonaDisplay, Frentes = dfr.valores, Rangos = dfr.rangos, Frecuencia = dfr.frecuencia };
            datos.FrenteMaxPI = dfr.max; datos.FrenteMinPI = dfr.min; datos.RangoFrentePI = dfr.rango; datos.CClasesFrentePI = clases; datos.IntervaloFrentePI = dfr.intervalo;

            return datos;
        }

        // Distribución (iteración 1) para el DF: mismos cálculos que CalcularDistribucion
        // pero devolviendo arrays (Areas/Frentes, Rangos como int, Frecuencia) + estadísticos.
        private static (double[] valores, int[] rangos, int[] frecuencia, double min, double max, double rango, double intervalo)
            DistribuirDF(double[] valores, int cantClases)
        {
            if (valores.Length == 0)
                return (Array.Empty<double>(), Array.Empty<int>(), Array.Empty<int>(), 0, 0, 0, 0);

            double min = valores.Min(), max = valores.Max();
            double rango = max - min;
            double intervalo = cantClases > 0 ? rango / cantClases : 0;
            int tamano = Math.Max(valores.Length, cantClases + 1);
            double[] rangosD = Estadisticas.CargarRangos(cantClases, intervalo, tamano, min, max);
            int[] freqs = Estadisticas.CalcularFrecuencia(valores, rangosD);
            int[] rangosInt = rangosD.Select(r => (int)Math.Round(r)).ToArray();
            return (valores, rangosInt, freqs, min, max, rango, intervalo);
        }

        // ===============================================================
        //  AE (Valores con factores) — DOS hojas (rural + urbana) en un solo
        //  libro OOXML con fórmulas vivas, réplica de AE-...R03U03.xlsx.
        //  Reemplaza el path RDLC (Report6/6U), que no puede emitir fórmulas.
        //  Devuelve null si NINGÚN tipo tiene Lote Tipo guardado.
        // ===============================================================
        private async Task<byte[]> GenerarAEDosHojasAsync(ZonaLoteTipo z, string codigoDistrito)
        {
            // El lote y las muestras se guardan con la zona COMPLETA (dual "R07/U07") en
            // Concatenado/cod_ZonaH; se consulta con esa dual y se separa rural/urbano por
            // el tipoZona + área. La hoja usa la sub-zona (R/U + núm) sólo para el nombre.
            var datos = new GeneradorAE.DatosAE
            {
                Rural  = await ConstruirBloqueAEAsync(z, codigoDistrito, "2", esUrbano: false),
                Urbano = await ConstruirBloqueAEAsync(z, codigoDistrito, "1", esUrbano: true)
            };

            if (!datos.Rural.Presente && !datos.Urbano.Presente) return null;
            return GeneradorAE.Generar(datos);
        }

        // Arma un BloqueAE (una hoja) desde la BD para un tipoZona ("2" rural / "1" urbano).
        // Si no hay Lote Tipo guardado, devuelve el bloque con Presente=false (hoja con solo
        // encabezados y fórmulas, sin datos). Porta ExportarReporteAE + obtenerMuestrasRuralUrbano.
        private async Task<GeneradorAE.BloqueAE> ConstruirBloqueAEAsync(
            ZonaLoteTipo z, string codigoDistrito, string codTipoZona, bool esUrbano)
        {
            // Zona COMPLETA (dual "R07/U07") para las consultas (lote + muestras, que se
            // guardan con la dual); sub-zona (R/U + núm) sólo para el nombre de la hoja.
            string zonaQuery = z.CodZonaHomogenea ?? "";
            string numZona   = new string(zonaQuery.Split('/')[0].Where(char.IsDigit).ToArray());
            string zonaDisplay = $"{z.CodProvincia}{z.CodCanton}-{z.CodDistrito}-{(esUrbano ? "U" : "R")}{numZona}";

            var bloque = new GeneradorAE.BloqueAE { EsUrbano = esUrbano, Zona = zonaDisplay, Presente = false };

            var datosAE = await CargarDatosAEAsync(z, codigoDistrito, codTipoZona);
            if (datosAE == null) return bloque;   // hoja vacía (solo encabezados)
            var (ltt, soloEnLT, _) = datosAE.Value;
            foreach (var m in soloEnLT)
                m.TipoZona = (m.TipoZona == "1") ? "U" : "R";

            // --- Encabezado (Lote Tipo) desde la primera fila de LotesTipoTotal ---
            var h = ltt[0];
            bloque.Presente      = true;
            bloque.Area          = h.Area;
            bloque.Frente        = h.Frente;
            bloque.Regularidad   = h.Regularidad;
            bloque.Pendiente     = h.Pendiente;
            bloque.Nivel         = h.Nivel;
            bloque.Via           = ParseCod(h.CodTipovia);
            bloque.Servicios1    = h.Servicios1;
            bloque.Servicios2    = h.Servicios2;
            bloque.ClaseSuelo    = ClaseSueloANumero(h.CodTipoUsoTierra);
            bloque.Hidrologia    = ParseCod(h.CodTipoHidrologia);
            bloque.Ubicacion     = ParseCod(h.CodTipoUbicacionManzana);
            bloque.Valor         = h.Valor;
            bloque.ValorAnterior = h.ValorAnterior;
            bloque.Observaciones = h.Observaciones ?? "";
            // "TIPO DE RESIDENCIAL"/"COMERCIO" = CodigoTipoConstruccion según prefijo
            // (Report6/6U: V*→residencial, C*/I*→comercio).
            string ctc = h.CodigoTipoConstruccion ?? "";
            bloque.Residencial = ctc.StartsWith("V", StringComparison.OrdinalIgnoreCase) ? ctc : "";
            bloque.Comercio    = (ctc.StartsWith("C", StringComparison.OrdinalIgnoreCase) ||
                                  ctc.StartsWith("I", StringComparison.OrdinalIgnoreCase)) ? ctc : "";

            // --- Filas de muestras (Report8/8U: TipoMuestra, NumeroMuestra, ... ValorUnitario20) ---
            foreach (var m in soloEnLT)
                bloque.Muestras.Add(new GeneradorAE.FilaAE
                {
                    TipoMuestra        = m.TipoMuestra ?? "",
                    IdOferta           = m.NumeroMuestra.ToString(CultureInfo.InvariantCulture),
                    TipoLote           = m.TipoZona,
                    UsoInmueble        = m.UsoInmueble ?? "",
                    Area               = m.Area,
                    Frente             = m.Frente,
                    Regularidad        = m.Regularidad,
                    Pendiente          = m.Pendiente,
                    Nivel              = m.Nivel,
                    Via                = ParseCod(m.TipoVia),
                    Servicios1         = m.Servicios1,
                    Servicios2         = m.Servicios2,
                    ClaseSuelo         = ClaseSueloANumero(m.CapacidadUsoSuelo),
                    Hidrologia         = ParseCod(m.Hidrologia),
                    Ubicacion          = ParseCod(m.Ubicacion),
                    ValorInvestigacion = m.ValorUnitario20
                });

            return bloque;
        }

        // Datos del AE desde la BD para un tipoZona ("2" rural / "1" urbano). Port fiel de
        // ExportarReporteAE del legacy (PostProceso.cs:2719). Devuelve null si no hay Lote
        // Tipo guardado. Las muestras salen filtradas a las que están en MuestrasLoteTipo.
        private async Task<(List<LotesTipoTotal> ltt, List<Muestra> muestras, List<MuestrasLoteTipo> muestrasLT)?>
            CargarDatosAEAsync(ZonaLoteTipo z, string codigoDistrito, string codTipoZona)
        {
            // Zona COMPLETA (dual "R07/U07"): lote y muestras se guardan con la dual.
            string zonaQuery = z.CodZonaHomogenea ?? "";
            if (string.IsNullOrWhiteSpace(zonaQuery)) return null;

            string concatenado = codigoDistrito + zonaQuery;
            var gdb    = await AppDbContext.ObtenerConexionAsync();
            var repoLP = new RepositorioLotesYPredios(gdb);
            var repoMu = new RepositorioMuestras(gdb);

            var ltt = await repoLP.ObtenerLotesTipoTotalAsync("", concatenado, codTipoZona);
            if (ltt == null || ltt.Count == 0) return null;

            var loteTipoUso = await repoLP.ObtenerTipoUsoOficinaAsync(codigoDistrito, zonaQuery);
            foreach (var c in ltt)
                if (loteTipoUso != null && c.CodTipoZona == "1")
                {
                    c.CodigoTipoUsoZona      = loteTipoUso.CodigoTipoUsoZona;
                    c.CodigoTipoConstruccion = loteTipoUso.CodigoTipoConstruccion;
                }

            var muestrasLT = (await repoLP.ObtenerMuestrasLoteTipoAsync(concatenado, codTipoZona))
                             .OrderBy(x => x.NuMuestra).ToList();
            var muestras = await repoMu.ObtenerMuestrasFinalAsync(
                z.CodProvincia, z.CodCanton, z.CodDistrito, zonaQuery);

            List<Muestra> filtradas;
            if (zonaQuery.Length == 3 && codTipoZona == "1")
            {
                // Zona urbana simple (ej. "U03"): el legacy toma las muestras con TipoZona "1".
                filtradas = muestras.Where(m => m.TipoZona == "1").ToList();
                foreach (var m in filtradas) m.TipoZona = "U";
            }
            else
            {
                // Separar rural/urbano por área (legacy obtenerMuestrasRuralUrbano).
                filtradas = FiltrarMuestrasRuralUrbano(codTipoZona, muestras);
            }

            // Conservar solo las muestras que están en MuestrasLoteTipo.
            var soloEnLT = filtradas
                .Where(m => muestrasLT.Any(mlt => mlt.NuMuestra == m.NumeroMuestra))
                .ToList();

            return (ltt, soloEnLT, muestrasLT);
        }

        // AE con la PLANTILLA DEL LEGACY (Report6/Report6U + subreportes Report7/Report8),
        // un solo tipoZona, igual que ReporteCalculoValorZonal/U. Devuelve null si no hay
        // Lote Tipo guardado para la zona/tipo.
        private async Task<byte[]> GenerarAELegacyAsync(ZonaLoteTipo z, string codigoDistrito, string codTipoZona)
        {
            var datosAE = await CargarDatosAEAsync(z, codigoDistrito, codTipoZona);
            if (datosAE == null) return null;
            var (ltt, muestras, muestrasLT) = datosAE.Value;

            // Igual al ctor del legacy: "INDICAR EL TIPO DE LOTE" ...
            foreach (var m in muestras)
                m.TipoZona = (m.TipoZona == "1") ? "U" : "R";

            // ... y MuestrasLoteTipo en el mismo orden que las muestras (Report7 y Report8
            // se leen fila a fila en paralelo).
            var muestrasLT2 = new List<MuestrasLoteTipo>();
            foreach (var m in muestras)
                muestrasLT2.AddRange(muestrasLT.Where(x => x.NuMuestra == (int)m.NumeroMuestra));

            return codTipoZona == "1"
                ? ServicioReportes.GenerarReporteValorZonalU(ltt, muestras, muestrasLT2)
                : ServicioReportes.GenerarReporteValorZonal(ltt, muestras, muestrasLT2);
        }

        // Snapshot de la distribución que está en pantalla (grid + estadísticos), igual a
        // lo que el legacy guardaba en btnGuardarIteración_Click / button4_Click.
        private SnapDistribucion CrearSnapArea() => new SnapDistribucion
        {
            AreaRow = new AreasLoteTipo
            {
                Areas      = DistribucionAreas.Select(d => d.Valor).ToArray(),
                Rangos     = DistribucionAreas.Select(d => (int)Math.Round(d.Rango)).ToArray(),
                Frecuencia = DistribucionAreas.Select(d => d.Frecuencia).ToArray()
            },
            Filas = CopiarFilas(DistribucionAreas),
            Max = AreaMax, Min = AreaMin, Rango = RangoArea, Intervalo = IntervaloArea,
            Clases = int.TryParse(CantClasesArea, out int c) ? c : 10
        };

        private SnapDistribucion CrearSnapFrente() => new SnapDistribucion
        {
            FrenteRow = new FrentesLoteTipo
            {
                Frentes    = DistribucionFrente.Select(d => d.Valor).ToArray(),
                Rangos     = DistribucionFrente.Select(d => (int)Math.Round(d.Rango)).ToArray(),
                Frecuencia = DistribucionFrente.Select(d => d.Frecuencia).ToArray()
            },
            Filas = CopiarFilas(DistribucionFrente),
            Max = FrenteMax, Min = FrenteMin, Rango = RangoFrente, Intervalo = IntervaloFrente,
            Clases = int.TryParse(CantClasesFrente, out int c) ? c : 10
        };

        private static List<DistribucionItem> CopiarFilas(IEnumerable<DistribucionItem> filas) =>
            filas.Select(d => new DistribucionItem { Valor = d.Valor, Rango = d.Rango, Frecuencia = d.Frecuencia }).ToList();

        // Códigos de dominio (via, clase de suelo, hidrología, ubicación) guardados como
        // string; el AE los usa como número en las fórmulas de factores.
        private static double ParseCod(string s) =>
            double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;

        // La clase/capacidad de uso de suelo se guarda en ROMANO (I..VIII); el AE la
        // necesita numérica para la fórmula de factor de suelo. Igual que el legacy.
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
                default:     return ParseCod(s);
            }
        }

        // si es "2": Rural (Area >= 5000); si es "1": Urbano (Area < 5000). Area==0 va en ambos.
        private static List<Muestra> FiltrarMuestrasRuralUrbano(string codTipoZona, List<Muestra> lista)
        {
            var nueva = new List<Muestra>();
            if (codTipoZona == "2") // rural
            {
                foreach (var m in lista)
                    if (m.Area >= 5000 || m.Area == 0.0) { m.TipoZona = "R"; nueva.Add(m); }
            }
            else // urbano
            {
                foreach (var m in lista)
                    if ((m.Area < 5000 && m.Area > 0) || m.Area == 0.0) { m.TipoZona = "U"; nueva.Add(m); }
            }
            return nueva.OrderBy(x => x.NumeroMuestra).ToList();
        }

        // ===============================================================
        //  GUARDAR ITERACIÓN — ÁREAS
        //  Réplica de btnGuardarIteración_Click (PostProceso.cs:5084):
        //  valida SOLO el Área Lote Tipo y persiste SOLO AREA_TIPO (upsert),
        //  sin exigir el frente. Además, como el legacy, toma el snapshot del
        //  reporte DF según el radio Iteración #1/#2 (IterGuardarArea).
        // ===============================================================
        [RelayCommand]
        private async Task GuardarAreaAsync()
        {
            if (ZonasAgregadas.Count == 0)
            {
                MensajeEstado = "No hay zonas en la lista.";
                return;
            }
            if (string.IsNullOrWhiteSpace(AreaLoteTipo) ||
                !double.TryParse(AreaLoteTipo, out double area))
            {
                MensajeEstado = "Debe indicar un área.";
                return;
            }

            EstaOcupado = true;
            try
            {
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioLotesYPredios(gdb);

                foreach (var zona in ZonasAgregadas)
                {
                    var ltt = ConstruirFilaLTT(zona);
                    ltt.Area = area;
                    await repo.AgregarAreaLoteTipoAsync(ltt);
                }

                // Igual al legacy: la distribución ACTUAL del grid queda como la iteración
                // del radio para el reporte DF (#1 → bloque PI, #2 → bloque SI).
                if (IterGuardarArea == 2) _areaSI = CrearSnapArea();
                else                      _areaPI = CrearSnapArea();

                MensajeEstado = $"Iteración #{IterGuardarArea} (Área) agregada satisfactoriamente — {ZonasAgregadas.Count} zona(s).";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al guardar el área: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  GUARDAR ITERACIÓN — FRENTES
        //  Réplica de button4_Click (PostProceso.cs:5246): valida SOLO el
        //  Frente Lote Tipo y persiste SOLO FRENTE (upsert), sin exigir el área.
        // ===============================================================
        [RelayCommand]
        private async Task GuardarFrenteAsync()
        {
            if (ZonasAgregadas.Count == 0)
            {
                MensajeEstado = "No hay zonas en la lista.";
                return;
            }
            if (string.IsNullOrWhiteSpace(FrenteLoteTipo) ||
                !double.TryParse(FrenteLoteTipo, out double frente))
            {
                MensajeEstado = "Debe indicar un frente.";
                return;
            }

            EstaOcupado = true;
            try
            {
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioLotesYPredios(gdb);

                foreach (var zona in ZonasAgregadas)
                {
                    var ltt = ConstruirFilaLTT(zona);
                    ltt.Frente = frente;
                    await repo.AgregarFrenteLoteTipoAsync(ltt);
                }

                // El DF solo usa la iteración #1 de frentes (legacy); la #2 solo guarda en la BD.
                if (IterGuardarFrente == 1) _frentePI = CrearSnapFrente();

                MensajeEstado = $"Iteración #{IterGuardarFrente} (Frente) agregada satisfactoriamente — {ZonasAgregadas.Count} zona(s).";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al guardar el frente: {ex.Message}";
            }
            finally { EstaOcupado = false; }
        }

        // Arma la fila LOTESTIPO_TOTAL (identidad) para una zona. El área o el frente
        // los setea cada comando por separado, igual que el legacy (que usaba
        // lttPrimerIteracion para área y lttPrimerIteracionFrentes para frente).
        private LotesTipoTotal ConstruirFilaLTT(ZonaLoteTipo zona)
        {
            // Mapeo del legacy: Rural="2", Urbano="1"
            string codTipoZona = EsRuralLT ? "2" : "1";

            // Para U/U: guardar con el código de sub-zona (ej "U14"), no la dual
            // completa ("U14/U25"). El legacy (PostProceso.cs:5177-5183) arma
            // `concatenado` con la sub-zona y el query U/U de Valor Zonal busca
            // dos filas separadas.
            string zonaEfectiva = zona.TipoUrbano > 0
                ? zona.CodZonaHomogenea.Split('/')[zona.TipoUrbano - 1]
                : zona.CodZonaHomogenea;

            string concatenadoLTT =
                $"{zona.CodProvincia}{zona.CodCanton}{zona.CodDistrito}{zonaEfectiva}";

            // Igual al legacy: NO se guardan estadísticas (Promedio/Desviación/CoefVar/
            // Límites/CantMuestras); solo identidad + Área/Frente.
            return new LotesTipoTotal
            {
                Concatenado      = concatenadoLTT,
                CodTipoZona      = codTipoZona,
                CodProvincia     = zona.CodProvincia,
                CodCanton        = zona.CodCanton,
                CodDistrito      = zona.CodDistrito,
                CodZonaHomogenea = zonaEfectiva,
                Observaciones    = Observaciones,
                Activa           = 1
            };
        }

        // ===============================================================
        //  MOTOR PRIVADO
        // ===============================================================
        private static void CalcularDistribucion(
            double[] valores, int cantClases,
            ObservableCollection<DistribucionItem> coleccion,
            out double min, out double max, out double rango,
            out double intervalo, out double prom, out double desv, out double cv)
        {
            min  = valores.Min();
            max  = valores.Max();
            rango     = max - min;
            intervalo = cantClases > 0 ? rango / cantClases : 0;
            prom      = Estadisticas.Promedio(valores);
            desv      = Estadisticas.DesviacionEstandar(valores);
            cv        = Estadisticas.CoeficienteVariacion(valores);

            int      tamano = Math.Max(valores.Length, cantClases + 1);
            double[] rangos = Estadisticas.CargarRangos(cantClases, intervalo, tamano, min, max);
            int[]    freqs  = Estadisticas.CalcularFrecuencia(valores, rangos);

            coleccion.Clear();
            int n = Math.Max(valores.Length, rangos.Length);
            for (int i = 0; i < n; i++)
            {
                coleccion.Add(new DistribucionItem
                {
                    Valor      = i < valores.Length ? Math.Round(valores[i], 2) : 0,
                    Rango      = i < rangos.Length  ? Math.Round(rangos[i], 2)  : 0,
                    Frecuencia = i < freqs.Length   ? freqs[i] : 0
                });
            }
        }
    }

    // DTO para la lista de zonas agregadas
    public class ZonaLoteTipo
    {
        public string CodProvincia     { get; set; }
        public string CodCanton        { get; set; }
        public string CodDistrito      { get; set; }
        public string CodZonaHomogenea { get; set; }
        public string Concatenado      { get; set; }
        public string Descripcion      { get; set; }  // formato: "codConc/zonaH"
        public int    TipoUrbano       { get; set; }  // 0 = no dual, 1 = primera sub-zona (ID_ONT='1'), 2 = segunda
    }
}
