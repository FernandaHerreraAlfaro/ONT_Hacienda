using ONT_Hacienda_Pro.AccesoDatos;
using ONT_Hacienda_Pro.Objetos;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ONT_Hacienda_Pro.Servicios
{
    // =========================================================================
    //  ServicioMuestras — Orquestación entre repositorios
    //
    //  Reemplaza: ConsultarMuestras(string, string) de Conexion.cs
    //
    //  DECISIÓN DE DISEÑO:
    //  Este método NO va en un repositorio porque combina datos de dos fuentes
    //  distintas: RepositorioMuestras + RepositorioConstrucciones.
    //  Un repositorio solo habla con una entidad/tabla. La composición
    //  entre entidades es responsabilidad del servicio.
    //
    //  PATRÓN: recibe los repositorios por constructor (inyección de dependencias)
    //  → testeable, no acopla la lógica a la GDB directamente.
    // =========================================================================
    public class ServicioMuestras
    {
        private readonly RepositorioMuestras _repoMuestras;
        private readonly RepositorioConstrucciones _repoConstrucciones;

        public ServicioMuestras(
            RepositorioMuestras repoMuestras,
            RepositorioConstrucciones repoConstrucciones)
        {
            _repoMuestras = repoMuestras;
            _repoConstrucciones = repoConstrucciones;
        }

        // ---------------------------------------------------------------
        //  ConsultarMuestrasAsync
        //  Reemplaza: ConsultarMuestras(string pCodigoDistrito, string pCodigoZona)
        //
        //  LÓGICA (idéntica al legacy, sin bugs adicionales):
        //  1. Obtiene todas las muestras finales del distrito/zona
        //  2. Para cada muestra busca sus construcciones
        //  3a. Si tiene construcciones → una fila Muestra_Construccion por cada una
        //  3b. Si NO tiene construcciones → una sola fila con campos de
        //      construcción en cero/vacío
        // ---------------------------------------------------------------
        public async Task<List<Muestra_Construccion>> ConsultarMuestrasAsync(
            string concatenado, string codigoZona)
        {
            var listaCompleta = new List<Muestra_Construccion>();

            // El primer parámetro es el CONCATENADO canónico prov(1)+cant(2)+dist(2) (5 chars).
            // El repositorio espera los códigos YA PARTIDOS; lo dividimos igual que el legacy
            // ObtenerMuestrasFinal (len 5 → prov/cant/dist; len 3 → prov/cant; len 1 → solo prov).
            // (El port anterior pasaba el concatenado al parámetro codProv → nunca matcheaba.)
            string concat = concatenado ?? "";
            string codProv = concat.Length >= 1 ? concat.Substring(0, 1) : "";
            string codCant = concat.Length >= 3 ? concat.Substring(1, 2) : null;
            string codDist = concat.Length >= 5 ? concat.Substring(3, 2) : null;

            // PASO 1 — Obtener muestras finales
            var muestras = await _repoMuestras
                .ObtenerMuestrasFinalAsync(codProv, codCant, codDist, codigoZona);

            if (muestras == null || muestras.Count == 0)
                return listaCompleta;

            // PASO 2 — Para cada muestra, buscar sus construcciones
            foreach (var muestra in muestras)
            {
                // Formato del código de zona que usa la tabla Construcciones:
                // "provincia + canton + '-' + distrito + '-' + codZonaH"
                // Ej: "101-01-A" para Prov=1, Cant=01, Dist=01, Zona=A
                string codZona = $"{muestra.CodigoProvincia}" +
                                 $"{muestra.CodigoCanton}-" +
                                 $"{muestra.CodigoDistrito}-" +
                                 $"{muestra.CodZonah}";

                var construcciones = await _repoConstrucciones
                    .ObtenerConstruccionesAsync(codZona, (int)muestra.NumeroMuestra);

                // PASO 3a — Tiene construcciones: una fila por cada una
                if (construcciones != null && construcciones.Count > 0)
                {
                    foreach (var construccion in construcciones)
                        listaCompleta.Add(
                            CombinarMuestraConConstruccion(muestra, construccion));
                }
                else
                {
                    // PASO 3b — Sin construcciones: una fila con construcción vacía
                    listaCompleta.Add(
                        CombinarMuestraSinConstruccion(muestra));
                }
            }

            return listaCompleta;
        }

        // ===============================================================
        //  COMBINADORES PRIVADOS
        //  Reemplaza: los dos bloques de asignación manual del legacy
        //  (el del if con construcciones y el del else sin construcciones)
        //  que sumaban ~120 líneas repetidas.
        // ===============================================================

        // ---------------------------------------------------------------
        //  CombinarMuestraConConstruccion
        //  Caso: la muestra tiene al menos una construcción asociada.
        //  Los campos de construcción vienen del objeto Construccion.
        // ---------------------------------------------------------------
        private static Muestra_Construccion CombinarMuestraConConstruccion(
            Muestra muestra,
            Construccion construccion)
        {
            var mc = CopiarCamposMuestra(muestra);

            // Campos que vienen de la construcción
            mc.CodigoZona = construccion.CodigoZona;
            mc.NumeroMuestra = construccion.NumeroMuestra;
            mc.AreaConstruccion = construccion.AreaConstruccion;
            mc.EdadConstruccion = construccion.Edad;
            mc.EstadoConstruccion = construccion.EstadoConstruccion;
            mc.TipoConstruccion = construccion.TipoConstruccion;
            mc.VidaUtilConstruccion = construccion.VidaUtil;
            mc.DeprecEdad = construccion.DeprecEdad;
            mc.DeprecEstado = construccion.DeprecEstado;
            mc.FactorFinal = construccion.FactorFinal;
            mc.ValorConstruccion = construccion.ValorConstruccion;
            mc.ValorTipologia = construccion.ValorTipologia;

            return mc;
        }

        // ---------------------------------------------------------------
        //  CombinarMuestraSinConstruccion
        //  Caso: la muestra no tiene construcciones.
        //  Los campos de construcción quedan en sus valores por defecto
        //  (0 para numéricos, "" para strings) — igual que el legacy.
        // ---------------------------------------------------------------
        private static Muestra_Construccion CombinarMuestraSinConstruccion(
            Muestra muestra)
        {
            var mc = CopiarCamposMuestra(muestra);

            // Construcción vacía — valores por defecto explícitos
            mc.CodigoZona = "";
            mc.NumeroMuestra = (int)muestra.NumeroMuestra;
            mc.AreaConstruccion = muestra.AreaConstruccion;
            mc.EdadConstruccion = 0;
            mc.EstadoConstruccion = "";
            mc.TipoConstruccion = "";
            mc.VidaUtilConstruccion = "";
            mc.DeprecEdad = 0;
            mc.DeprecEstado = 0;
            mc.FactorFinal = 0;
            mc.ValorConstruccion = 0;
            mc.ValorTipologia = 0;

            return mc;
        }

        // ---------------------------------------------------------------
        //  CopiarCamposMuestra
        //  Centraliza la copia de los ~40 campos de Muestra
        //  que son iguales con o sin construcción.
        //  En el legacy este bloque estaba duplicado dos veces.
        // ---------------------------------------------------------------
        private static Muestra_Construccion CopiarCamposMuestra(Muestra m) => new()
        {
            // Identificación
            CodigoProvincia = m.CodigoProvincia,
            CodigoCanton = m.CodigoCanton,
            CodigoDistrito = m.CodigoDistrito,
            CodZonah = m.CodZonah,

            // Terreno
            Area = m.Area,
            Frente = m.Frente,
            Regularidad = m.Regularidad,
            Nivel = m.Nivel,
            Pendiente = m.Pendiente,
            CapacidadUsoSuelo = m.CapacidadUsoSuelo,
            Hidrologia = m.Hidrologia,
            TipoVia = m.TipoVia,
            TipoZona = m.TipoZona,
            UsoInmueble = m.UsoInmueble,
            ZHPreliminar = m.ZHPreliminar,
            Ubicacion = m.Ubicacion,
            Naturaleza = m.Naturaleza,

            // Servicios
            Acera = m.Acera,
            Alumbrado = m.Alumbrado,
            CordonCano = m.CordonCano,
            Electricidad = m.Electricidad,
            Caneria = m.Caneria,
            Servicios1 = m.Servicios1,
            Servicios2 = m.Servicios2,
            Telefono = m.Telefono,
            TelefonoFinca = m.TelefonoFinca,

            // Fechas y responsables
            Anno = m.Anno,
            Fecha = m.Fecha,
            Responsable = m.Responsable,

            // Valores económicos
            ValorVm2 = m.ValorVm2,
            ValorPedido = m.ValorPedido,
            ValorPedidoDolares = m.ValorPedidoDolares,
            TipoCambio = m.TipoCambio,
            Negociacion = m.Negociacion,
            Comercializacion = m.Comercializacion,
            ValorNegociado = m.ValorNegociado,
            ValorTotalTerreno = m.ValorTotalTerreno,
            ValorUnitarioTerreno = m.ValorUnitarioTerreno,
            ValorUnitario20 = m.ValorUnitario20,

            // Datos complementarios
            NumeroFinca = m.NumeroFinca,
            Propietario = m.Propietario,
            NumeroPlano = m.NumeroPlano,
            Direccion = m.Direccion,
            NombreBarrio = m.NombreBarrio,
            Email = m.Email,
            PaginaWeb = m.PaginaWeb,
            Observaciones = m.Observaciones,
            TipoMuestra = m.TipoMuestra,

            // Imágenes
            Imagen1 = m.Imagen1,
            Imagen2 = m.Imagen2,
            Imagen3 = m.Imagen3
        };
    }
}