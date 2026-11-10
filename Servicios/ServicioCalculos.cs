using System;
using System.Linq;

namespace ONT_Hacienda_Pro.Servicios
{
    // =========================================================================
    //  ServicioCalculos — Lógica de valuación de Hacienda
    //
    //  Extraído de: Conexion.cs (métodos Calcular* y Obtener* matemáticos)
    //
    //  DECISIONES DE DISEÑO:
    //  - Clase estática: no tiene estado, no necesita instanciarse
    //  - Sin async: son operaciones matemáticas puras, sin I/O
    //  - Sin dependencias ArcGIS: testeable con cualquier framework de pruebas
    //  - Métodos helper (Exponencial, ConstanteNivel) ahora son private static
    //    en lugar de public — no eran parte de la API pública
    // =========================================================================
    public static class ServicioCalculos
    {
        // ===================================================================
        //  FACTORES DE ÁREA
        // ===================================================================

        /// <summary>
        /// Calcula el factor de área para zonas urbanas.
        /// Reemplaza: CalcularFactorAreaUrbano()
        /// </summary>
        public static double FactorAreaUrbano(
            double areaLoteTipo, double areaLoteValorar)
        {
            double expX = ExponencialArea(areaLoteTipo);
            double expY = ExponencialArea(areaLoteValorar);

            double numerador = Math.Pow(areaLoteTipo, expY);
            double denominador = Math.Pow(areaLoteValorar, expX);

            return denominador == 0 ? 0 : numerador / denominador;
        }

        /// <summary>
        /// Calcula el factor de área urbano con límite superior de 1.2
        /// aplicado cuando el lote a valorar es menor al lote tipo.
        /// Reemplaza: CalcularFactorAreaUrbanoAjustado()
        /// </summary>
        public static double FactorAreaUrbanoAjustado(
            double areaLoteTipo, double areaLoteValorar)
        {
            double factor = FactorAreaUrbano(areaLoteTipo, areaLoteValorar);

            // Límite 1.2 — modelo de valoración 2023
            if (factor > 1.2 && areaLoteValorar < areaLoteTipo)
                factor = 1.2;

            return factor;
        }

        /// <summary>
        /// Calcula el factor de área para zonas rurales.
        /// Reemplaza: CalcularFactorAreaRural()
        /// </summary>
        /// 
        public static double FactorAreaRural(
            double areaLoteTipo, double areaLoteValorar)
        {
            if (areaLoteValorar == 0) return 0;

            double factorArea = areaLoteTipo / areaLoteValorar;
            double exp;

            if (factorArea <= 1)
                exp = 0.15;
            else if (factorArea <= 12)
                exp = 0.15 + 0.0063 * factorArea;
            else
                exp = Math.Pow(12, 0.074);

            return Math.Pow(factorArea, exp);
        }

        // ===================================================================
        //  FACTORES DE FRENTE
        // ===================================================================

        /// <summary>
        /// Calcula el factor de frente para zonas urbanas.
        /// Reemplaza: CalcularFactorFrenteUrbano()
        /// </summary>
        public static double FactorFrenteUrbano(
            double frenteLoteTipo, double frenteLoteValorar)
        {
            if (frenteLoteTipo == 0) return 0;

            double mayor = Math.Max(frenteLoteValorar, frenteLoteTipo);
            double exp;

            if (mayor <= 30)
                exp = 0.25;
            else if (mayor <= 200)
                exp = 0.2585 - (mayor * 0.0003);
            else if (mayor <= 480)
                exp = 0.215 - (mayor * 0.000009);
            else
                exp = 0.17;

            return Math.Pow(frenteLoteValorar / frenteLoteTipo, exp);
        }

        /// <summary>
        /// Calcula el factor de frente para zonas rurales.
        /// Reemplaza: CalcularFactorFrenteRural()
        /// </summary>
        public static double FactorFrenteRural(
            double frenteLoteTipo, double frenteLoteValorar)
        {
            return Math.Exp((frenteLoteValorar - frenteLoteTipo) * 0.000125);
        }

        // ===================================================================
        //  FACTOR DE REGULARIDAD
        // ===================================================================

        /// <summary>
        /// Calcula el factor de regularidad del lote.
        /// Reemplaza: CalcularRegularidad()
        /// </summary>
        public static double FactorRegularidad(
            double areaLoteTipo,
            double areaLoteValorar,
            double regularidadLoteTipo,
            double regularidadLoteValorar)
        {
            double x = ExponencialRegularidad(areaLoteValorar);
            double y = ExponencialRegularidad(areaLoteTipo);

            double numerador = Math.Pow(regularidadLoteValorar, x);
            double denominador = Math.Pow(regularidadLoteTipo, y);

            return denominador == 0 ? 0 : numerador / denominador;
        }

        // ===================================================================
        //  FACTOR DE PENDIENTE
        // ===================================================================

        /// <summary>
        /// Calcula el factor de pendiente para zonas rurales.
        /// Reemplaza: CalcularPendiente()
        /// </summary>
        public static double FactorPendiente(
            double pendienteLoteTipo, double pendienteLoteValorar)
        {
            return Math.Exp((pendienteLoteTipo - pendienteLoteValorar) / 78);
        }

        /// <summary>
        /// Calcula el factor de pendiente para zonas urbanas (con techo en 25).
        /// Reemplaza: CalcularPendienteUrbano()
        /// </summary>
        public static double FactorPendienteUrbano(
            double pendienteLoteTipo, double pendienteLoteValorar)
        {
            double factor = Math.Exp(
                (pendienteLoteTipo - pendienteLoteValorar) / 78);

            return factor > 25 ? 25 : factor;
        }

        // ===================================================================
        //  FACTOR DE NIVEL
        // ===================================================================

        /// <summary>
        /// Calcula el factor de nivel del lote.
        /// Reemplaza: CalcularNivel()
        /// </summary>
        public static double FactorNivel(
            double nivelLoteValorar, double nivelLoteTipo)
        {
            double k1 = ConstanteNivel(nivelLoteValorar);
            double k2 = ConstanteNivel(nivelLoteTipo);

            return Math.Exp(
                (k1 * nivelLoteValorar) - (k2 * nivelLoteTipo));
        }

        // ===================================================================
        //  FACTOR DE TIPO DE VÍA
        // ===================================================================

        /// <summary>
        /// Calcula el factor del tipo de vía.
        /// Reemplaza: CalcularFactorTipoVia()
        /// Nota: el coeficiente cambió de 0.0646 a 0.06646 en 2023.
        /// </summary>
        public static double FactorTipoVia(
            double viaLoteTipo, double viaLoteValorar)
        {
            return Math.Exp((viaLoteTipo - viaLoteValorar) * 0.06646);
        }

        // ===================================================================
        //  FACTOR DE UBICACIÓN
        // ===================================================================

        /// <summary>
        /// Calcula el factor de ubicación en manzana.
        /// Reemplaza: CalcularFactorUbicacion()
        /// </summary>
        /// <param name="tipo">"C" = Comercial, cualquier otro = Residencial</param>
        public static double FactorUbicacion(
            int ubicacionLoteTipo,
            int ubicacionLoteValorar,
            double areaLoteTipo,
            double areaLoteValorar,
            string tipo)
        {
            double k = tipo == "C" ? -0.111 : -0.0255;

            double factor = Math.Exp(
                k * (ubicacionLoteValorar - ubicacionLoteTipo));

            // Ajuste proporcional cuando el lote a valorar es mayor
            // y la ubicación del tipo es mejor
            if (areaLoteValorar > areaLoteTipo &&
                ubicacionLoteValorar < ubicacionLoteTipo)
            {
                factor = ((factor - 1) * (areaLoteTipo / areaLoteValorar)) + 1;
            }

            return factor;
        }

        // ===================================================================
        //  FACTOR DE CAPACIDAD DE USO DE SUELO
        // ===================================================================

        /// <summary>
        /// Calcula el factor de capacidad de uso de suelo.
        /// Reemplaza: CalcularFactorCapacidadUsoSuelo()
        /// </summary>
        public static double FactorCapacidadUsoSuelo(
            double sueloFincaValorar, double sueloFincaTipo)
        {
            return Math.Exp(
                (sueloFincaValorar - sueloFincaTipo) * -0.112);
        }

        // ===================================================================
        //  FACTOR DE HIDROLOGÍA
        // ===================================================================

        /// <summary>
        /// Calcula el factor de hidrología.
        /// Reemplaza: CalcularFactorHidrologia()
        /// </summary>
        public static double FactorHidrologia(
            double hidrologiaLoteValorar, double hidrologiaLoteTipo)
        {
            return Math.Exp(
                (hidrologiaLoteValorar - hidrologiaLoteTipo) * -0.175);
        }

        // ===================================================================
        //  FACTORES DE SERVICIOS
        // ===================================================================

        /// <summary>
        /// Calcula el factor de Servicios 1 para zonas urbanas.
        /// Reemplaza: CalcularFactorServicios1Urbano()
        /// </summary>
        public static double FactorServicios1Urbano(
            double servicios1LoteValorar, double servicios1LoteTipo)
        {
            return Math.Exp(
                (servicios1LoteValorar - servicios1LoteTipo) * 0.03);
        }

        /// <summary>
        /// Calcula el factor de Servicios 2 (aplica a todas las zonas).
        /// Reemplaza: CalcularFactorServicios2()
        /// </summary>
        public static double FactorServicios2(
            double servicios2LoteValorar, double servicios2LoteTipo)
        {
            return Math.Exp(
                (servicios2LoteValorar - servicios2LoteTipo) * 0.03);
        }

        // ===================================================================
        //  ESTADÍSTICA — para la hoja de cálculo de muestras
        // ===================================================================

        /// <summary>
        /// Calcula el promedio de un arreglo de valores ajustados.
        /// Reemplaza: CalcularPromedio()
        /// </summary>
        public static double Promedio(double[] valores)
        {
            if (valores == null || valores.Length == 0) return 0;
            return valores.Average();
        }

        /// <summary>
        /// Calcula la desviación estándar muestral (n-1).
        /// Reemplaza: CalcularDesviacionEstandar()
        /// </summary>
        public static double DesviacionEstandar(double[] valores)
        {
            if (valores == null || valores.Length < 2) return 0;

            double avg = valores.Average();
            double sumCuadrados = valores.Sum(v => Math.Pow(v - avg, 2));
            return Math.Sqrt(sumCuadrados / (valores.Length - 1));
        }

        /// <summary>
        /// Devuelve el coeficiente de variación (DesviacionEstandar / Promedio).
        /// Era calculado inline en el código legacy — ahora tiene su propio método.
        /// </summary>
        public static double CoeficienteVariacion(double[] valores)
        {
            double prom = Promedio(valores);
            return prom == 0 ? 0 : DesviacionEstandar(valores) / prom;
        }

        /// <summary>
        /// Devuelve el valor mínimo positivo del arreglo.
        /// Reemplaza: ObtenerLimiteInferior()
        /// CAMBIO: usa LINQ en vez del loop manual — más claro y menos propenso a bugs.
        /// </summary>
        public static double LimiteInferior(double[] valores)
        {
            if (valores == null || valores.Length == 0) return 0;

            // El legacy ignoraba valores <= 0 — mantenemos ese comportamiento
            var positivos = valores.Where(v => v > 0).ToArray();
            return positivos.Length == 0 ? 0 : positivos.Min();
        }

        /// <summary>
        /// Devuelve el valor máximo positivo del arreglo.
        /// Reemplaza: ObtenerLimiteSuperior()
        /// </summary>
        public static double LimiteSuperior(double[] valores)
        {
            if (valores == null || valores.Length == 0) return 0;

            var positivos = valores.Where(v => v > 0).ToArray();
            return positivos.Length == 0 ? 0 : positivos.Max();
        }

        // ===================================================================
        //  HELPERS PRIVADOS
        //  Antes eran public en Conexion.cs — los bajamos a private porque
        //  son detalles de implementación, no parte de la API del servicio.
        // ===================================================================

        /// <summary>
        /// Calcula el exponente para el factor de área según tramos.
        /// Antes: CalcularExponencial() — public en Conexion.cs
        /// </summary>
        private static double ExponencialArea(double area)
        {
            if (area < 30_000)
                return 0.33;
            if (area <= 100_000)
                return 0.364 - (0.00000113 * area);

            return 0.275 - (0.00000025 * area);
        }

        /// <summary>
        /// Calcula el exponente para el factor de regularidad según tramos.
        /// Antes: CalcularExponencialRegularidad() — public en Conexion.cs
        /// </summary>
        private static double ExponencialRegularidad(double area)
        {
            if (area < 500) return 0.50;
            if (area < 1_500) return 0.33;
            if (area < 50_000) return 0.25;
            if (area < 200_000) return 0.15;

            return 0.10;
        }

        /// <summary>
        /// Devuelve la constante k para el cálculo de nivel.
        /// Antes: ObtenerConstanteNivel() — public en Conexion.cs
        /// </summary>
        private static double ConstanteNivel(double nivel)
        {
            return nivel < 0 ? -0.05 : -0.03;
        }
    }
}