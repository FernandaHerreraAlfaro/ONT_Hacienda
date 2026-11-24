using System;
using System.Threading.Tasks;
using ONT_Hacienda_Pro.Core;

namespace ONT_Hacienda_Pro.AccesoDatos
{
    // =========================================================================
    //  Autenticacion
    //  Resuelve el ROL del usuario (Windows) desde la tabla UsuariosApp y lo
    //  deja en SesionApp.RolActual. Centraliza lo que antes vivía SOLO en
    //  ConfiguracionViewModel.ResolverRolAsync, para poder resolver el rol
    //  AL ABRIR el add-in (no solo en Config → Guardar).
    //
    //  Requiere un mapa activo con las capas configuradas (para obtener la GDB
    //  viva). Si todavía no hay mapa/capas, queda sin rol y se reintenta cuando
    //  el mapa aparece (ActiveMapViewChangedEvent → CargarCapasAsync).
    // =========================================================================
    public static class Autenticacion
    {
        /// <summary>
        /// Resuelve SesionApp.RolActual desde UsuariosApp por usuario de Windows.
        /// </summary>
        /// <param name="forzar">
        /// Si es false (default) y ya hay un rol válido resuelto, no hace nada
        /// (uso al abrir / cambiar de mapa). Si es true, siempre re-resuelve
        /// (uso en Config → Guardar, donde el usuario pudo cambiar su capa).
        /// </param>
        public static async Task ResolverRolAsync(bool forzar = false)
        {
            if (!forzar && SesionApp.EstaAutenticado) return;

            // Usuario de Windows sin dominio (igual que el legacy Environment.UserName)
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
            catch { /* GDB no lista / UsuariosApp ausente → queda sin rol */ }

            // Igual al legacy: si no es r_poscampo ni r_valuador, queda SIN rol (null)
            // → bloqueado para editar, pero puede LEER Final.
            SesionApp.RolActual = (rol == "r_poscampo" || rol == "r_valuador")
                ? rol
                : null;
        }
    }
}
