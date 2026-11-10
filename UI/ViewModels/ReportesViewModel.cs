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
            }
            catch { }
        }

        partial void OnDistritoSeleccionadoChanged(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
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
            string codDist = UbicacionCodigo.Segmento(DistritoSeleccionado?.Split('-')[0] ?? "");
            string codZona = ZonaHomogeneaSeleccionada ?? "";
            return (codProv, codCant, codDist, codZona);
        }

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
