using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping;
using ArcGIS.Desktop.Mapping.Events;
using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Objetos;
using ONT_Hacienda_Pro.Reportes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.UI.ViewModels
{
    public partial class MuestraViewModel : ObservableObject
    {
        // ===============================================================
        //  FILTROS SUPERIORES (Provincia / Cantón / Distrito / Zona)
        // ===============================================================
        [ObservableProperty] private ObservableCollection<string> _provincias = new();
        [ObservableProperty] private ObservableCollection<string> _cantones = new();
        [ObservableProperty] private ObservableCollection<string> _distritos = new();
        [ObservableProperty] private ObservableCollection<string> _zonasHomogeneas = new();

        [ObservableProperty] private string _provinciaSeleccionada;
        [ObservableProperty] private string _cantonSeleccionado;
        [ObservableProperty] private string _distritoSeleccionado;
        [ObservableProperty] private string _zonaHomogeneaSeleccionada;
        [ObservableProperty] private DateTime? _fechaFiltro = null;

        // ===============================================================
        //  LISTA DE MUESTRAS + NAVEGACIÓN
        // ===============================================================
        [ObservableProperty] private ObservableCollection<Muestra> _listaMuestras = new();
        [ObservableProperty] private int _indiceActual = -1;
        [ObservableProperty] private Muestra _muestraActual;
        [ObservableProperty] private string _textoNavegacion = "0 de 0";

        // Campos de búsqueda directa
        [ObservableProperty] private string _zonaHBusqueda;
        [ObservableProperty] private string _numeroMuestraBusqueda;
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NumeroMuestraReadOnly))]
        private bool _crearMuestra;
        [ObservableProperty] private bool _activarSeleccionMapa;
        [ObservableProperty] private string _irAMuestra;

        // El # de muestra solo es editable en modo "Crear Muestra" (nueva); al navegar
        // muestras existentes queda de solo lectura, igual que el legacy.
        public bool NumeroMuestraReadOnly => !CrearMuestra;

        // Habilita/deshabilita los checkboxes de servicios urbanos (Acera/Cordón).
        // En zona rural se deshabilitan, igual al legacy cmbTbTipoZona_SelectedIndexChanged.
        [ObservableProperty] private bool _serviciosUrbanosHabilitados = true;

        // Bloqueo por estado: si CondicionMuestra == "3" se deshabilita un conjunto de
        // campos físicos/valuación (Hidrología, Regularidad, Frente, Área, TipoZona,
        // UsoInmueble, TipoVía, Nivel, Ubicación, Pendiente). Igual al legacy
        // CargarDatosMuestra (PostProceso.cs:989-1015).
        [ObservableProperty] private bool _habilitadoPorCondicion = true;

        // ===============================================================
        //  CONSTRUCCIONES de la muestra actual
        // ===============================================================
        [ObservableProperty]
        private ObservableCollection<Construccion> _construcciones = new();

        // Nombres resueltos desde DISTRITOS según los códigos de la muestra actual
        [ObservableProperty] private string _nombreProvinciaActual = "";
        [ObservableProperty] private string _nombreCantonActual    = "";
        [ObservableProperty] private string _nombreDistritoActual  = "";

        // Dominios cargados desde la GDB — se usan en ComboBoxes del formulario
        [ObservableProperty] private Dictionary<string, string> _tiposZona         = new();
        [ObservableProperty] private Dictionary<string, string> _usoInmueble       = new();
        [ObservableProperty] private Dictionary<string, string> _tiposVia          = new();
        [ObservableProperty] private Dictionary<string, string> _tiposMuestra      = new();
        [ObservableProperty] private Dictionary<string, string> _condicionesMuestra = new();
        [ObservableProperty] private Dictionary<string, string> _naturalezas        = new();
        [ObservableProperty] private Dictionary<string, string> _usoTierra          = new();
        [ObservableProperty] private Dictionary<string, string> _ubicacionLote      = new();

        // Catálogos para los combos del grid de construcciones (Tipo / Estado), igual
        // que el legacy (PostProceso.cs:192-194 y 254-257): Tipo sale de las tipologías
        // constructivas y Estado del dominio ESTADOCONSTRUCCION.
        [ObservableProperty] private List<string> _tipologiasConstruccion = new();
        [ObservableProperty] private Dictionary<string, string> _estadosConstruccion = new();

        // ===============================================================
        //  ESTADO
        // ===============================================================
        [ObservableProperty] private string _mensajeEstado;
        [ObservableProperty] private bool _estaOcupado;

        // ===============================================================
        //  INICIALIZACIÓN
        // ===============================================================
        public MuestraViewModel()
        {
            Construcciones.CollectionChanged += OnConstruccionesCollectionChanged;
            ActiveMapViewChangedEvent.Subscribe(OnActiveMapViewChanged);
            if (MapView.Active != null)
                DispararCargaInicial();
        }

        private void OnActiveMapViewChanged(ActiveMapViewChangedEventArgs args)
        {
            if (args.IncomingView != null)
                DispararCargaInicial();
        }

        private void DispararCargaInicial()
        {
            _ = CargarProvinciasAsync();
            _ = CargarDominiosAsync();
        }

        // ===============================================================
        //  Reiniciar — deja la pestaña en blanco (sin muestra cargada ni
        //  ediciones). Se llama al reabrir el add-in. NO toca los dominios
        //  ni la lista de provincias (datos de referencia ya cargados).
        // ===============================================================
        public void Reiniciar()
        {
            ListaMuestras.Clear();
            Construcciones.Clear();
            MuestraActual = null;
            IndiceActual = -1;
            TextoNavegacion = "0 de 0";

            CrearMuestra = false;
            ActivarSeleccionMapa = false;

            FechaFiltro = null;
            ZonaHBusqueda = null;
            NumeroMuestraBusqueda = null;
            IrAMuestra = null;

            ProvinciaSeleccionada = null;
            CantonSeleccionado = null;
            DistritoSeleccionado = null;
            ZonaHomogeneaSeleccionada = null;
            Cantones.Clear();
            Distritos.Clear();
            ZonasHomogeneas.Clear();

            NombreProvinciaActual = "";
            NombreCantonActual = "";
            NombreDistritoActual = "";

            ServiciosUrbanosHabilitados = true;
            HabilitadoPorCondicion = true;
            MensajeEstado = "";
        }

        private async Task CargarDominiosAsync()
        {
            try
            {
                var gdb  = await AppDbContext.TryObtenerConexionAsync();
                if (gdb == null) return; // mapa todavía no listo — reintentará al próximo evento
                var repo = new RepositorioCatalogos(gdb);

                TiposZona          = await repo.ObtenerValoresDominioAsync("TIPOZONA_1");
                UsoInmueble        = await repo.ObtenerValoresDominioAsync("USOINMUEBLE");
                TiposVia           = await repo.ObtenerValoresDominioAsync("TIPO_VIA");
                TiposMuestra       = await repo.ObtenerValoresDominioAsync("TIPOMUESTRA");
                CondicionesMuestra = await repo.ObtenerValoresDominioAsync("EstadoMuestra");
                Naturalezas        = await repo.ObtenerValoresDominioAsync("Naturaleza");
                UsoTierra          = await repo.ObtenerValoresDominioAsync("USODELATIERRA");
                UbicacionLote      = await repo.ObtenerValoresDominioAsync("UBICACION_LOTE");

                // Catálogos del grid de construcciones (Tipo / Estado).
                EstadosConstruccion    = await repo.ObtenerValoresDominioAsync("ESTADOCONSTRUCCION");
                var repoConstr         = new RepositorioConstrucciones(gdb);
                TipologiasConstruccion = await repoConstr.ObtenerCodigosTipologiasAsync();
            }
            catch { }
        }

        // ===============================================================
        //  CARGA EN CASCADA (Provincia → Cantón → Distrito → Zona)
        // ===============================================================
        private async Task CargarProvinciasAsync()
        {
            try
            {
                var gdb = await AppDbContext.TryObtenerConexionAsync();
                if (gdb == null) return; // mapa todavía no listo
                var repo = new RepositorioCatalogos(gdb);
                var datos = await repo.ObtenerProvinciasAsync();

                Provincias.Clear();
                if (datos != null)
                    foreach (var kvp in datos)
                        Provincias.Add(kvp.Value);
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error cargando provincias: {ex.Message}";
            }
        }

        partial void OnProvinciaSeleccionadaChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            _ = CargarCantonesAsync(value.Split('-')[0]);
        }

        private async Task CargarCantonesAsync(string codProvincia)
        {
            try
            {
                Cantones.Clear();
                Distritos.Clear();
                ZonasHomogeneas.Clear();

                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var datos = await repo.ObtenerCantonesAsync(codProvincia);

                if (datos != null)
                    foreach (var kvp in datos)
                        Cantones.Add(kvp.Value);
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error cargando cantones: {ex.Message}";
            }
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
                Distritos.Clear();
                ZonasHomogeneas.Clear();

                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var datos = await repo.ObtenerDistritosAsync(codProv, codCant);

                if (datos != null)
                    foreach (var kvp in datos)
                        Distritos.Add(kvp.Value);
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error cargando distritos: {ex.Message}";
            }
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
                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var datos = await repo.ObtenerZonasHomogeneasAsync(codProv, codCant, codDist);

                if (datos != null)
                    foreach (var kvp in datos)
                    {
                        string valor = kvp.Value?.Trim();
                        if (!string.IsNullOrEmpty(valor))
                            ZonasHomogeneas.Add(valor);
                    }

                MensajeEstado = ZonasHomogeneas.Count == 0
                    ? $"Sin zonas para {codProv}-{codCant}-{codDist}"
                    : $"{ZonasHomogeneas.Count} zonas cargadas";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error cargando zonas: {ex.Message} | InnerEx: {ex.InnerException?.Message}";
            }
        }

        // ===============================================================
        //  CONSULTAR — carga las muestras del distrito/zona seleccionados
        // ===============================================================
        [RelayCommand]
        private async Task ConsultarAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";

            try
            {
                string codProv = string.IsNullOrEmpty(ProvinciaSeleccionada) ? null : ProvinciaSeleccionada.Split('-')[0];
                string codCant = string.IsNullOrEmpty(CantonSeleccionado)    ? null : CantonSeleccionado.Split('-')[0];
                string codDist = string.IsNullOrEmpty(DistritoSeleccionado)  ? null : DistritoSeleccionado.Split('-')[0];
                string codZona = string.IsNullOrEmpty(ZonaHomogeneaSeleccionada) ? null : ZonaHomogeneaSeleccionada;

                // Consulta estricta, igual al legacy (btnConsultar_Click:1084-1087):
                // exige provincia + cantón + distrito Y además la zona homogénea.
                // En el legacy el combo de zona es databound y siempre trae una
                // selección (línea 1087 la lee sin chequear null), por lo que el
                // filtro NUNCA corre sin una zona asignada. Acá, al no auto-seleccionar
                // la zona, hay que exigirla explícitamente para replicar ese comportamiento.
                if (codProv == null || codCant == null || codDist == null)
                {
                    MensajeEstado = "Seleccioná provincia, cantón y distrito para consultar.";
                    return;
                }
                if (codZona == null)
                {
                    MensajeEstado = "Seleccioná la zona homogénea para consultar.";
                    return;
                }

                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioMuestras(gdb);

                // Fuente según el rol, igual al legacy (btnConsultar_Click:1088):
                // r_poscampo revisa/corrige MuestrasCampo; el valuador trabaja sobre
                // MuestrasFinal. (El Guardar ya ramifica igual, líneas 376-377.)
                var muestras = SesionApp.EsUsuarioPoscampo
                    ? await repo.ObtenerMuestrasCampoAsync(codProv, codCant, codDist, codZona)
                    : await repo.ObtenerMuestrasFinalAsync(codProv, codCant, codDist, codZona);

                // Extraer nombres descriptivos de los combos seleccionados
                string nomProv = ExtraerNombre(ProvinciaSeleccionada);
                string nomCant = ExtraerNombre(CantonSeleccionado);
                string nomDist = ExtraerNombre(DistritoSeleccionado);

                ListaMuestras.Clear();
                if (muestras != null)
                    foreach (var m in muestras)
                    {
                        m.NombreProvincia = nomProv;
                        m.NombreCanton    = nomCant;
                        m.NombreDistrito  = nomDist;
                        ListaMuestras.Add(m);
                    }

                IndiceActual = ListaMuestras.Count > 0 ? 0 : -1;

                MensajeEstado = ListaMuestras.Count == 0
                    ? "No se encontraron muestras."
                    : $"{ListaMuestras.Count} muestra(s) cargada(s).";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error: {ex.Message}";
            }
            finally
            {
                EstaOcupado = false;
            }
        }

        // ===============================================================
        //  BUSCAR — por la Zona Homogénea seleccionada (combo superior) + número.
        //  Igual que el legacy btnBuscar_Click: la zona sale de cmbZonaHomogenea
        //  (SelectedValue), NO de una caja aparte. El usuario solo ingresa el #.
        // ===============================================================
        [RelayCommand]
        private async Task BuscarAsync()
        {
            if (string.IsNullOrEmpty(ZonaHomogeneaSeleccionada) || string.IsNullOrEmpty(NumeroMuestraBusqueda))
            {
                MensajeEstado = "Seleccioná la Zona Homogénea e ingresá el número de muestra.";
                return;
            }

            EstaOcupado = true;
            MensajeEstado = "";

            try
            {
                string codProv = ProvinciaSeleccionada?.Split('-')[0] ?? "";
                string codCant = CantonSeleccionado?.Split('-')[0] ?? "";
                string codDist = DistritoSeleccionado?.Split('-')[0] ?? "";
                // Normaliza los combos de la tabla Distritos nueva (acumulativos "601"/"60103")
                // al concatenado canónico prov(1)+cant(2)+dist(2) = 5 chars. Idempotente para ONT.
                string concatenado = UbicacionCodigo.Concatenado(codProv, codCant, codDist);

                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioMuestras(gdb);
                // Buscar SIEMPRE lee MuestrasCampo, igual que el legacy (btnBuscar_Click →
                // ObtenerMuestraCampo, para ambos roles). El punto se crea en Campo; Final
                // es solo el destino al guardar. (El ramal por rol vive en Consultar.)
                // La zona sale del combo superior (ZonaHomogeneaSeleccionada), igual que el
                // legacy. Se normaliza a mayúsculas porque así se persiste (CodZonah =
                // ToUpperInvariant en el Crear/Guardar); evita el no-match por minúsculas.
                var muestra = await repo.ObtenerMuestraEspecificaAsync(
                    concatenado, ZonaHomogeneaSeleccionada?.Trim().ToUpperInvariant(), NumeroMuestraBusqueda?.Trim(),
                    esFinal: false);

                if (muestra == null)
                {
                    MensajeEstado = "Muestra no encontrada.";
                    return;
                }

                // Si ya está en la lista, navegar; si no, reemplazar la lista
                int idx = -1;
                for (int i = 0; i < ListaMuestras.Count; i++)
                {
                    if (ListaMuestras[i].NumeroMuestra == muestra.NumeroMuestra)
                    {
                        idx = i;
                        break;
                    }
                }

                if (idx >= 0)
                {
                    IndiceActual = idx;
                }
                else
                {
                    ListaMuestras.Clear();
                    ListaMuestras.Add(muestra);
                    IndiceActual = 0;
                }
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error: {ex.Message}";
            }
            finally
            {
                EstaOcupado = false;
            }
        }

        // ===============================================================
        //  GUARDAR — actualiza la muestra actual en la geodatabase
        // ===============================================================
        [RelayCommand]
        private async Task GuardarAsync()
        {
            if (MuestraActual == null)
            {
                MensajeEstado = "No hay muestra seleccionada para guardar.";
                return;
            }

            EstaOcupado = true;
            MensajeEstado = "";

            try
            {
                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioMuestras(gdb);

                // Limpia los atributos que no aplican según el tipo de zona (urbano/rural),
                // igual que las ramas del legacy GuardarMuestra (PostProceso.cs:291-396).
                NeutralizarCamposPorZona(MuestraActual);

                if (CrearMuestra)
                {
                    // Muestra nueva de cero → 3 capas (Campo + Poscampo + Final), igual al
                    // legacy ActualizarMuestraFinal(nueva=true) ("se debe guardar en las 3 capas").
                    if (MuestraActual.NumeroMuestra <= 0)
                    {
                        MensajeEstado = "Ingresá un número de muestra válido antes de guardar.";
                        return;
                    }

                    bool okNueva = await repo.ProcesarActualizacionMuestraFinalAsync(MuestraActual, esNuevaMuestra: true);
                    if (okNueva)
                    {
                        await GuardarConstruccionesAsync();         // igual al legacy: guarda construcciones tras la muestra
                        ListaMuestras.Add(MuestraActual);
                        CrearMuestra = false;                       // sale del modo crear
                        IndiceActual = ListaMuestras.Count - 1;     // navega a la recién creada
                        MensajeEstado = "Muestra creada correctamente.";
                    }
                    else
                    {
                        MensajeEstado = $"No se pudo crear la muestra. {repo.UltimoError}";
                    }
                    return;
                }

                // Estado "3" (muestra sin datos / no utilizable): el legacy la persiste
                // como un ESQUELETO —solo identidad + metadatos—, limpiando los atributos
                // físicos y de valuación (PostProceso.cs:402-461). Replicamos construyendo
                // ese esqueleto en vez de persistir MuestraActual completa. No se muta el
                // objeto bindeado (como el legacy, que armaba una Muestra aparte).
                Muestra muestraAGuardar = MuestraActual.CondicionMuestra == "3"
                    ? ConstruirEsqueletoCondicion3(MuestraActual)
                    : MuestraActual;

                // Muestra existente → misma lógica que el legacy ActualizarMuestraFinal
                // (nuevaMuestra=false): si aún NO está en Final se inserta en Poscampo+Final
                // (primer guardado de una muestra que solo existía en Campo, p.ej. cargada
                // por Buscar); si ya está, se actualiza Final y, si es poscampo, también
                // Poscampo. Todo centralizado en el repo (usa los FC calificados de SesionApp).
                bool ok = await repo.ProcesarActualizacionMuestraFinalAsync(muestraAGuardar, esNuevaMuestra: false);
                if (ok) await GuardarConstruccionesAsync();   // igual al legacy: if (GuardarMuestra()) GuardarConstrucciones()

                MensajeEstado = ok
                    ? (string.IsNullOrEmpty(repo.UltimoError) ? "Muestra guardada correctamente."
                                                              : $"Muestra guardada en Final. Aviso: {repo.UltimoError}")
                    : $"No se pudo guardar la muestra. {repo.UltimoError}";
            }
            catch (UnauthorizedAccessException ex)
            {
                MensajeEstado = ex.Message;
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al guardar: {ex.Message}";
            }
            finally
            {
                EstaOcupado = false;
            }
        }

        // ===============================================================
        //  NAVEGACIÓN — ◀◀ ◀ ▶ ▶▶
        // ===============================================================
        partial void OnIndiceActualChanged(int value)
        {
            if (value >= 0 && value < ListaMuestras.Count)
            {
                MuestraActual = ListaMuestras[value];
                TextoNavegacion = $"{value + 1} de {ListaMuestras.Count}";
                ActualizarHabilitacionServicios();
                AplicarBloqueoPorCondicion();
                // legacy CargarDatosMuestra: al final recalcula Servicios 1/2 desde los checks.
                CalcularServicios1();
                CalcularServicios2();
                NotificarServicios();
                OnPropertyChanged(nameof(TipoZonaSeleccionado));
                OnPropertyChanged(nameof(CondicionMuestraSeleccionada));
                RefrescarOferta();
                RefrescarImagenes();
                _ = CargarNombresUbicacionAsync();
                _ = CargarConstruccionesAsync();
            }
            else
            {
                MuestraActual = null;
                NombreProvinciaActual = "";
                NombreCantonActual    = "";
                NombreDistritoActual  = "";
                TextoNavegacion = "0 de 0";
                Construcciones.Clear();
                ServiciosUrbanosHabilitados = true;
                NotificarServicios();
                OnPropertyChanged(nameof(TipoZonaSeleccionado));
            }
        }

        private async Task CargarNombresUbicacionAsync()
        {
            if (MuestraActual == null) return;
            try
            {
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioCatalogos(gdb);
                var (prov, cant, dist) = await repo.ObtenerNombresUbicacionAsync(
                    MuestraActual.CodigoProvincia,
                    MuestraActual.CodigoCanton,
                    MuestraActual.CodigoDistrito);

                NombreProvinciaActual = prov;
                NombreCantonActual    = cant;
                NombreDistritoActual  = dist;
            }
            catch { }
        }

        // Cuando el usuario escribe un número en "Ir a la muestra"
        partial void OnIrAMuestraChanged(string value)
        {
            if (string.IsNullOrEmpty(value) || !long.TryParse(value, out long num)) return;

            for (int i = 0; i < ListaMuestras.Count; i++)
            {
                if (ListaMuestras[i].NumeroMuestra == num)
                {
                    IndiceActual = i;
                    return;
                }
            }
            MensajeEstado = $"Muestra #{num} no está en la lista actual. Usá Buscar.";
        }

        // ===============================================================
        //  CREAR MUESTRA — checkbox "Crear Muestra"
        //  Réplica de chkMuestraNueva_CheckedChanged (PostProceso.cs:5720):
        //  al activar, pre-carga prov/cant/dist/zona desde los filtros de arriba y
        //  deja un formulario en blanco para una muestra nueva. El Guardar la inserta.
        // ===============================================================
        partial void OnCrearMuestraChanged(bool value)
        {
            if (value)
            {
                // Normaliza a segmentos puros: esta muestra NUEVA se insertará con estos
                // códigos en CODIGO_PROVINCIA/CANTON/DISTRITO, que deben ser segmentos
                // (no los acumulativos "601"/"60103" de la tabla Distritos nueva). ONT: idempotente.
                string codProv = string.IsNullOrEmpty(ProvinciaSeleccionada) ? null : UbicacionCodigo.Provincia(ProvinciaSeleccionada.Split('-')[0]);
                string codCant = string.IsNullOrEmpty(CantonSeleccionado)    ? null : UbicacionCodigo.Segmento(CantonSeleccionado.Split('-')[0]);
                string codDist = string.IsNullOrEmpty(DistritoSeleccionado)  ? null : UbicacionCodigo.Segmento(DistritoSeleccionado.Split('-')[0]);
                string codZona = ZonaHomogeneaSeleccionada;

                if (codProv == null || codCant == null || codDist == null || string.IsNullOrEmpty(codZona))
                {
                    MensajeEstado = "Seleccioná provincia, cantón, distrito y zona antes de crear una muestra.";
                    _crearMuestra = false;          // revertir sin re-disparar
                    OnPropertyChanged(nameof(CrearMuestra));
                    OnPropertyChanged(nameof(NumeroMuestraReadOnly));
                    return;
                }

                IndiceActual = -1;                  // desengancha de la lista (limpia MuestraActual)
                MuestraActual = new Muestra
                {
                    CodigoProvincia = codProv,
                    CodigoCanton    = codCant,
                    CodigoDistrito  = codDist,
                    CodZonah        = codZona.ToUpperInvariant(),
                    Anno            = DateTime.Now.Year.ToString()
                };
                NombreProvinciaActual = ExtraerNombre(ProvinciaSeleccionada);
                NombreCantonActual    = ExtraerNombre(CantonSeleccionado);
                NombreDistritoActual  = ExtraerNombre(DistritoSeleccionado);
                Construcciones.Clear();
                ActualizarHabilitacionServicios();
                AplicarBloqueoPorCondicion();
                NotificarServicios();
                OnPropertyChanged(nameof(TipoZonaSeleccionado));
                OnPropertyChanged(nameof(CondicionMuestraSeleccionada));
                RefrescarOferta();
                RefrescarImagenes();
                TextoNavegacion = "Nueva";
                MensajeEstado = "Modo nueva muestra: ingresá el # de muestra y los datos, luego Guardar.";
            }
            else
            {
                // Volver a la navegación de la lista
                IndiceActual = ListaMuestras.Count > 0 ? 0 : -1;
            }
        }

        // ===============================================================
        //  TIPO ZONA — ruteado por el VM para reaccionar en vivo al cambio,
        //  ya que Muestra no implementa INotifyPropertyChanged. Réplica de
        //  cmbTbTipoZona_SelectedIndexChanged (PostProceso.cs:5048): urbano →
        //  Servicios1=1 y habilita servicios urbanos; rural → Servicios1=-1 y los
        //  deshabilita.
        // ===============================================================
        public string TipoZonaSeleccionado
        {
            get => MuestraActual?.TipoZona;
            set
            {
                if (MuestraActual == null || MuestraActual.TipoZona == value) return;
                MuestraActual.TipoZona = value;
                ActualizarHabilitacionServicios();
                if (value == "1")      MuestraActual.Servicios1 = 1;   // urbano
                else if (value == "2") MuestraActual.Servicios1 = -1;  // rural
                NotificarServicios();
                OnPropertyChanged();
                OnPropertyChanged(nameof(MuestraActual));   // refresca los TextBox (Servicios1)
            }
        }

        // Solo actualiza el estado de habilitación según el tipo (sin tocar Servicios1);
        // se llama al cargar/crear una muestra. En rural se deshabilitan los urbanos.
        private void ActualizarHabilitacionServicios()
        {
            ServiciosUrbanosHabilitados = MuestraActual?.TipoZona != "2";
        }

        // ===============================================================
        //  ESTADO (CondicionMuestra) — ruteado por el VM para reaccionar en vivo
        //  al cambio del combo. Réplica de CargarDatosMuestra (989-1015): si == "3"
        //  se deshabilita el conjunto de campos y se limpian los servicios.
        // ===============================================================
        public string CondicionMuestraSeleccionada
        {
            get => MuestraActual?.CondicionMuestra;
            set
            {
                if (MuestraActual == null || MuestraActual.CondicionMuestra == value) return;
                MuestraActual.CondicionMuestra = value;
                AplicarBloqueoPorCondicion();
                NotificarServicios();
                OnPropertyChanged();
                OnPropertyChanged(nameof(MuestraActual));   // refresca Servicios1/2 si se limpiaron
            }
        }

        // Aplica el bloqueo por condición: HabilitadoPorCondicion = (Condicion != "3");
        // en "3" además limpia Servicios1/2 (legacy 1005-1006). Se llama al cargar,
        // crear y cambiar el estado.
        private void AplicarBloqueoPorCondicion()
        {
            bool cond3 = MuestraActual?.CondicionMuestra == "3";
            HabilitadoPorCondicion = !cond3;
            if (cond3 && MuestraActual != null)
            {
                MuestraActual.Servicios1 = 0;
                MuestraActual.Servicios2 = 0;
            }
        }

        // Limpia los atributos que no aplican según el tipo de zona antes de persistir,
        // igual que las ramas urbano/rural del legacy GuardarMuestra (PostProceso.cs:291-396),
        // que solo llenaban el subconjunto de campos de la zona (el resto quedaba en default
        // → null). La homologación confirma la exclusividad: Nivel es factor urbano; Hidrología
        // y Capacidad de Uso de Suelo son factores rurales.
        //   - Rural ("2"): no aplican Ubicación/Servicios1/Acera/Cordón/Nivel.
        //   - Urbano ("1"): no aplican Hidrología/CapacidadUsoSuelo.
        // Nota: el legacy en su rama de EDICIÓN sí conservaba Hidrología/UsoSuelo en urbano;
        // acá se limpian siempre por ser rural-exclusivos y no intervenir en el cálculo urbano.
        private static void NeutralizarCamposPorZona(Muestra m)
        {
            if (m == null) return;

            if (m.TipoZona == "2")          // rural
            {
                m.Ubicacion  = null;
                m.Servicios1 = -1;
                m.Acera      = -1;
                m.CordonCano = -1;
                m.Nivel      = 0;           // sentinel 0.0 → se persiste como null
            }
            else if (m.TipoZona == "1")     // urbano
            {
                m.Hidrologia        = null;
                m.CapacidadUsoSuelo = null;
            }
        }

        // Esqueleto para una muestra en estado "3" (sin datos / no utilizable). Réplica
        // exacta del legacy GuardarMuestra (PostProceso.cs:277-461): se arma una Muestra
        // nueva —todos los campos físicos/valuación quedan en su valor por defecto, o sea
        // se "limpian" al persistir— y solo se conservan identidad + metadatos. La Fecha
        // se conserva porque el legacy la asigna antes de la rama (línea 278). EdadConstruccion
        // se fuerza a -1 igual que el legacy (línea 421) → se persiste como null.
        private static Muestra ConstruirEsqueletoCondicion3(Muestra m) => new Muestra
        {
            CodigoProvincia  = m.CodigoProvincia,
            CodigoCanton     = m.CodigoCanton,
            CodigoDistrito   = m.CodigoDistrito,
            CodZonah         = m.CodZonah,
            NumeroMuestra    = m.NumeroMuestra,
            Anno             = m.Anno,
            Fecha            = m.Fecha,
            Observaciones    = m.Observaciones,
            Telefono         = m.Telefono,
            NumeroFinca      = m.NumeroFinca,
            Responsable      = m.Responsable,
            Imagen1          = m.Imagen1,
            Imagen2          = m.Imagen2,
            Imagen3          = m.Imagen3,
            TipoMuestra      = m.TipoMuestra,
            CondicionMuestra = m.CondicionMuestra,
            EdadConstruccion = -1,
        };

        [RelayCommand]
        private void Primero() => IndiceActual = ListaMuestras.Count > 0 ? 0 : -1;

        [RelayCommand]
        private void Anterior() { if (IndiceActual > 0) IndiceActual--; }

        [RelayCommand]
        private void Siguiente() { if (IndiceActual < ListaMuestras.Count - 1) IndiceActual++; }

        [RelayCommand]
        private void Ultimo() => IndiceActual = ListaMuestras.Count > 0 ? ListaMuestras.Count - 1 : -1;

        // ===============================================================
        //  SERVICIOS 1 / 2 — calculados desde los checks, igual al legacy
        //  CargarServicios1/CargarServicios2 (PostProceso.cs:711-800): cada check
        //  recalcula su casilla. Ruteado por el VM porque Muestra no es INPC.
        // ===============================================================
        public bool AceraMarcada
        {
            get => MuestraActual?.Acera == 1;
            set { if (MuestraActual == null) return; MuestraActual.Acera = value ? 1 : 0; CalcularServicios1(); NotificarServicios(); }
        }
        public bool CordonCanoMarcado
        {
            get => MuestraActual?.CordonCano == 1;
            set { if (MuestraActual == null) return; MuestraActual.CordonCano = value ? 1 : 0; CalcularServicios1(); NotificarServicios(); }
        }
        public bool ElectricidadMarcada
        {
            get => MuestraActual?.Electricidad == 1;
            set { if (MuestraActual == null) return; MuestraActual.Electricidad = value ? 1 : 0; CalcularServicios2(); NotificarServicios(); }
        }
        public bool AlumbradoMarcado
        {
            get => MuestraActual?.Alumbrado == 1;
            set { if (MuestraActual == null) return; MuestraActual.Alumbrado = value ? 1 : 0; CalcularServicios2(); NotificarServicios(); }
        }
        public bool TelefonoMarcado
        {
            get => MuestraActual?.TelefonoFinca == 1;
            set { if (MuestraActual == null) return; MuestraActual.TelefonoFinca = value ? 1 : 0; CalcularServicios2(); NotificarServicios(); }
        }
        public bool CaneriaMarcada
        {
            get => MuestraActual?.Caneria == 1;
            set { if (MuestraActual == null) return; MuestraActual.Caneria = value ? 1 : 0; CalcularServicios2(); NotificarServicios(); }
        }

        // Casillas de texto (editables a mano, como en el legacy). Vacío si no aplica (rural -1 / 0).
        public string Servicios1Texto
        {
            get => MuestraActual == null || MuestraActual.Servicios1 <= 0 ? "" : MuestraActual.Servicios1.ToString();
            set { if (MuestraActual == null) return; MuestraActual.Servicios1 = long.TryParse(value?.Trim(), out long v) ? v : 0; }
        }
        public string Servicios2Texto
        {
            get => MuestraActual == null || MuestraActual.Servicios2 <= 0 ? "" : MuestraActual.Servicios2.ToString();
            set { if (MuestraActual == null) return; MuestraActual.Servicios2 = int.TryParse(value?.Trim(), out int v) ? v : 0; }
        }

        // Acera + Cordón: 4 ambos, 3 solo acera, 2 solo cordón, 1 ninguno.
        private void CalcularServicios1()
        {
            if (MuestraActual == null) return;
            bool a = MuestraActual.Acera == 1, c = MuestraActual.CordonCano == 1;
            MuestraActual.Servicios1 = a && c ? 4 : a ? 3 : c ? 2 : 1;
        }

        // Alumbrado / Teléfono / Electricidad / Cañería → 1..16, misma tabla del legacy.
        private void CalcularServicios2()
        {
            if (MuestraActual == null) return;
            bool al = MuestraActual.Alumbrado == 1, te = MuestraActual.TelefonoFinca == 1,
                 el = MuestraActual.Electricidad == 1, ca = MuestraActual.Caneria == 1;
            MuestraActual.Servicios2 = (al, te, el, ca) switch
            {
                (false, false, false, false) => 1,
                (true,  false, false, false) => 2,
                (false, true,  false, false) => 3,
                (false, false, true,  false) => 4,
                (false, false, false, true ) => 5,
                (true,  true,  false, false) => 6,
                (true,  false, true,  false) => 7,
                (true,  false, false, true ) => 8,
                (false, true,  true,  false) => 9,
                (false, true,  false, true ) => 10,
                (false, false, true,  true ) => 11,
                (true,  true,  true,  false) => 12,
                (true,  true,  false, true ) => 13,
                (true,  false, true,  true ) => 14,
                (false, true,  true,  true ) => 15,
                _                            => 16,
            };
        }

        private void NotificarServicios()
        {
            OnPropertyChanged(nameof(AceraMarcada));
            OnPropertyChanged(nameof(CordonCanoMarcado));
            OnPropertyChanged(nameof(ElectricidadMarcada));
            OnPropertyChanged(nameof(AlumbradoMarcado));
            OnPropertyChanged(nameof(TelefonoMarcado));
            OnPropertyChanged(nameof(CaneriaMarcada));
            OnPropertyChanged(nameof(Servicios1Texto));
            OnPropertyChanged(nameof(Servicios2Texto));
        }

        // ===============================================================
        //  GENERAR REPORTE de la muestra actual — legacy btnGenerarReporte_Click
        //  (PostProceso.cs:1402) + form Reporte: Report15 con los valores en pantalla
        //  (sin necesidad de guardar), las 3 fotos y las construcciones de la BD.
        //  El legacy lo abría en un visor; acá se genera el PDF y se abre.
        // ===============================================================
        [RelayCommand]
        private async Task GenerarReporteMuestraAsync()
        {
            var m = MuestraActual;
            if (m == null) { MensajeEstado = "No hay muestra seleccionada."; return; }

            EstaOcupado = true;
            MensajeEstado = "Generando reporte...";
            try
            {
                // Mismos campos que copia el legacy. Provincia/Cantón/Distrito y Tipo de Vía
                // van con su NOMBRE (el legacy tomaba el .Text de los combos).
                var r = new Muestra
                {
                    CodigoProvincia      = NombreProvinciaActual,
                    CodigoCanton         = NombreCantonActual,
                    CodigoDistrito       = NombreDistritoActual,
                    Anno                 = m.Anno,
                    NumeroMuestra        = m.NumeroMuestra,
                    Fecha                = m.Fecha,
                    TipoZona             = m.TipoZona,
                    UsoInmueble          = m.UsoInmueble,
                    TipoVia              = m.TipoVia != null && TiposVia != null && TiposVia.TryGetValue(m.TipoVia, out var via) ? via : m.TipoVia,
                    Pendiente            = m.Pendiente,
                    Nivel                = m.Nivel,
                    TipoMuestra          = m.TipoMuestra,
                    Acera                = m.Acera == 1 ? 1 : 0,
                    CordonCano           = m.CordonCano == 1 ? 1 : 0,
                    Alumbrado            = m.Alumbrado == 1 ? 1 : 0,
                    TelefonoFinca        = m.TelefonoFinca == 1 ? 1 : 0,
                    Electricidad         = m.Electricidad == 1 ? 1 : 0,
                    Caneria              = m.Caneria == 1 ? 1 : 0,
                    Servicios1           = m.Servicios1 < 0 ? 0 : m.Servicios1,
                    Servicios2           = m.Servicios2 < 0 ? 0 : m.Servicios2,
                    Direccion            = m.Direccion,
                    Propietario          = m.Propietario,
                    NumeroFinca          = m.NumeroFinca,
                    NumeroPlano          = m.NumeroPlano,
                    NombreBarrio         = m.NombreBarrio,
                    Telefono             = m.Telefono,
                    PaginaWeb            = m.PaginaWeb,
                    Area                 = m.Area,
                    Frente               = m.Frente,
                    ValorPedido          = m.ValorPedido,
                    ValorPedidoDolares   = m.ValorPedidoDolares,
                    TipoCambio           = m.TipoCambio,
                    Negociacion          = m.Negociacion,
                    ValorNegociado       = m.ValorNegociado,
                    ValorTotalTerreno    = m.ValorTotalTerreno,
                    ValorUnitarioTerreno = m.ValorUnitarioTerreno,
                    Imagen1              = m.Imagen1,
                    Observaciones        = m.Observaciones,
                    Hidrologia           = m.Hidrologia,
                    Regularidad          = m.Regularidad,
                    Responsable          = m.Responsable,
                };
                // Form Reporte del legacy: la zona se muestra como "prov+cant-dist-zona".
                r.CodZonah = $"{r.CodigoProvincia}{r.CodigoCanton}-{r.CodigoDistrito}-{m.CodZonah}";

                // Fotos: Imagen1 sin los 2 últimos caracteres + "_N.jpg" (legacy); si Imagen1
                // está vacío (el legacy se caía) se arma {prov}{cant}{dist}M{n}.
                string img = m.Imagen1 ?? "";
                string nombreImagen = img.Length > 2
                    ? img.Substring(0, img.Length - 2)
                    : $"{m.CodigoProvincia}{m.CodigoCanton}{m.CodigoDistrito}M{m.NumeroMuestra}";
                string carpetaFotos = (SesionApp.CarpetaFotos ?? "").Trim();
                var rutas = new[] { 1, 2, 3 }.Select(n => $"{carpetaFotos}\\{nombreImagen}_{n}.jpg").ToArray();

                // Construcciones guardadas de la muestra (zona de la muestra).
                string codZona = $"{m.CodigoProvincia}{m.CodigoCanton}-{m.CodigoDistrito}-{m.CodZonah}";
                var gdb   = await AppDbContext.ObtenerConexionAsync();
                var repoC = new RepositorioConstrucciones(gdb);
                var construcciones = await repoC.ObtenerConstruccionesAsync(codZona, (int)m.NumeroMuestra);

                byte[] bytes = await Task.Run(() => ServicioReportes.GenerarReporteMuestraPdf(r, rutas, construcciones));
                string ruta = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                    $"Muestra_{m.CodigoProvincia}{m.CodigoCanton}{m.CodigoDistrito}M{m.NumeroMuestra}_{DateTime.Now:ddMMyyyy_HHmmss}.pdf");
                System.IO.File.WriteAllBytes(ruta, bytes);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = ruta, UseShellExecute = true });
                MensajeEstado = "Reporte generado.";
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null) msg += $" | {ex.InnerException.Message}";
                MensajeEstado = $"Surgió un problema al generar el reporte: {msg}";
            }
            finally { EstaOcupado = false; }
        }

        // Extrae el nombre de un valor de combo con formato "CODIGO-NOMBRE"
        private static string ExtraerNombre(string valorCombo)
        {
            if (string.IsNullOrEmpty(valorCombo)) return "";
            var idx = valorCombo.IndexOf('-');
            return idx >= 0 ? valorCombo.Substring(idx + 1).Trim() : valorCombo;
        }

        // ===============================================================
        //  SELECCIÓN EN EL MAPA
        //  Cuando el usuario activa el checkbox, suscribimos al evento
        //  MapSelectionChangedEvent de Pro SDK. Al desactivar, nos damos
        //  de baja para no procesar eventos innecesarios.
        // ===============================================================
        partial void OnActivarSeleccionMapaChanged(bool value)
        {
            if (value)
                MapSelectionChangedEvent.Subscribe(OnMapSelectionChangedAsync);
            else
                MapSelectionChangedEvent.Unsubscribe(OnMapSelectionChangedAsync);
        }

        private async void OnMapSelectionChangedAsync(MapSelectionChangedEventArgs args)
        {
            if (!ActivarSeleccionMapa) return;

            try
            {
                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioMuestras(gdb);

                // Usa la capa configurada en SesionApp; fallback a MuestrasFinal
                string nombreCapa = string.IsNullOrEmpty(SesionApp.CapaFinal)
                    ? "MuestrasFinal"
                    : SesionApp.CapaFinal;

                var muestras = await repo.ObtenerMuestrasSeleccionadasAsync(nombreCapa);

                if (muestras == null || muestras.Count == 0) return;

                ListaMuestras.Clear();
                foreach (var m in muestras)
                    ListaMuestras.Add(m);

                IndiceActual = 0;
                MensajeEstado = $"{muestras.Count} muestra(s) cargada(s) desde la selección del mapa.";
            }
            catch (Exception ex)
            {
                MensajeEstado = $"Error al cargar selección: {ex.Message}";
            }
        }

        // ===============================================================
        //  CONSTRUCCIONES de la muestra actual
        // ===============================================================
        private async Task CargarConstruccionesAsync()
        {
            try
            {
                Construcciones.Clear();
                if (MuestraActual == null) return;

                string codZona = $"{MuestraActual.CodigoProvincia}" +
                                 $"{MuestraActual.CodigoCanton}-" +
                                 $"{MuestraActual.CodigoDistrito}-" +
                                 $"{MuestraActual.CodZonah}";

                var gdb = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioConstrucciones(gdb);
                var lista = await repo.ObtenerConstruccionesAsync(
                    codZona, (int)MuestraActual.NumeroMuestra);

                if (lista != null)
                    foreach (var c in lista)
                        Construcciones.Add(c);
            }
            catch { /* sin construcciones para esta muestra */ }
        }

        // ===============================================================
        //  Disparo del recálculo: igual al legacy (comboGridView_SelectedIndexChanged),
        //  la fila se recalcula EN EL MOMENTO en que cambia un campo de entrada
        //  (Tipo/Estado/Edad/Área) — no al salir de la celda. Los combos del grid
        //  usan UpdateSourceTrigger=PropertyChanged, así que elegir un Tipo ya
        //  llena Valor Tipología y Vida Útil. Solo se escuchan las filas que están
        //  en la colección: las que se cargan de la GDB llegan con sus valores ya
        //  armados (se suscriben al agregarse), así que cargar no recalcula nada.
        // ===============================================================
        private readonly HashSet<Construccion> _construccionesEscuchadas = new();

        private static readonly HashSet<string> CamposEntradaConstruccion = new()
        {
            nameof(Construccion.TipoConstruccion),
            nameof(Construccion.EstadoConstruccion),
            nameof(Construccion.Edad),
            nameof(Construccion.AreaConstruccion)
        };

        private void OnConstruccionesCollectionChanged(object sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            // Clear() llega como Reset sin OldItems → se desuscriben todas las conocidas.
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
            {
                foreach (var c in _construccionesEscuchadas)
                    c.PropertyChanged -= OnConstruccionPropertyChanged;
                _construccionesEscuchadas.Clear();
            }

            if (e.OldItems != null)
                foreach (Construccion c in e.OldItems)
                    if (_construccionesEscuchadas.Remove(c))
                        c.PropertyChanged -= OnConstruccionPropertyChanged;

            if (e.NewItems != null)
                foreach (Construccion c in e.NewItems)
                    if (_construccionesEscuchadas.Add(c))
                        c.PropertyChanged += OnConstruccionPropertyChanged;

            // Al borrar una fila cambia la suma → recalcular el terreno (legacy suma todas las filas).
            if (e.OldItems != null && MuestraActual != null)
                RecalcularValorTotalTerreno();
        }

        private async void OnConstruccionPropertyChanged(object sender,
            System.ComponentModel.PropertyChangedEventArgs e)
        {
            // Solo campos de entrada: las columnas calculadas las setea el propio
            // recálculo y no deben volver a dispararlo.
            if (sender is Construccion c && CamposEntradaConstruccion.Contains(e.PropertyName))
                await RecalcularConstruccionAsync(c);
        }

        // ===============================================================
        //  CÁLCULOS EN VIVO del grid de construcciones. Réplica de
        //  comboGridView_SelectedIndexChanged + EditingControlShowing del legacy.
        //  Tipo → Valor Tipología + Vida Útil (TipologiasConstructivas);
        //  Área, Edad y Estado son manuales; el resto son cálculos.
        // ===============================================================
        public async Task RecalcularConstruccionAsync(Construccion c)
        {
            if (c == null) return;
            try
            {
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioConstrucciones(gdb);

                // Tipo → ValorTipología + VidaÚtil (legacy 1595-1601)
                if (!string.IsNullOrWhiteSpace(c.TipoConstruccion))
                {
                    var tc = await repo.ObtenerTipoConstruccionAsync(c.TipoConstruccion.Trim());
                    if (tc != null)
                    {
                        c.ValorTipologia = tc.Valor;
                        c.VidaUtil       = tc.EdadUtil.ToString();
                    }
                    else
                    {
                        MostrarErrorConstruccion(
                            $"No se encontró la tipología \"{c.TipoConstruccion}\" en la tabla TipologiasConstructivas.");
                    }
                }

                // Estado → DeprecEstado (legacy 1605-1607)
                if (!string.IsNullOrWhiteSpace(c.EstadoConstruccion))
                    c.DeprecEstado = await repo.ObtenerValorDepreciacionEstadoAsync(c.EstadoConstruccion.Trim());

                // Edad + VidaÚtil → DeprecEdad (legacy 1581)
                if (c.Edad > 0 && int.TryParse(c.VidaUtil, out int vida) && vida != 0)
                    c.DeprecEdad = CalcularDepreciacionEdad((int)c.Edad, vida);

                // FactorFinal = DeprecEdad × DeprecEstado (legacy 1613-1615)
                c.FactorFinal = Math.Round(c.DeprecEdad * c.DeprecEstado, 4);

                // ValorConstrucción = Área × ValorTipología × FactorFinal (legacy 1624-1628)
                c.ValorConstruccion = c.AreaConstruccion * c.ValorTipologia * c.FactorFinal;

                // ValorTotalTerreno = ValorNegociado − Σ ValorConstrucción (legacy 1637-1644)
                RecalcularValorTotalTerreno();
            }
            catch (Exception ex)
            {
                MostrarErrorConstruccion($"Error recalculando la construcción: {ex.Message}");
            }
        }

        // Error visible (antes solo quedaba en la barra de estado y pasaba desapercibido).
        // Igual al legacy, que mostraba un MessageBox de "Excepción controlada".
        private void MostrarErrorConstruccion(string mensaje)
        {
            MensajeEstado = mensaje;
            ArcGIS.Desktop.Framework.Dialogs.MessageBox.Show(mensaje, "Construcciones",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }

        // round(1 − ((edad/vida + edad²/vida²) / 2), 4) — igual al legacy CalcularDepreciacionEdad (1729)
        private static double CalcularDepreciacionEdad(int edad, int vida)
        {
            if (vida == 0) return 0;
            double e = edad, v = vida;
            double r1 = e / v;
            double r2 = (e * e) / (v * v);
            double r3 = (r1 + r2) / 2.0;
            return Math.Round(1 - r3, 4);
        }

        private void RecalcularValorTotalTerreno()
        {
            if (MuestraActual == null) return;
            double suma = Construcciones.Sum(x => x.ValorConstruccion);
            MuestraActual.ValorTotalTerreno = MuestraActual.ValorNegociado - suma;
            RecalcularValorUnitario();   // encadenado: cambio de ValorTotalTerreno → ValorUnitario (legacy #3)
            RefrescarOferta();
        }

        // ===============================================================
        //  CÁLCULOS DE OFERTA (valores) — réplica del legacy:
        //    #1 CalcularValorPedidoDolares (1705)
        //    #2 CalcularValorNegociado     (1668)
        //    #3 txtTbValorTotalTerrenoO_TextChanged (1753)
        //  Los campos "driver" están ruteados por el VM (más abajo) y disparan
        //  estos métodos al perder foco (equivalente al Enter del legacy).
        // ===============================================================

        // #1: ValorPedido = ValorPedidoDolares × TipoCambio
        private void CalcularValorPedidoDolares()
        {
            if (MuestraActual == null) return;
            if (MuestraActual.ValorPedidoDolares != 0 && MuestraActual.TipoCambio != 0)
                MuestraActual.ValorPedido = MuestraActual.ValorPedidoDolares * MuestraActual.TipoCambio;
        }

        // #2: resta=100-(Comerc+Negoc); ValorNegociado=ValorPedido×resta/100;
        //     ValorTotalTerreno=ValorNegociado (base); luego ValorUnitario.
        private void CalcularValorNegociado()
        {
            if (MuestraActual == null) return;
            double resta = 100 - (MuestraActual.Comercializacion + MuestraActual.Negociacion);
            double vn = MuestraActual.ValorPedido * (resta / 100.0);
            MuestraActual.ValorNegociado    = vn;
            MuestraActual.ValorTotalTerreno = vn;   // línea base; las construcciones lo ajustan después
            RecalcularValorUnitario();
        }

        // #3: ValorUnitarioTerreno = round(ValorTotalTerreno / Area, 4); ValorUnitario20 = ×0.8
        private void RecalcularValorUnitario()
        {
            if (MuestraActual == null || MuestraActual.Area == 0) return;
            double vu = Math.Round(MuestraActual.ValorTotalTerreno / MuestraActual.Area, 4);
            MuestraActual.ValorUnitarioTerreno = vu;
            MuestraActual.ValorUnitario20      = vu * 0.8;
        }

        // Refresca los campos de Oferta (los NO ruteados vía MuestraActual, y los ruteados).
        private void RefrescarOferta()
        {
            OnPropertyChanged(nameof(MuestraActual));
            OnPropertyChanged(nameof(ValorPedidoDolaresEditable));
            OnPropertyChanged(nameof(TipoCambioEditable));
            OnPropertyChanged(nameof(ValorPedidoEditable));
            OnPropertyChanged(nameof(NegociacionEditable));
            OnPropertyChanged(nameof(ComercializacionEditable));
            OnPropertyChanged(nameof(AreaEditable));
            OnPropertyChanged(nameof(ValorTotalTerrenoEditable));
            // Campos CALCULADOS (resultado de los métodos anteriores): como Muestra no es
            // INotifyPropertyChanged, hay que notificar explícitamente para que se repinten.
            // Sin esto, Valor Negociado / Valor Unitario Terreno / -20% quedaban con el
            // valor viejo aunque el cálculo ya los hubiera actualizado en MuestraActual.
            OnPropertyChanged(nameof(ValorNegociadoEditable));
            OnPropertyChanged(nameof(ValorUnitarioTerrenoEditable));
            OnPropertyChanged(nameof(ValorUnitario20Editable));
        }

        // ---- Campos de resultado (calculados). Se muestran y, si el usuario los edita a
        // mano, se escriben en MuestraActual (como el legacy, que permitía sobrescribirlos). ----
        public double ValorNegociadoEditable
        {
            get => MuestraActual?.ValorNegociado ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorNegociado = value; }
        }
        public double ValorUnitarioTerrenoEditable
        {
            get => MuestraActual?.ValorUnitarioTerreno ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorUnitarioTerreno = value; }
        }
        public double ValorUnitario20Editable
        {
            get => MuestraActual?.ValorUnitario20 ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorUnitario20 = value; }
        }

        // ---- Propiedades "driver" ruteadas por el VM (Muestra no es INPC) ----
        // Al perder foco disparan el flujo de cálculo correspondiente, igual al legacy.
        public double ValorPedidoDolaresEditable
        {
            get => MuestraActual?.ValorPedidoDolares ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorPedidoDolares = value; CalcularValorPedidoDolares(); CalcularValorNegociado(); RefrescarOferta(); }
        }
        public double TipoCambioEditable
        {
            get => MuestraActual?.TipoCambio ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.TipoCambio = value; CalcularValorPedidoDolares(); CalcularValorNegociado(); RefrescarOferta(); }
        }
        public double ValorPedidoEditable
        {
            get => MuestraActual?.ValorPedido ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorPedido = value; CalcularValorNegociado(); RefrescarOferta(); }
        }
        public int NegociacionEditable
        {
            get => MuestraActual?.Negociacion ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.Negociacion = value; CalcularValorNegociado(); RefrescarOferta(); }
        }
        public int ComercializacionEditable
        {
            get => MuestraActual?.Comercializacion ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.Comercializacion = value; CalcularValorNegociado(); RefrescarOferta(); }
        }
        public double AreaEditable
        {
            get => MuestraActual?.Area ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.Area = value; RecalcularValorUnitario(); RefrescarOferta(); }
        }
        public double ValorTotalTerrenoEditable
        {
            get => MuestraActual?.ValorTotalTerreno ?? 0;
            set { if (MuestraActual == null) return; MuestraActual.ValorTotalTerreno = value; RecalcularValorUnitario(); RefrescarOferta(); }
        }

        // ===============================================================
        //  GUARDAR CONSTRUCCIONES — borra-todo-y-reinserta, igual al legacy
        //  GuardarConstrucciones (PostProceso.cs:552). Se llama desde GuardarAsync
        //  después de guardar la muestra.
        // ===============================================================
        private async Task GuardarConstruccionesAsync()
        {
            if (MuestraActual == null) return;

            string codigoZona = $"{MuestraActual.CodigoProvincia}{MuestraActual.CodigoCanton}-" +
                                $"{MuestraActual.CodigoDistrito}-{MuestraActual.CodZonah}";
            int numeroMuestra = (int)MuestraActual.NumeroMuestra;

            // CondicionMuestra índice 2 del combo (posicional, igual al legacy SelectedIndex==2)
            // = "sin construcción" → todos los campos de construcción en -1/null.
            bool sinConstruccion = CondicionesMuestra != null && CondicionesMuestra.Count > 2 &&
                                   MuestraActual.CondicionMuestra == CondicionesMuestra.ElementAt(2).Key;

            var lista = new List<Construccion>();
            foreach (var fila in Construcciones)
            {
                var c = new Construccion
                {
                    CodigoZona     = codigoZona,
                    NumeroMuestra  = numeroMuestra,
                    ValorTipologia = fila.ValorTipologia,
                    VidaUtil       = fila.VidaUtil,
                    DeprecEdad     = fila.DeprecEdad,
                    DeprecEstado   = fila.DeprecEstado,
                    FactorFinal    = fila.FactorFinal
                };

                if (sinConstruccion)
                {
                    c.TipoConstruccion   = null;
                    c.AreaConstruccion   = -1;
                    c.Edad               = -1;
                    c.EstadoConstruccion = null;
                    c.ValorConstruccion  = -1;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(fila.TipoConstruccion)) continue;  // salta filas vacías
                    c.TipoConstruccion   = fila.TipoConstruccion;
                    c.AreaConstruccion   = fila.AreaConstruccion;
                    c.Edad               = fila.Edad;
                    c.EstadoConstruccion = fila.EstadoConstruccion;
                    c.ValorConstruccion  = fila.ValorConstruccion;
                }
                lista.Add(c);
            }

            var gdb  = await AppDbContext.ObtenerConexionAsync();
            var repo = new RepositorioConstrucciones(gdb);
            await repo.EliminarConstruccionesAsync(codigoZona, numeroMuestra);
            await repo.InsertarConstruccionesAsync(lista);
        }

        // ===============================================================
        //  FOTOS — rutas de las 3 imágenes de la muestra actual. Réplica del
        //  legacy CargarFotos (PostProceso.cs:1038): la ruta se ARMA como
        //  {CarpetaFotos}\{prov}{cant}{dist}M{muestra}_N.jpg (no se usa el campo
        //  Imagen); si el archivo no existe, se devuelve null (no se muestra nada).
        // ===============================================================
        public string RutaImagen1 => ConstruirRutaFoto(1);
        public string RutaImagen2 => ConstruirRutaFoto(2);
        public string RutaImagen3 => ConstruirRutaFoto(3);

        private string ConstruirRutaFoto(int n)
        {
            if (MuestraActual == null || string.IsNullOrEmpty(SesionApp.CarpetaFotos))
                return null;
            string nombre = $"{MuestraActual.CodigoProvincia}{MuestraActual.CodigoCanton}" +
                            $"{MuestraActual.CodigoDistrito}M{MuestraActual.NumeroMuestra}";
            string ruta = System.IO.Path.Combine(SesionApp.CarpetaFotos, $"{nombre}_{n}.jpg");
            return System.IO.File.Exists(ruta) ? ruta : null;
        }

        private void RefrescarImagenes()
        {
            OnPropertyChanged(nameof(RutaImagen1));
            OnPropertyChanged(nameof(RutaImagen2));
            OnPropertyChanged(nameof(RutaImagen3));
        }
    }
}
