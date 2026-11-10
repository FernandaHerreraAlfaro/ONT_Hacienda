using ONT_Hacienda_Pro.Core;
using System;
using System.IO;
using System.Text.Json;

namespace ONT_Hacienda_Pro.Utilidades
{
    internal static class ConfigPersistencia
    {
        private static readonly string _ruta = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ONT_Hacienda_Pro",
            "config.json");

        internal static void Guardar()
        {
            try
            {
                var dto = new ConfigDto
                {
                    CapaCampo     = SesionApp.CapaCampo,
                    CapaPostCampo = SesionApp.CapaPostCampo,
                    CapaFinal     = SesionApp.CapaFinal,
                    CapaDistritos = SesionApp.CapaDistritos,
                    CapaZonasH    = SesionApp.CapaZonasH,
                    CapaPredios1  = SesionApp.CapaPredios1,
                    CapaPredios2  = SesionApp.CapaPredios2,
                    CapaPredios3  = SesionApp.CapaPredios3,
                    CarpetaFotos  = SesionApp.CarpetaFotos,
                    FcCampo       = SesionApp.FcCampo,
                    FcPostCampo   = SesionApp.FcPostCampo,
                    FcFinal       = SesionApp.FcFinal,
                    FcDistritos   = SesionApp.FcDistritos,
                    FcZonasH      = SesionApp.FcZonasH,
                };

                Directory.CreateDirectory(Path.GetDirectoryName(_ruta)!);
                File.WriteAllText(_ruta, JsonSerializer.Serialize(dto,
                    new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        internal static void Cargar()
        {
            try
            {
                if (!File.Exists(_ruta)) return;

                var dto = JsonSerializer.Deserialize<ConfigDto>(File.ReadAllText(_ruta));
                if (dto == null) return;

                SesionApp.CapaCampo     = dto.CapaCampo     ?? "";
                SesionApp.CapaPostCampo = dto.CapaPostCampo ?? "";
                SesionApp.CapaFinal     = dto.CapaFinal     ?? "";
                SesionApp.CapaDistritos = dto.CapaDistritos ?? "";
                SesionApp.CapaZonasH    = dto.CapaZonasH    ?? "";
                SesionApp.CapaPredios1  = dto.CapaPredios1  ?? "";
                SesionApp.CapaPredios2  = dto.CapaPredios2  ?? "";
                SesionApp.CapaPredios3  = dto.CapaPredios3  ?? "";
                SesionApp.CarpetaFotos  = dto.CarpetaFotos  ?? "";
                SesionApp.FcCampo       = dto.FcCampo       ?? "";
                SesionApp.FcPostCampo   = dto.FcPostCampo   ?? "";
                SesionApp.FcFinal       = dto.FcFinal       ?? "";
                SesionApp.FcDistritos   = dto.FcDistritos   ?? "";
                SesionApp.FcZonasH      = dto.FcZonasH      ?? "";

                // El rol NO se hardcodea al arrancar: queda null hasta que
                // ResolverRolAsync (Config → Guardar) lo resuelva desde UsuariosApp,
                // igual que el legacy. Sin rol → bloqueado para editar, pero puede
                // leer MuestrasFinal. El Guardar es donde el usuario también elige
                // su capa de trabajo (Predios varía), así que ahí se resuelve el rol.
                string winUser = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
                SesionApp.UsuarioActual = winUser.Contains('\\')
                    ? winUser.Split('\\')[^1] : winUser;
            }
            catch { }
        }

        private sealed class ConfigDto
        {
            public string CapaCampo     { get; set; }
            public string CapaPostCampo { get; set; }
            public string CapaFinal     { get; set; }
            public string CapaDistritos { get; set; }
            public string CapaZonasH    { get; set; }
            public string CapaPredios1  { get; set; }
            public string CapaPredios2  { get; set; }
            public string CapaPredios3  { get; set; }
            public string CarpetaFotos  { get; set; }
            public string FcCampo       { get; set; }
            public string FcPostCampo   { get; set; }
            public string FcFinal       { get; set; }
            public string FcDistritos   { get; set; }
            public string FcZonasH      { get; set; }
        }
    }
}
