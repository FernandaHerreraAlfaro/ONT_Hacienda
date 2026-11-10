using ArcGIS.Desktop.Framework.Threading.Tasks;
using ArcGIS.Desktop.Mapping.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Core;
using ONT_Hacienda_Pro.Utilidades;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.UI.ViewModels
{
    public partial class ConfiguracionViewModel : ObservableObject
    {
        // ---------------------------------------------------------------
        //  Listas de capas disponibles en el mapa (para los ComboBoxes)
        //  Se cargan al abrir la pestaña con CargarCapasAsync()
        // ---------------------------------------------------------------
        [ObservableProperty]
        private ObservableCollection<string> _capasDisponibles = new();

        // ---------------------------------------------------------------
        //  Selecciones del usuario — una por cada ComboBox
        //  [ObservableProperty] genera automáticamente:
        //  - La propiedad pública (ej: CapaCampo)
        //  - El OnPropertyChanged
        //  - El setter con notificación
        // ---------------------------------------------------------------
        [ObservableProperty] private string _capaCampo;
        [ObservableProperty] private string _capaPostCampo;
        [ObservableProperty] private string _capaFinal;
        [ObservableProperty] private string _capaDistritos;
        [ObservableProperty] private string _capaZonasH;
        [ObservableProperty] private string _capaPredios1;
        [ObservableProperty] private string _capaPredios2;
        [ObservableProperty] private string _capaPredios3;
        [ObservableProperty] private string _carpetaFotos;

        // Estado visual
        [ObservableProperty] private string _mensajeEstado;
        [ObservableProperty] private bool _estaOcupado;

        // ---------------------------------------------------------------
        //  Constructor
        //  Se suscribe a ActiveMapViewChangedEvent para auto-recargar
        //  las capas cuando el mapa aparece después de la construcción
        //  del DockPane (race condition al iniciar Pro).
        // ---------------------------------------------------------------
        public ConfiguracionViewModel()
        {
            ActiveMapViewChangedEvent.Subscribe(OnActiveMapViewChanged);
        }

        private void OnActiveMapViewChanged(ActiveMapViewChangedEventArgs args)
        {
            if (args.IncomingView != null)
                _ = CargarCapasCommand.ExecuteAsync(null);
        }

        // ---------------------------------------------------------------
        //  CargarCapasCommand
        //  Se ejecuta al abrir la pestaña o al hacer click en algún combo.
        //  Lee las capas del mapa activo via AppDbContext.
        // ---------------------------------------------------------------
        [RelayCommand]
        private async Task CargarCapasAsync()
        {
            EstaOcupado = true;
            try
            {
                var capas = await AppDbContext.ObtenerNombreCapasAsync();
                CapasDisponibles.Clear();
                foreach (var kvp in capas)
                    CapasDisponibles.Add(kvp.Value);

                if (CapasDisponibles.Count == 0)
                {
                    MensajeEstado = "No se encontraron capas. Verificá que haya un mapa activo con capas cargadas.";
                }
                else
                {
                    MensajeEstado = "";

                    // Pre-seleccionar la capa llamada "Distritos" si existe y nada está elegido.
                    if (string.IsNullOrEmpty(CapaDistritos))
                    {
                        foreach (var nombre in CapasDisponibles)
                        {
                            if (string.Equals(nombre, "Distritos", StringComparison.OrdinalIgnoreCase))
                            {
                                CapaDistritos = nombre;
                                break;
                            }
                        }
                    }

                    // NOTA: la resolución de rol NO se hace acá (arranque) para no
                    // bloquear la apertura del add-in si la conexión SDE/UsuariosApp
                    // es lenta. Se resuelve en Guardar (acción explícita del usuario).
                }
            }
            catch (System.Exception ex)
            {
                MensajeEstado = $"Error al cargar capas: {ex.Message}";
            }
            finally
            {
                EstaOcupado = false;
            }
        }

        // ---------------------------------------------------------------
        //  GuardarCommand
        //  Guarda la configuración seleccionada en SesionApp
        //  para que los repositorios la usen después.
        // ---------------------------------------------------------------
        [RelayCommand]
        private async Task GuardarAsync()
        {
            EstaOcupado = true;
            MensajeEstado = "";

            try
            {
                if (string.IsNullOrEmpty(CapaCampo) ||
                    string.IsNullOrEmpty(CapaPostCampo) ||
                    string.IsNullOrEmpty(CapaFinal) ||
                    string.IsNullOrEmpty(CapaDistritos) ||
                    string.IsNullOrEmpty(CapaZonasH))
                {
                    MensajeEstado = "Debe seleccionar las 5 capas principales.";
                    return;
                }

                // 1. Guardar nombres de capas en SesionApp
                SesionApp.CapaCampo     = CapaCampo;
                SesionApp.CapaPostCampo = CapaPostCampo;
                SesionApp.CapaFinal     = CapaFinal;
                SesionApp.CapaDistritos = CapaDistritos;
                SesionApp.CapaZonasH    = CapaZonasH;
                SesionApp.CapaPredios1  = CapaPredios1 ?? "";
                SesionApp.CapaPredios2  = CapaPredios2 ?? "";
                SesionApp.CapaPredios3  = CapaPredios3 ?? "";
                SesionApp.CarpetaFotos  = CarpetaFotos ?? "";

                // 2. Validar que las capas existan y resolver los nombres reales de FC
                //    (pueden diferir del nombre de la capa si hay prefijo de esquema)
                await QueuedTask.Run(() =>
                {
                    SesionApp.FcCampo     = AppDbContext.ObtenerNombreFC(SesionApp.CapaCampo);
                    SesionApp.FcPostCampo = AppDbContext.ObtenerNombreFC(SesionApp.CapaPostCampo);
                    SesionApp.FcFinal     = AppDbContext.ObtenerNombreFC(SesionApp.CapaFinal);
                    SesionApp.FcDistritos = AppDbContext.ObtenerNombreFC(SesionApp.CapaDistritos);
                    SesionApp.FcZonasH    = AppDbContext.ObtenerNombreFC(SesionApp.CapaZonasH);
                });

                // Rol resuelto desde UsuariosApp por usuario de Windows (igual al legacy
                // EstablecerUsuario(Environment.UserName)). Usuario no registrado → sin rol.
                await ResolverRolAsync();

                ConfigPersistencia.Guardar();
                string rolTexto = SesionApp.RolActual ?? "sin rol (no autorizado para editar)";
                MensajeEstado = $"Configuración guardada. Usuario: {SesionApp.UsuarioActual} — Rol: {rolTexto}";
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


        // ---------------------------------------------------------------
        //  ResolverRolAsync
        //  Igual al legacy EstablecerUsuario(Environment.UserName): toma el usuario
        //  de Windows y resuelve el rol desde la tabla UsuariosApp. Si UsuariosApp no
        //  existe o el usuario no está registrado, queda SIN rol (null) → las guardas
        //  de escritura lo bloquean, igual que el legacy (que dejaba rolActual en null).
        //  En producción, con UsuariosApp poblada, los usuarios r_poscampo/r_valuador
        //  obtienen su rol real y se habilita su flujo.
        // ---------------------------------------------------------------
        private async Task ResolverRolAsync()
        {
            // Usuario de Windows (equivalente a Environment.UserName del legacy)
            string winUser = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            SesionApp.UsuarioActual = winUser.Contains('\\') ? winUser.Split('\\')[^1] : winUser;

            string rol = null;
            try
            {
                var gdb = await AppDbContext.TryObtenerConexionAsync();
                if (gdb != null)
                    rol = await new RepositorioCatalogos(gdb)
                        .ObtenerRolUsuarioAsync(SesionApp.UsuarioActual);
            }
            catch { /* GDB no lista / UsuariosApp ausente → fallback */ }

            // Igual al legacy: si el usuario no es r_poscampo ni r_valuador, queda SIN rol
            // (null). Las guardas de escritura lo bloquean ("Usuario no autorizado"), pero
            // igual puede LEER MuestrasFinal (el flujo de lectura cae a Final por defecto).
            SesionApp.RolActual = (rol == "r_poscampo" || rol == "r_valuador")
                ? rol
                : null;
        }

        // ---------------------------------------------------------------
        //  SeleccionarCarpetaCommand
        //  Abre el FolderBrowserDialog para elegir carpeta de fotos.
        //  Usamos el diálogo nativo de Pro SDK.
        // ---------------------------------------------------------------
        [RelayCommand]
        private void SeleccionarCarpeta()
        {
            // .NET 8 WPF tiene OpenFolderDialog nativo — no necesita WinForms
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Seleccione la carpeta de fotos"
            };

            if (dialog.ShowDialog() == true)
                CarpetaFotos = dialog.FolderName;
        }
    }
}