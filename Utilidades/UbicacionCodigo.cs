using System;

namespace ONT_Hacienda_Pro.Core
{
    /// <summary>
    /// Normaliza los códigos geográficos de ubicación para que funcionen con las DOS
    /// tablas Distritos que usa el cliente indistintamente:
    ///
    ///   - "ONT"/legacy: los combos entregan SEGMENTOS puros
    ///                   (COD_PROV="7", COD_CANT="04", COD_DIST="02").
    ///   - "nueva":      los combos entregan códigos ACUMULATIVOS/jerárquicos
    ///                   (CÓDIGO_PRO=6, CÓDIGO_CAN=prov+cant="601",
    ///                    CÓDIGO_DTA=prov+cant+dist="60103").
    ///
    /// El resto del sistema espera SIEMPRE segmentos puros:
    ///   - MuestrasCampo/Final guardan CODIGO_PROVINCIA (1 díg), CODIGO_CANTON (2 díg),
    ///     CODIGO_DISTRITO (2 díg) como segmentos.
    ///   - ZonasHomogeneas guarda CODIGO_PRO/CODIGO_CAN/CODIGO_DIS como segmentos y
    ///     CONCATENAD = prov(1)+cant(2)+dist(2) = 5 chars (confirmado con la clienta).
    ///
    /// En Costa Rica la provincia es 1 díg (1–7) y cantón/distrito nunca pasan de 2 díg,
    /// así que tomar los "últimos 2 dígitos" aísla el segmento de forma determinística.
    /// Todas las operaciones son idempotentes para la tabla ONT (ya viene como segmentos).
    /// </summary>
    public static class UbicacionCodigo
    {
        /// <summary>Provincia como 1 díg sin cero-relleno ("06"→"6", "6"→"6").</summary>
        public static string Provincia(string codProv)
        {
            string s = (codProv ?? "").Trim();
            return int.TryParse(s, out int n) ? n.ToString() : s;
        }

        /// <summary>
        /// Segmento de 2 díg (cantón o distrito): toma los últimos 2 dígitos del código
        /// recibido y los normaliza con cero-relleno.
        /// "601"→"01", "60103"→"03", "04"→"04", "4"→"04", ""→"".
        /// </summary>
        public static string Segmento(string codigo)
        {
            string s = (codigo ?? "").Trim();
            if (s.Length == 0) return s;
            if (s.Length > 2) s = s.Substring(s.Length - 2);
            return int.TryParse(s, out int n) ? n.ToString("D2") : s.PadLeft(2, '0');
        }

        /// <summary>
        /// Concatenado canónico prov(1)+cant(2)+dist(2) = 5 chars (formato CONCATENAD de
        /// ZonasHomogeneas y clave de búsqueda de muestras). Si falta cantón/distrito
        /// devuelve la porción disponible (1 o 3 chars), igual que el legacy
        /// ObtenerMuestrasFinal (que ramificaba por Length 5 / 3).
        /// </summary>
        public static string Concatenado(string codProv, string codCant, string codDist)
        {
            string p = Provincia(codProv);
            if (string.IsNullOrEmpty(p)) return "";

            string c = string.IsNullOrWhiteSpace(codCant) ? "" : Segmento(codCant);
            if (c.Length == 0) return p;

            string d = string.IsNullOrWhiteSpace(codDist) ? "" : Segmento(codDist);
            return d.Length == 0 ? p + c : p + c + d;
        }
    }
}
