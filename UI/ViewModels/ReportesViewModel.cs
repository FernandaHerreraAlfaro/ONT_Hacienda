using ArcGIS.Desktop.Mapping;
using ArcGIS.Desktop.Mapping.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Reportes;
using ONT_Hacienda_Pro.Objetos;
using ONT_Hacienda_Pro.Servicios;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.UI.ViewModels
{
    public partial class ReportesViewModel : ObservableObject
    {
        // ===============================================================
        //  FILTROS DE ZONA (cascada igual que los otros ViewModels)
        // ===============================================================
        [ObservableProperty] private ObservableCollection<string> _provincias      = new();
        [ObservableProperty] private ObservableCollection<string> _cantones        = new();
        [ObservableProperty] private ObservableCollection<string> _distritos       = new();
        [ObservableProperty] private ObservableCollection<string> _zonasHomogeneas = new();

        [ObservableProperty] private string _provinciaSeleccionada;
        [ObservableProperty] private string _cantonSeleccionado;
        [ObservableProperty] private string _distritoSeleccionado;
        [ObservableProperty] private string _zonaHomogeneaSeleccionada;

        // ===============================================================
        //  ESTADO
        // ===============================================================
        [ObservableProperty] private string _mensajeEstado;
        [ObservableProperty] private bool   _estaOcupado;

        // ===============================================================
        //  OPCIONES DEL "REPORTE CALCULO VALOR ZONAL" (legacy: radioButton1
        //  Urbano / radioButton2 Rural + rdbUReportes1/2 para zonas U/U)
        // ===============================================================
        [ObservableProperty] private bool   _esUrbanoVZ;
        [ObservableProperty] private bool   _esRuralVZ;
        [ObservableProperty] private string _subZonaVZ1 = "";
        [ObservableProperty] private string _subZonaVZ2 = "";
        [ObservableProperty] private bool   _esZonaDualVZ;      // zona "U??/U??"
        [ObservableProperty] private bool   _subZonaVZ1Sel;
        [ObservableProperty] private bool   _subZonaVZ2Sel;

        // Los radios de sub-zona solo se habilitan con Urbano (legacy
        // radioButton1/2_CheckedChanged).
        public bool SubZonasVZHabilitadas => EsZonaDualVZ && EsUrbanoVZ;
        partial void OnEsZonaDualVZChanged(bool value) => OnPropertyChanged(nameof(SubZonasVZHabilitadas));
        partial void OnEsUrbanoVZChanged(bool value)   => OnPropertyChanged(nameof(SubZonasVZHabilitadas));
        partial void OnEsRuralVZChanged(bool value)
        {
            if (value) { SubZonaVZ1Sel = false; SubZonaVZ2Sel = false; }
        }

        // legacy cmbZonaHomogeneaReporte_SelectedIndexChanged: si la zona es
        // "U??/U??" se ofrecen las dos sub-zonas.
        partial void OnZonaHomogeneaSeleccionadaChanged(string value)
        {
            SubZonaVZ1 = ""; SubZonaVZ2 = "";
            SubZonaVZ1Sel = false; SubZonaVZ2Sel = false;
            EsZonaDualVZ = false;

            var partes = (value ?? "").Trim().Split('/');
            if (partes.Length == 2 && partes[0].Length == 3 && partes[1].Length == 3 &&
                partes[0].StartsWith("U") && partes[1].StartsWith("U"))
            {
                SubZonaVZ1 = partes[0];
                SubZonaVZ2 = partes[1];
                EsZonaDualVZ = true;
            }
        }

        // ===============================================================
        //  CONSTRUCTOR
        // ===============================================================
        public ReportesViewModel()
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
        //  CASCADA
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
            _ = CargarDistritosAsync(ProvinciaSeleccionada?.Split('-')[0] ?? "", value.Split('-')[0]);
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
                Distritos.Add(TODOS);   // legacy cmbCantonReporte: distritos.Add("Todos")
            }
            catch { }
        }

        partial void OnDistritoSeleccionadoChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (value == TODOS)
            {
                // Sin distrito no hay zonas: solo "Todas" (todo el cantón).
                ZonasHomogeneas.Clear();
                ZonasHomogeneas.Add(TODAS);
                return;
            }
            _ = CargarZonasAsync(
                ProvinciaSeleccionada?.Split('-')[0] ?? "",
                CantonSeleccionado?.Split('-')[0] ?? "",
                value.Split('-')[0]);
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
                ZonasHomogeneas.Add(TODAS);   // legacy cmbDistritoReporte: zonasH.Add("Todas")
            }
            catch { }
        }

        // ===============================================================
        //  HELPERS
        // ===============================================================
        private (string codProv, string codCant, string codDist, string codZona) ExtraerCodigos()
        {
            // Los combos de la tabla Distritos NUEVA entregan códigos acumulativos
            // (cantón "601", distrito "60103"); los normalizamos a segmentos puros
            // (prov 1 díg, cant/dist 2 díg) — el formato que esperan ZonasHomogeneas
            // (CONCATENAD, CODIGO_CAN/DIS) y las tablas de Muestras. Así el concatenado
            // de :182 queda bien (p.ej. "60103") para ambas tablas. Idempotente para ONT.
            string codProv = UbicacionCodigo.Provincia(ProvinciaSeleccionada?.Split('-')[0] ?? "");
            string codCant = UbicacionCodigo.Segmento(CantonSeleccionado?.Split('-')[0] ?? "");
            // "Todos" / "Todas" (opciones del legacy) → vacío = sin filtro.
            string codDist = EsTodosDistritos ? "" : UbicacionCodigo.Segmento(DistritoSeleccionado?.Split('-')[0] ?? "");
            string codZona = (EsTodosDistritos || EsTodasZonas) ? "" : (ZonaHomogeneaSeleccionada ?? "");
            return (codProv, codCant, codDist, codZona);
        }

        private const string TODOS = "Todos";
        private const string TODAS = "Todas";
        private bool EsTodosDistritos => DistritoSeleccionado == TODOS;
        private bool EsTodasZonas     => ZonaHomogeneaSeleccionada == TODAS;

        private string ExtraerNombre(string valorCombo)
        {
            if (string.IsNullOrEmpty(valorCombo)) return "";
            int idx = valorCombo.IndexOf('-');
            return idx >= 0 ? valorCombo.Substring(idx + 1).Trim() : valorCombo;
        }

        // Devuelve true si los filtros son válidos. Si no, setea MensajeEstado
        // y devuelve false. Evita lanzar excepciones para no romper en first-chance
        // breakpoints del Visual Studio.
        private bool ValidarFiltrosMinimos()
        {
            if (string.IsNullOrEmpty(ProvinciaSeleccionada))
            {
                MensajeEstado = "Seleccioná al menos una provincia.";
                return false;
            }
            return true;
        }

        // ===============================================================
        //  1. REPORTE GENERAL MUESTRAS
        //     Report1.rdlc → Excel — archivo guardado por el usuario
        //     Equivalente a: btnReporteMuestras_Click del legado
        // ===============================================================
        [RelayCommand]
        private async Task GenerarReporteGeneralMuestrasAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";
            try
            {
                if (!ValidarFiltrosMinimos()) return;

                var (codProv, codCant, codDist, codZona) = ExtraerCodigos();
                string concatenado = codProv + codCant + codDist;

                // Zona dual ("R07/U07") → reemplazar "/" por "-" para el nombre de
                // archivo, igual al legacy (ReporteMuestras.cs:33). La "/" rompe la ruta.
                string zonaArchivo = (codZona ?? "").Replace("/", "-");

                // Diálogo de guardado
                var dlg = new SaveFileDialog
                {
                    Title  = "Guardar Reporte General de Muestras",
                    Filter = "Excel|*.xlsx",
                    FileName = $"{DateTime.Now:ddMMyyyy}{codProv}{codCant}{codDist}{zonaArchivo}.xlsx"
                };
                if (dlg.ShowDialog() != true) { MensajeEstado = "Operación cancelada."; return; }

                MensajeEstado = "Consultando muestras...";
                var gdb   = await AppDbContext.ObtenerConexionAsync();
                var repoM = new RepositorioMuestras(gdb);
                var repoC = new RepositorioConstrucciones(gdb);
                var servicio = new ServicioMuestras(repoM, repoC);

                var lista = await servicio.ConsultarMuestrasAsync(concatenado,
                    string.IsNullOrEmpty(codZona) ? null : codZona);

                if (lista == null || lista.Count == 0)
                {
                    MensajeEstado = "No se encontraron datos para los filtros seleccionados.";
                    return;
                }

                MensajeEstado = "Generando Excel...";
                byte[] bytes = ServicioReportes.GenerarReporteGeneralMuestrasExcel(lista);
                ServicioReportes.GuardarYAbrirExcel(bytes, dlg.FileName);
                MensajeEstado = $"Reporte generado correctamente: {Path.GetFileName(dlg.FileName)}";
            }
            catch (Exception ex) { MensajeEstado = $"Error: {ex.Message}"; }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  2. REPORTE MAPA DE VALORES
        //     Report10.rdlc → Excel
        //     Equivalente a: btnMapaValores_Click del legado
        // ===============================================================
        [RelayCommand]
        private async Task GenerarReporteMapaValoresAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";
            try
            {
                if (string.IsNullOrEmpty(ProvinciaSeleccionada) ||
                    string.IsNullOrEmpty(CantonSeleccionado)    ||
                    string.IsNullOrEmpty(DistritoSeleccionado))
                {
                    MensajeEstado = "Seleccioná Provincia, Cantón y Distrito.";
                    return;
                }
                if (EsTodosDistritos)
                {
                    MensajeEstado = "El Mapa de Valores es por distrito: seleccioná un distrito (no \"Todos\").";
                    return;
                }

                var (codProv, codCant, codDist, _) = ExtraerCodigos();
                string codDistrito = codProv + codCant + codDist;

                MensajeEstado = "Consultando zonas...";
                var gdb  = await AppDbContext.ObtenerConexionAsync();
                var repo = new RepositorioLotesYPredios(gdb);
                var lotes = await repo.ObtenerLotesTipoTotalAsync(codDistrito, "", "");

                if (lotes == null || lotes.Count == 0)
                {
                    MensajeEstado = "No se encontraron LotesTipoTotal para el distrito seleccionado.";
                    return;
                }

                // Enriquecer cada lote (nombre de zona, comercio/residencia/industria,
                // color, UsoConcatenado) igual al legacy AgregarNombreZonas (4744).
                MensajeEstado = "Agregando nombres y usos de zona...";
                var repoCat = new RepositorioCatalogos(gdb);
                lotes = await AgregarNombreZonasAsync(lotes, repoCat, repo);

                // Encabezado pPCD con CÓDIGO + nombre, igual al legacy
                // (btnMapaValores 4680-4682: "6 SAN JOSÉ", etc.).
                string nomProv = $"{codProv} {ExtraerNombre(ProvinciaSeleccionada)}".Trim();
                string nomCant = $"{codCant} {ExtraerNombre(CantonSeleccionado)}".Trim();
                string nomDist = $"{codDist} {ExtraerNombre(DistritoSeleccionado)}".Trim();

                // Guardar en carpeta elegida por el usuario (igual al legacy, que usa
                // FolderBrowserDialog), en vez de la carpeta temporal.
                var dlg = new SaveFileDialog
                {
                    Title    = "Guardar Reporte Mapa de Valores",
                    Filter   = "Excel|*.xlsx",
                    FileName = $"{codProv}{codCant}_Matriz_PVTZH_{DateTime.Now.Year}.xlsx"
                };
                if (dlg.ShowDialog() != true) { MensajeEstado = "Operación cancelada."; return; }

                MensajeEstado = "Generando Excel...";
                byte[] bytes = ServicioReportes.GenerarReporteMapaValores(nomProv, nomCant, nomDist, lotes);
                ServicioReportes.GuardarYAbrirExcel(bytes, dlg.FileName);
                MensajeEstado = $"Reporte Mapa de Valores generado: {Path.GetFileName(dlg.FileName)}";
            }
            catch (Exception ex) { MensajeEstado = $"Error: {ex.Message}"; }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  3. REPORTE MUESTRAS INDIVIDUALES
        //     Report15.rdlc (+ Report4) → un PDF por muestra de MuestrasFinal
        //     Equivalente a: btnGenerarReportesTotales_Click del legado
        // ===============================================================
        [RelayCommand]
        private async Task GenerarReportesMuestrasIndividualesAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";
            try
            {
                // El legacy exige los 4 combos.
                if (string.IsNullOrEmpty(ProvinciaSeleccionada) || string.IsNullOrEmpty(CantonSeleccionado) ||
                    string.IsNullOrEmpty(DistritoSeleccionado)  || string.IsNullOrEmpty(ZonaHomogeneaSeleccionada))
                {
                    MensajeEstado = "Seleccioná Provincia, Cantón, Distrito y Zona Homogénea.";
                    return;
                }

                var (codProv, codCant, codDist, codZona) = ExtraerCodigos();

                MensajeEstado = "Consultando muestras...";
                var gdb   = await AppDbContext.ObtenerConexionAsync();
                var repoM = new RepositorioMuestras(gdb);
                var repoC = new RepositorioConstrucciones(gdb);

                var lista = await repoM.ObtenerMuestrasFinalAsync(codProv, codCant, codDist, codZona);
                if (lista == null || lista.Count == 0)
                {
                    MensajeEstado = "No se encontraron datos para la consulta realizada.";
                    return;
                }

                var dlg = new OpenFolderDialog { Title = "Seleccioná la carpeta donde guardar los reportes de muestras" };
                if (dlg.ShowDialog() != true) { MensajeEstado = "Operación cancelada."; return; }
                string rutaReportes = dlg.FolderName;
                string carpetaFotos = (SesionApp.CarpetaFotos ?? "").Trim();

                int generados = 0;
                foreach (var muestra in lista)
                {
                    MensajeEstado = $"Generando reporte {generados + 1} de {lista.Count}...";

                    // Nombre de las fotos: Imagen1 sin los 2 últimos caracteres + "_N.jpg"
                    // (legacy). Si Imagen1 viene vacío, se arma {prov}{cant}{dist}M{n}
                    // como en la pestaña Muestra (el legacy se caía en ese caso).
                    string img = muestra.Imagen1 ?? "";
                    string nombreImagen = img.Length > 2
                        ? img.Substring(0, img.Length - 2)
                        : $"{muestra.CodigoProvincia}{muestra.CodigoCanton}{muestra.CodigoDistrito}M{muestra.NumeroMuestra}";
                    var rutasImagenes = new[]
                    {
                        carpetaFotos + "\\" + nombreImagen + "_1.jpg",
                        carpetaFotos + "\\" + nombreImagen + "_2.jpg",
                        carpetaFotos + "\\" + nombreImagen + "_3.jpg"
                    };

                    string concatenado = muestra.CodigoProvincia + muestra.CodigoCanton + "-" +
                                         muestra.CodigoDistrito + "-" + muestra.CodZonah;
                    var construcciones = await repoC.ObtenerConstruccionesAsync(concatenado, (int)muestra.NumeroMuestra);

                    // El form Reporte del legacy muestra la zona como "prov+cant-dist-zona".
                    muestra.CodZonah = concatenado;

                    byte[] bytes = ServicioReportes.GenerarReporteMuestraPdf(muestra, rutasImagenes, construcciones);
                    string archivo = Path.Combine(rutaReportes,
                        $"{muestra.CodigoProvincia}{muestra.CodigoCanton}{muestra.CodigoDistrito}M{muestra.NumeroMuestra}.pdf");
                    File.WriteAllBytes(archivo, bytes);
                    generados++;
                }

                MensajeEstado = $"Se generaron los reportes correctamente ({generados} PDF en {rutaReportes}).";
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null) msg += $" | {ex.InnerException.Message}";
                MensajeEstado = $"Error: {msg}";
            }
            finally { EstaOcupado = false; }
        }

        // ===============================================================
        //  4. REPORTE CALCULO VALOR ZONAL
        //     Report6.rdlc (rural) / Report6U.rdlc (urbano) + Report7/8 → Excel
        //     Equivalente a: btnReporteCalculoValorZonal_Click del legado
        //     (el legacy lo mostraba en pantalla; acá se guarda .xlsx y se abre).
        // ===============================================================
        [RelayCommand]
        private async Task GenerarReporteCalculoValorZonalAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";
            try
            {
                if (string.IsNullOrEmpty(ProvinciaSeleccionada) || string.IsNullOrEmpty(CantonSeleccionado) ||
                    string.IsNullOrEmpty(DistritoSeleccionado)  || string.IsNullOrEmpty(ZonaHomogeneaSeleccionada))
                {
                    MensajeEstado = "Seleccioná Provincia, Cantón, Distrito y Zona Homogénea.";
                    return;
                }
                if (EsTodosDistritos || EsTodasZonas)
                {
                    MensajeEstado = "El Reporte Cálculo Valor Zonal es por zona: seleccioná un distrito y una zona (no \"Todos\"/\"Todas\").";
                    return;
                }
                if (!EsUrbanoVZ && !EsRuralVZ)
                {
                    MensajeEstado = "Seleccioná Urbano o Rural para el Reporte Cálculo Valor Zonal.";
                    return;
                }

                var (codProv, codCant, codDist, zonaCombo) = ExtraerCodigos();
                string codigoDistrito = codProv + codCant + codDist;
                string codigoZona     = zonaCombo;
                string codigoTipoZona;
                string concatenado;

                if (EsUrbanoVZ)
                {
                    codigoTipoZona = "1";
                    if (SubZonaVZ1Sel && SubZonaVZ1 != "")      { codigoZona = SubZonaVZ1; }
                    else if (SubZonaVZ2Sel && SubZonaVZ2 != "") { codigoZona = SubZonaVZ2; }
                    concatenado = codigoDistrito + codigoZona;
                }
                else
                {
                    codigoTipoZona = "2";
                    concatenado = codigoDistrito + codigoZona;
                }

                MensajeEstado = "Consultando Lote Tipo y muestras...";
                var gdb    = await AppDbContext.ObtenerConexionAsync();
                var repoLP = new RepositorioLotesYPredios(gdb);
                var repoM  = new RepositorioMuestras(gdb);

                var listaLotesTipoTotal = await repoLP.ObtenerLotesTipoTotalAsync("", concatenado, codigoTipoZona);
                if (listaLotesTipoTotal == null || listaLotesTipoTotal.Count == 0)
                {
                    MensajeEstado = $"No hay Lote Tipo guardado para {concatenado} ({(codigoTipoZona == "1" ? "urbano" : "rural")}).";
                    return;
                }

                var loteTipoUso = await repoLP.ObtenerTipoUsoOficinaAsync(codigoDistrito, codigoZona);
                foreach (var c in listaLotesTipoTotal)
                    if (loteTipoUso != null && c.CodTipoZona == "1")
                    {
                        c.CodigoTipoUsoZona      = loteTipoUso.CodigoTipoUsoZona;
                        c.CodigoTipoConstruccion = loteTipoUso.CodigoTipoConstruccion;
                    }

                var listaMuestrasLT = (await repoLP.ObtenerMuestrasLoteTipoAsync(concatenado, codigoTipoZona))
                                      .OrderBy(x => x.NuMuestra).ToList();
                var listaMuestras = await repoM.ObtenerMuestrasFinalAsync(codProv, codCant, codDist, codigoZona);

                List<Muestra> listaNueva;
                if (zonaCombo.Length == 3 && codigoTipoZona == "1")
                {
                    listaNueva = new List<Muestra>();
                    foreach (var m in listaMuestras)
                        if (m.TipoZona == "1") { m.TipoZona = "U"; listaNueva.Add(m); }
                }
                else
                {
                    listaNueva = ObtenerMuestrasRuralUrbano(codigoTipoZona, listaMuestras);
                }

                // Solo las muestras que están en MuestrasLoteTipo (bucle doble del legacy).
                var listaTmp = new List<Muestra>();
                foreach (var m in listaNueva)
                    foreach (var mlt in listaMuestrasLT)
                        if (mlt.NuMuestra == m.NumeroMuestra) listaTmp.Add(m);
                listaNueva = listaTmp;

                // ---- ctor ReporteCalculoValorZonal/U ----
                // "INDICAR EL TIPO DE LOTE" (réplica exacta, incluido que las ya
                // marcadas "U" terminan como "R", igual que en el legacy).
                foreach (var m in listaNueva)
                    m.TipoZona = (m.TipoZona == "1") ? "U" : "R";

                // MuestrasLoteTipo en el mismo orden que las muestras (Report7 y Report8
                // se leen fila a fila en paralelo).
                var listaMuestrasLT2 = new List<MuestrasLoteTipo>();
                foreach (var m in listaNueva)
                    listaMuestrasLT2.AddRange(listaMuestrasLT.Where(x => x.NuMuestra == (int)m.NumeroMuestra));

                string fecha = DateTime.Now.ToString("ddMMyyyy", CultureInfo.InvariantCulture);
                var dlg = new SaveFileDialog
                {
                    Title    = "Guardar Reporte Cálculo Valor Zonal",
                    Filter   = "Excel|*.xlsx",
                    FileName = $"ReporteCalculoValorZonal{codigoDistrito}{codigoZona.Replace("/", "-")}" +
                               $"{(codigoTipoZona == "1" ? "U" : "R")}_{fecha}.xlsx"
                };
                if (dlg.ShowDialog() != true) { MensajeEstado = "Operación cancelada."; return; }

                MensajeEstado = "Generando Excel...";
                byte[] bytes = codigoTipoZona == "1"
                    ? ServicioReportes.GenerarReporteValorZonalU(listaLotesTipoTotal, listaNueva, listaMuestrasLT2)
                    : ServicioReportes.GenerarReporteValorZonal(listaLotesTipoTotal, listaNueva, listaMuestrasLT2);
                ServicioReportes.GuardarYAbrirExcel(bytes, dlg.FileName);
                MensajeEstado = $"Reporte Cálculo Valor Zonal generado: {Path.GetFileName(dlg.FileName)}";
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null) msg += $" | {ex.InnerException.Message}";
                MensajeEstado = $"Error: {msg}";
            }
            finally { EstaOcupado = false; }
        }

        // legacy obtenerMuestrasRuralUrbano: "2" rural → Area >= 5000; "1" urbano →
        // 0 < Area < 5000; Area == 0 entra en ambos. Ordenadas por número de muestra.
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

        // ===============================================================
        //  AgregarNombreZonas — réplica del legacy (PostProceso.cs:4744).
        //  Enriquece cada lote: separa zona dual R/U por área (umbral 5000),
        //  computa UsoConcatenado (nº de zona, para el orden final), trae el
        //  nombre de zona (Title-Case), setea Comercio/Residencia/Industria
        //  (solo urbano, vía TipoUsoOficina) y el Color (hex) de la zona.
        // ===============================================================
        private static async Task<List<LotesTipoTotal>> AgregarNombreZonasAsync(
            List<LotesTipoTotal> lista, RepositorioCatalogos repoCat, RepositorioLotesYPredios repoLP)
        {
            foreach (var ltt in lista)
            {
                string prov = ltt.CodProvincia;
                string cant = ltt.CodCanton;
                string dist = ltt.CodDistrito;
                string codZona = ltt.CodZonaHomogenea ?? "";
                string zonaH = codZona;   // zona original (dual) para el lookup de TipoUsoOficina

                // Separar zona dual R/U por área (umbral 5000)
                var partes = codZona.Split('/');
                if (partes.Length > 1)
                    codZona = ltt.Area < 5000 ? partes[1] : partes[0];

                // UsoConcatenado = nº de zona (para ordenar)
                if (codZona.Length > 2)
                    ltt.UsoConcatenado = codZona.Substring(1, 2);

                ltt.CodZonaHomogenea = $"{prov}{cant}-{dist}-{codZona}";
                string concatenado = ltt.Concatenado;

                // Nombre de la zona (Title-Case)
                string nombre = (await repoCat.ObtenerNombreZonaHomogeneaAsync(concatenado) ?? "").ToLower();
                ltt.NombreZonaH = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(nombre);

                // Comercio / Residencia / Industria (solo urbano) desde TipoUsoOficina
                var lt = await repoLP.ObtenerTipoUsoOficinaAsync(concatenado, zonaH);
                if (lt != null && lt.CodigoTipoUsoZona != null && ltt.CodTipoZona == "1")
                {
                    if (lt.CodigoTipoUsoZona == "1")      ltt.Comercio   = lt.CodigoTipoConstruccion;  // comercial
                    else if (lt.CodigoTipoUsoZona == "2") ltt.Residencia = lt.CodigoTipoConstruccion;  // residencial
                    else                                  ltt.Industria  = lt.CodigoTipoConstruccion;
                }

                // Color (hex) desde la zona homogénea; default blanco
                string hex = "#ffffff";
                string colorBD = await repoCat.ObtenerColorZonaHomogeneaAsync(concatenado);
                if (!string.IsNullOrEmpty(colorBD))
                {
                    var rgb = colorBD.Split(',');
                    if (rgb.Length >= 3 &&
                        int.TryParse(rgb[0].Trim(), out int r) &&
                        int.TryParse(rgb[1].Trim(), out int g) &&
                        int.TryParse(rgb[2].Trim(), out int b))
                        hex = $"#{r:X2}{g:X2}{b:X2}";
                }
                ltt.Color = hex;
            }
            return lista;
        }

    }
}
