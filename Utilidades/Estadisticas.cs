using System;
using System.Linq;

namespace ONT_Hacienda_Pro.Utilidades
{
    internal static class Estadisticas
    {
        public static double Promedio(double[] v) =>
            v.Length > 0 ? v.Average() : 0;

        public static double DesviacionEstandar(double[] v)
        {
            if (v.Length < 2) return 0;
            double avg = v.Average();
            double sum = v.Sum(d => Math.Pow(d - avg, 2));
            return Math.Sqrt(sum / (v.Length - 1));
        }

        public static double CoeficienteVariacion(double[] v)
        {
            double p = Promedio(v);
            return p != 0 ? DesviacionEstandar(v) / p : 0;
        }

        public static double[] CargarRangos(int cantClases, double intervalo, int tamano, double min, double max)
        {
            // Genera cantClases+1 bordes: [min, min+intervalo, ..., max].
            // El legacy itera `i <= cantidadClases` (PostProceso.cs:2437) — sin este +1
            // el último bin no llega al máximo y se pierden registros del extremo superior.
            var r = new double[tamano];
            for (int i = 0; i <= cantClases && i < tamano; i++)
                r[i] = i == 0 ? min : r[i - 1] + intervalo;

            // Fijar el ÚLTIMO borde exactamente al máximo. La suma repetida de `intervalo`
            // acumula error de punto flotante cuando el intervalo no es exacto en binario
            // (p.ej. frentes con intervalo 15.6 → borde ≈ 159.9999…), y entonces el valor
            // máximo no satisface `v <= rango` en CalcularFrecuencia y queda sin contar.
            // Áreas no lo notaban porque su intervalo (x.5) sí es exacto en binario.
            int ultimo = Math.Min(cantClases, tamano - 1);
            if (ultimo >= 0) r[ultimo] = max;

            return r;
        }

        public static int[] CalcularFrecuencia(double[] valores, double[] rangos)
        {
            // Réplica de la función FREQUENCY de Excel (planilla DF del cliente),
            // idéntica al legacy corregido (PostProceso.cs:2491):
            //  - freq[0] = cantidad de valores <= rangos[0]  (= valor mínimo)
            //  - freq[i] = cantidad de valores en (rangos[i-1], rangos[i]]  para i >= 1
            // El límite superior inclusivo (<=) en TODOS los bins hace que el valor
            // máximo exacto se cuente en su última clase real. No se usa un caso
            // especial "último índice" porque rangos viene relleno con ceros tras los
            // N+1 bordes reales: esos bins (0, 0] nunca atrapan nada (los valores 0 se
            // descartan), así que el máximo cae en su borde correcto y no en el relleno.
            var freq = new int[rangos.Length];

            foreach (double v in valores)
            {
                if (v == 0) continue; // valores de relleno (ceros)

                // Primer bin: valores menores o iguales al mínimo.
                if (v <= rangos[0])
                {
                    freq[0]++;
                    continue;
                }

                // Bins siguientes: intervalo (rangos[i-1], rangos[i]].
                for (int i = 1; i < rangos.Length; i++)
                {
                    if (v > rangos[i - 1] && v <= rangos[i])
                    {
                        freq[i]++;
                        break;
                    }
                }
            }

            return freq;
        }

        public static double[] FiltrarRango(double[] valores, double min, double max) =>
            valores.Where(v => v >= min && v <= max && v != 0).OrderBy(v => v).ToArray();
    }
}
