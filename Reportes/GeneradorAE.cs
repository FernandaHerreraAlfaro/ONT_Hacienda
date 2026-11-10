using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Reportes
{
    // =====================================================================
    //  Genera el reporte AE ("Análisis Estadístico / Valores con factores
    //  de ajuste") escribiendo el .xlsx (OOXML) a mano, igual que GeneradorDF.
    //
    //  Por qué OOXML y no RDLC (Report6/6U): la referencia del cliente es
    //  una hoja con FÓRMULAS de Excel vivas (factores de área, frente,
    //  regularidad, ..., y AVERAGE/STDEV/MIN/MAX/COUNT). RDLC.Render("Excel")
    //  solo escribe valores estáticos, nunca fórmulas. Ver
    //  [[reportes-netcore-arrays-closedxml]].
    //
    //  Salida = un libro con DOS hojas (réplica de AE-...R03U03.xlsx):
    //    - Hoja rural   "<dist>-R03"  (cols A-V)
    //    - Hoja urbana  "<dist>-U03"  (cols A-Z)
    //  Las celdas de factores y estadísticos llevan <f> (fórmula); el libro
    //  se marca fullCalcOnLoad para que Excel las evalúe al abrir.
    // =====================================================================
    public static class GeneradorAE
    {
        // ---- Índices de estilo (ver StylesXml) ----
        private const int S_NORMAL = 0;
        private const int S_BOLD   = 1;
        private const int S_MILES  = 2;   // #,##0
        private const int S_MILES2 = 3;   // #,##0.00

        // =================================================================
        //  DTOs de entrada
        // =================================================================
        public sealed class FilaAE
        {
            public string TipoMuestra;        // col A (5=oferta, 8=criterio pericial)
            public string IdOferta;           // col B (NumeroMuestra)
            public string TipoLote;           // col C ("R"/"U")
            public string UsoInmueble;        // urbano col D ("R"/"C"/"I")
            public double Area, Frente, Regularidad, Pendiente, Nivel;
            public double Via, Servicios1, Servicios2, ClaseSuelo, Hidrologia, Ubicacion;
            public double ValorInvestigacion; // valor de investigación (ValorUnitario20)
        }

        public sealed class BloqueAE
        {
            public bool   Presente;           // hay Lote Tipo guardado para este tipo
            public bool   EsUrbano;
            public string Zona = "";          // p.ej. "613-01-R03"
            // Encabezado (Lote Tipo) — fila 2
            public double Area, Frente, Regularidad, Pendiente, Nivel;
            public double Via, Servicios1, Servicios2, ClaseSuelo, Hidrologia, Ubicacion;
            public double Valor, ValorAnterior;
            public string Residencial = "", Comercio = "";
            public string Observaciones = "";
            public List<FilaAE> Muestras = new List<FilaAE>();
        }

        public sealed class DatosAE
        {
            public BloqueAE Rural  = new BloqueAE { EsUrbano = false };
            public BloqueAE Urbano = new BloqueAE { EsUrbano = true };
        }

        // =================================================================
        //  Modelo de celda
        // =================================================================
        private sealed class Celda
        {
            public int Fila, Col, Estilo;
            public bool EsNumero;
            public double Numero;
            public string Texto;
            public string Formula;   // sin "="; si != null se emite <f>
        }

        // =================================================================
        //  API pública
        // =================================================================
        public static byte[] Generar(DatosAE d)
        {
            var hojaRural  = ConstruirHoja(d.Rural);
            var hojaUrbana = ConstruirHoja(d.Urbano);

            string nombreR = LimpiarNombreHoja(string.IsNullOrWhiteSpace(d.Rural.Zona)  ? "Rural"  : d.Rural.Zona);
            string nombreU = LimpiarNombreHoja(string.IsNullOrWhiteSpace(d.Urbano.Zona) ? "Urbano" : d.Urbano.Zona);

            return EscribirXlsx(new[]
            {
                (nombreR, hojaRural),
                (nombreU, hojaUrbana)
            });
        }

        // =================================================================
        //  Construcción de una hoja (rural o urbana)
        // =================================================================
        private static List<Celda> ConstruirHoja(BloqueAE b)
        {
            var celdas = new List<Celda>();
            if (b.EsUrbano) ConstruirHojaUrbana(b, celdas);
            else            ConstruirHojaRural(b, celdas);
            return celdas;
        }

        // -----------------------------------------------------------------
        //  RURAL  (cols: A=1 .. V=22)
        // -----------------------------------------------------------------
        private static void ConstruirHojaRural(BloqueAE b, List<Celda> celdas)
        {
            void Txt(int f, int c, string t, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, Texto = t ?? "", Estilo = s });
            void Num(int f, int c, double v, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, EsNumero = true, Numero = v, Estilo = s });
            void Fml(int f, int c, string formula, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, Formula = formula, Estilo = s });

            // Fila 1 — encabezados Lote Tipo
            Txt(1, 1, "LOTE TIPO", S_BOLD);
            Txt(1, 3, "ZONA", S_BOLD);            Txt(1, 4, "AREA LOTE ", S_BOLD);
            Txt(1, 5, "FRENTE LOTE ", S_BOLD);    Txt(1, 6, "REGULARIDAD", S_BOLD);
            Txt(1, 7, "PENDIENTE", S_BOLD);       Txt(1, 8, "TIPO DE VIA", S_BOLD);
            Txt(1, 9, "SERVICIOS 2", S_BOLD);     Txt(1, 10, "CLASE DE SUELO", S_BOLD);
            Txt(1, 11, "HIDROLOGIA", S_BOLD);     Txt(1, 12, "TIPO DE RESIDENCIAL", S_BOLD);
            Txt(1, 13, "TIPO DE COMERCIO / INDUSTRIA", S_BOLD);
            Txt(1, 14, "VALOR LOTE TIPO", S_BOLD); Txt(1, 15, "VALOR ANTERIOR", S_BOLD);

            // Fila 2 — valores Lote Tipo
            if (b.Presente)
            {
                Txt(2, 3, b.Zona, S_BOLD);
                Num(2, 4, b.Area, S_MILES);   Num(2, 5, b.Frente, S_MILES2);
                Num(2, 6, b.Regularidad);     Num(2, 7, b.Pendiente);
                Num(2, 8, b.Via);             Num(2, 9, b.Servicios2);
                Num(2, 10, b.ClaseSuelo);     Num(2, 11, b.Hidrologia);
                if (!string.IsNullOrWhiteSpace(b.Residencial)) Txt(2, 12, b.Residencial, S_NORMAL);
                if (!string.IsNullOrWhiteSpace(b.Comercio))    Txt(2, 13, b.Comercio, S_NORMAL);
                Num(2, 14, b.Valor, S_MILES);
                if (b.ValorAnterior != 0) Num(2, 15, b.ValorAnterior, S_MILES);
            }

            // Fila 4 — encabezados de muestras
            Txt(4, 1, "MUESTRAS", S_BOLD);   Txt(4, 2, "ID OFERTA", S_BOLD);
            Txt(4, 3, "TIPO DE LOTE A VALORAR (R o U)", S_BOLD);
            Txt(4, 4, "AREA ", S_BOLD);      Txt(4, 5, "FRENTE", S_BOLD);
            Txt(4, 6, "REG", S_BOLD);        Txt(4, 7, "%", S_BOLD);
            Txt(4, 8, "VIA", S_BOLD);        Txt(4, 9, "S- 2", S_BOLD);
            Txt(4, 10, "CLASE DE SUELO", S_BOLD); Txt(4, 11, "HIDROLOGIA", S_BOLD);
            Txt(4, 12, "VALOR DE INVESTIGACION TERRENO", S_BOLD);
            Txt(4, 13, "FACTOR DE AJUSTE TOTAL", S_BOLD); Txt(4, 14, "VALOR AJUSTADO", S_BOLD);
            Txt(4, 15, "FACTOR DE AREA", S_BOLD);  Txt(4, 16, "FATOR DE FRENTE", S_BOLD);
            Txt(4, 17, "FACTOR DE REGULARIDAD", S_BOLD); Txt(4, 18, "FACTOR DE PENDIENTE", S_BOLD);
            Txt(4, 19, "FACTOR DE TIPO DE VIA", S_BOLD); Txt(4, 20, "FACTOR DE SERVICIOS 2", S_BOLD);
            Txt(4, 21, "FACTOR DE CLASE DE SUELO", S_BOLD); Txt(4, 22, "FACTOR DE HIDROLOGIA", S_BOLD);

            // Filas 5.. — muestras + fórmulas de factores
            int r = 5;
            foreach (var m in b.Muestras)
            {
                Txt(r, 1, m.TipoMuestra);  Txt(r, 2, m.IdOferta);  Txt(r, 3, m.TipoLote);
                Num(r, 4, m.Area, S_MILES);   Num(r, 5, m.Frente, S_MILES2);
                Num(r, 6, m.Regularidad);     Num(r, 7, m.Pendiente);
                Num(r, 8, m.Via);             Num(r, 9, m.Servicios2);
                Num(r, 10, m.ClaseSuelo);     Num(r, 11, m.Hidrologia);
                Num(r, 12, m.ValorInvestigacion, S_MILES);

                Fml(r, 13, R("$O@R@*$P@R@*$Q@R@*$R@R@*$S@R@*$T@R@*$U@R@*$V@R@", r), S_MILES2);
                Fml(r, 14, R("+L@R@*M@R@", r), S_MILES);
                Fml(r, 15, R(FO_RURAL, r), S_MILES2);
                Fml(r, 16, R(FP_RURAL, r), S_MILES2);
                Fml(r, 17, R(FQ_RURAL, r), S_MILES2);
                Fml(r, 18, R("EXP((($G@R@-$G$2)/78))", r), S_MILES2);            // pendiente: (muestra-tipo)/78
                Fml(r, 19, R("EXP(($H@R@-$H$2)*0.06646)", r), S_MILES2);         // vía: (muestra-tipo)*0.06646
                Fml(r, 20, R("EXP(($I$2-$I@R@)*0.03)", r), S_MILES2);            // servicios2: (tipo-muestra)*0.03
                Fml(r, 21, R(FU_RURAL, r), S_MILES2);
                Fml(r, 22, R(FV_RURAL, r), S_MILES2);
                r++;
            }

            // Estadísticos (col N=14, etiquetas col L=12) — solo si hay muestras
            if (b.Muestras.Count > 0)
            {
                int last = 4 + b.Muestras.Count;
                string rng = $"N5:N{last}";
                int f = last + 1;
                Txt(f,   12, "PROMEDIO", S_BOLD);              Fml(f,   14, $"AVERAGE({rng})", S_MILES);
                Txt(f+1, 12, "DESVIACION ESTANDAR", S_BOLD);   Fml(f+1, 14, $"STDEV({rng})", S_MILES);
                Txt(f+2, 12, "COEFICIENTE DE VARIACION", S_BOLD); Fml(f+2, 14, $"N{f+1}/N{f}");
                Txt(f+2,  1, "Observaciones:", S_BOLD);
                if (!string.IsNullOrWhiteSpace(b.Observaciones)) Txt(f+2, 4, b.Observaciones);
                Txt(f+3, 12, "LIMITE INFERIOR", S_BOLD);       Fml(f+3, 14, $"MIN({rng})", S_MILES);
                Txt(f+4, 12, "LIMITE SUPERIOR", S_BOLD);       Fml(f+4, 14, $"MAX({rng})", S_MILES);
                Txt(f+5, 12, "CANTIDAD DE DATOS", S_BOLD);     Fml(f+5, 14, $"COUNT({rng})");
                Txt(f+6, 12, "VALOR ADOPTADO", S_BOLD);        Num(f+6, 14, b.Valor, S_MILES);
            }
        }

        // -----------------------------------------------------------------
        //  URBANO  (cols: A=1 .. Z=26)
        // -----------------------------------------------------------------
        private static void ConstruirHojaUrbana(BloqueAE b, List<Celda> celdas)
        {
            void Txt(int f, int c, string t, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, Texto = t ?? "", Estilo = s });
            void Num(int f, int c, double v, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, EsNumero = true, Numero = v, Estilo = s });
            void Fml(int f, int c, string formula, int s = S_NORMAL) => celdas.Add(new Celda { Fila = f, Col = c, Formula = formula, Estilo = s });

            // Fila 1 — encabezados Lote Tipo
            Txt(1, 1, "LOTE TIPO", S_BOLD);
            Txt(1, 4, "ZONA", S_BOLD);            Txt(1, 5, "AREA LOTE ", S_BOLD);
            Txt(1, 6, "FRENTE LOTE ", S_BOLD);    Txt(1, 7, "REGULARIDAD", S_BOLD);
            Txt(1, 8, "PENDIENTE", S_BOLD);       Txt(1, 9, "NIVEL", S_BOLD);
            Txt(1, 10, "TIPO DE VIA", S_BOLD);    Txt(1, 11, "SERVICIOS 1", S_BOLD);
            Txt(1, 12, "SERVICIOS 2", S_BOLD);    Txt(1, 13, "UBICACION", S_BOLD);
            Txt(1, 14, "TIPO DE RESIDENCIAL", S_BOLD);
            Txt(1, 15, "TIPO DE COMERCIO / INDUSTRIA", S_BOLD);
            Txt(1, 16, "VALOR LOTE TIPO", S_BOLD); Txt(1, 17, "VALOR ANTERIOR", S_BOLD);

            // Fila 2 — valores Lote Tipo
            if (b.Presente)
            {
                Txt(2, 4, b.Zona, S_BOLD);
                Num(2, 5, b.Area, S_MILES);   Num(2, 6, b.Frente, S_MILES2);
                Num(2, 7, b.Regularidad);     Num(2, 8, b.Pendiente);
                Num(2, 9, b.Nivel);           Num(2, 10, b.Via);
                Num(2, 11, b.Servicios1);     Num(2, 12, b.Servicios2);
                Num(2, 13, b.Ubicacion);
                if (!string.IsNullOrWhiteSpace(b.Residencial)) Txt(2, 14, b.Residencial, S_NORMAL);
                if (!string.IsNullOrWhiteSpace(b.Comercio))    Txt(2, 15, b.Comercio, S_NORMAL);
                Num(2, 16, b.Valor, S_MILES);
                if (b.ValorAnterior != 0) Num(2, 17, b.ValorAnterior, S_MILES);
            }

            // Fila 4 — encabezados de muestras
            Txt(4, 1, "MUESTRAS", S_BOLD);   Txt(4, 2, "ID OFERTA", S_BOLD);
            Txt(4, 3, "TIPO DE LOTE A VALORAR (R o U)", S_BOLD);
            Txt(4, 4, "RESIDENCIAL O COMERCIAL \n(R o C)", S_BOLD);
            Txt(4, 5, "AREA ", S_BOLD);      Txt(4, 6, "FRENTE", S_BOLD);
            Txt(4, 7, "REG", S_BOLD);        Txt(4, 8, "%", S_BOLD);
            Txt(4, 9, "NIVEL", S_BOLD);      Txt(4, 10, "VIA", S_BOLD);
            Txt(4, 11, "S- 1", S_BOLD);      Txt(4, 12, "S- 2", S_BOLD);
            Txt(4, 13, "UBIC", S_BOLD);      Txt(4, 14, "VALOR DE INVESTIGACION TERRENO", S_BOLD);
            Txt(4, 15, "FACTOR DE AJUSTE TOTAL", S_BOLD); Txt(4, 16, "VALOR AJUSTADO", S_BOLD);
            Txt(4, 17, "FACTOR DE AREA", S_BOLD);  Txt(4, 18, "FACTOR DE AREA AJUSTADO", S_BOLD);
            Txt(4, 19, "FACTOR DE FRENTE", S_BOLD); Txt(4, 20, "FACTOR DE REGULARIDAD", S_BOLD);
            Txt(4, 21, "FACTOR DE PENDIENTE", S_BOLD); Txt(4, 22, "FACTOR DE NIVEL", S_BOLD);
            Txt(4, 23, "FACTOR DE TIPO DE VIA", S_BOLD); Txt(4, 24, "FACTOR DE SERVICIOS 1", S_BOLD);
            Txt(4, 25, "FACTOR DE SERVICIOS 2", S_BOLD); Txt(4, 26, "FACTOR DE UBICACION", S_BOLD);

            // Filas 5.. — muestras + fórmulas
            int r = 5;
            foreach (var m in b.Muestras)
            {
                Txt(r, 1, m.TipoMuestra);  Txt(r, 2, m.IdOferta);  Txt(r, 3, m.TipoLote);
                Txt(r, 4, m.UsoInmueble);
                Num(r, 5, m.Area, S_MILES);   Num(r, 6, m.Frente, S_MILES2);
                Num(r, 7, m.Regularidad);     Num(r, 8, m.Pendiente);
                Num(r, 9, m.Nivel);           Num(r, 10, m.Via);
                Num(r, 11, m.Servicios1);     Num(r, 12, m.Servicios2);
                Num(r, 13, m.Ubicacion);      Num(r, 14, m.ValorInvestigacion, S_MILES);

                Fml(r, 15, R("$Q@R@*$S@R@*$T@R@*$U@R@*$V@R@*$W@R@*$X@R@*$Y@R@*$Z@R@", r), S_MILES2);
                Fml(r, 16, R("$N@R@*$O@R@", r), S_MILES);
                Fml(r, 17, R(FQ_URB, r), S_MILES2);
                // Área ajustado: tope 1.2 cuando factor>1.2 Y el lote tipo es más chico
                // que la muestra (legacy: areaValorar<areaTipo → lote<muestra).
                Fml(r, 18, R("IF(AND($Q@R@>1.2,$E$2<$E@R@),1.2,$Q@R@)", r), S_MILES2);
                Fml(r, 19, R(FS_URB, r), S_MILES2);
                Fml(r, 20, R(FT_URB, r), S_MILES2);
                // Pendiente urbano: EXP((muestra-tipo)/78) con tope de FACTOR en 25 (legacy).
                Fml(r, 21, R("IF(EXP(($H@R@-$H$2)/78)>25,25,EXP(($H@R@-$H$2)/78))", r), S_MILES2);
                Fml(r, 22, R(FV_URB, r), S_MILES2);
                Fml(r, 23, R("EXP(($J@R@-$J$2)*0.06646)", r), S_MILES2);           // vía: (muestra-tipo)*0.06646
                Fml(r, 24, R("IF($C@R@=\"U\",(EXP(($K$2-$K@R@)*0.03)),1)", r), S_MILES2); // serv1: (tipo-muestra)*0.03
                Fml(r, 25, R("EXP(($L$2-$L@R@)*0.03)", r), S_MILES2);              // serv2: (tipo-muestra)*0.03
                Fml(r, 26, R(FZ_URB, r), S_MILES2);
                r++;
            }

            // Estadísticos (col P=16, etiquetas col N=14)
            if (b.Muestras.Count > 0)
            {
                int last = 4 + b.Muestras.Count;
                string rng = $"P5:P{last}";
                int f = last + 1;
                Txt(f,   14, "PROMEDIO", S_BOLD);              Fml(f,   16, $"AVERAGE({rng})", S_MILES);
                Txt(f+1, 14, "DESVIACION ESTANDAR", S_BOLD);   Fml(f+1, 16, $"STDEV({rng})", S_MILES);
                Txt(f+2, 14, "COEFICIENTE DE VARIACION", S_BOLD); Fml(f+2, 16, $"P{f+1}/P{f}");
                Txt(f+2,  1, "Observaciones:", S_BOLD);
                if (!string.IsNullOrWhiteSpace(b.Observaciones)) Txt(f+2, 4, b.Observaciones);
                Txt(f+3, 14, "LIMITE INFERIOR", S_BOLD);       Fml(f+3, 16, $"MIN({rng})", S_MILES);
                Txt(f+4, 14, "LIMITE SUPERIOR", S_BOLD);       Fml(f+4, 16, $"MAX({rng})", S_MILES);
                Txt(f+5, 14, "CANTIDAD DE DATOS", S_BOLD);     Fml(f+5, 16, $"COUNT({rng})");
                Txt(f+6, 14, "VALOR ADOPTADO", S_BOLD);        Num(f+6, 16, b.Valor, S_MILES);
            }
        }

        // Reemplaza el token @R@ por el número de fila en una plantilla de fórmula.
        private static string R(string plantilla, int fila) => plantilla.Replace("@R@", fila.ToString(CultureInfo.InvariantCulture));

        // =================================================================
        //  Plantillas de fórmulas — MODELO DEL LEGACY = referencia del cliente
        //  (que resultó CORRECTA: factor = f(muestra, lote), la muestra @R@
        //  respecto al Lote Tipo fila 2). Sólo se ajustan 2 coeficientes al
        //  legacy 2023: área rural usa +0.0063 (la referencia tenía -0.0063) y
        //  la vía usa 0.06646 (referencia 0.0646). @R@ = fila muestra; $X$2 = Lote Tipo.
        // =================================================================
        // ---- Rural ----
        // Área rural: POWER(muestra/tipo, exp) con +0.0063 (legacy).
        private const string FO_RURAL =
            "IF($C@R@=\"R\",(POWER(($D@R@/$D$2),(IF(($D@R@/$D$2)<=1,0.15,IF(AND(($D@R@/$D$2)>1,($D@R@/$D$2)<=12),(0.15+(0.0063*($D@R@/$D$2))),POWER(12,0.074)))))),\"ERROR\")";
        private const string FP_RURAL =
            "IF($C@R@=\"R\",EXP(($E$2-E@R@)*0.000125),\" RURAL?\")";
        private const string FQ_RURAL =
            "(POWER($F$2,(IF(AND($D$2>0,$D$2<500),0.5,IF(AND($D$2>=500,$D$2<1500),0.33,IF(AND($D$2>=1500,$D$2<50000),0.25,IF(AND($D$2>=50000,$D$2<200000),0.15,IF($D$2>=200000,0.1,\"DATOS NO COHERENTES\"))))))))/(POWER($F@R@,(IF(AND($D@R@>0,$D@R@<500),0.5,IF(AND($D@R@>=500,$D@R@<1500),0.33,IF(AND($D@R@>=1500,$D@R@<50000),0.25,IF(AND($D@R@>=50000,$D@R@<200000),0.15,IF($D@R@>=200000,0.1,\"DATOS NO COHERENTES\"))))))))";
        private const string FU_RURAL =
            "IF($C@R@=\"R\",IF(OR($J$2<1,$J@R@<1),\"ERROR\",EXP(($J$2-$J@R@)*-0.112)),\"error\")";
        private const string FV_RURAL =
            "IF($C@R@=\"R\",IF(OR($K$2<1,$K@R@<1),\"ERROR\",EXP(($K$2-$K@R@)*-0.175)),\"error\")";

        // ---- Urbano ----
        private const string FQ_URB =
            "IF($C@R@=\"U\",POWER($E@R@,IF($E$2<30000,0.33,IF(AND($E$2>=30000,$E$2<=100000),(0.364-(0.00000113*$E$2)),(0.275-(0.00000025*$E$2)))))/POWER($E$2,IF($E@R@<30000,0.33,IF(AND($E@R@>=30000,$E@R@<=100000),(0.364-(0.00000113*$E@R@)),(0.275-(0.00000025*$E@R@))))),\"EL LOTE ES URBANO O RURAL?\")";
        private const string FS_URB =
            "IF($C@R@=\"U\",POWER(($F$2/F@R@),(IF((IF($F$2>F@R@,$F$2,F@R@))<=30,0.25,IF(AND(IF($F$2>F@R@,$F$2,F@R@)>30,IF($F$2>F@R@,$F$2,F@R@)<=200),(0.2585-(0.0003*IF($F$2>F@R@,$F$2,F@R@))),IF(AND(IF($F$2>F@R@,$F$2,F@R@)>200,IF($F$2>F@R@,$F$2,F@R@)<=480),0.215-(0.000009*IF($F$2>F@R@,$F$2,F@R@)),0.17))))),\"error\")";
        private const string FT_URB =
            "(POWER($G$2,(IF(AND($E$2>0,$E$2<500),0.5,IF(AND($E$2>=500,$E$2<1500),0.33,IF(AND($E$2>=1500,$E$2<50000),0.25,IF(AND($E$2>=50000,$E$2<200000),0.15,IF($E$2>=200000,0.1,\"DATOS NO COHERENTES\"))))))))/(POWER($G@R@,(IF(AND($E@R@>0,$E@R@<500),0.5,IF(AND($E@R@>=500,$E@R@<1500),0.33,IF(AND($E@R@>=1500,$E@R@<50000),0.25,IF(AND($E@R@>=50000,$E@R@<200000),0.15,IF($E@R@>=200000,0.1,\"DATOS NO COHERENTES\"))))))))";
        private const string FV_URB =
            "IF($C@R@=\"U\",(EXP((IF($I$2<0,-0.05,IF($I$2>0,-0.03,IF($I$2=0,0,\"FUERA DE RANGO!\")))*$I$2)-(IF($I@R@<0,-0.05,IF($I@R@>0,-0.03,IF($I@R@=0,0,\"FUERA DE RANGO!\")))*$I@R@))),1)";
        private const string FZ_URB =
            "IF(AND(($E$2>$E@R@),($M$2<M@R@)),((((EXP(($M$2-$M@R@)*IF((OR(($D@R@=\"R\"),($D@R@=\"I\"))),-0.0255,(IF(($D@R@=\"C\"),-0.111,\"DEFINA USO DEL PREDIO!\")))))-1)*($E@R@/$E$2))+1),(EXP(($M$2-$M@R@)*IF((OR(($D@R@=\"R\"),($D@R@=\"I\"))),-0.0255,(IF(($D@R@=\"C\"),-0.111,\"DEFINA USO DEL PREDIO!\"))))))";

        // =================================================================
        //  Escritor OOXML (.xlsx) con varias hojas y soporte de fórmulas
        // =================================================================
        private static byte[] EscribirXlsx((string nombre, List<Celda> celdas)[] hojas)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                AgregarEntrada(zip, "[Content_Types].xml", ContentTypesXml(hojas.Length));
                AgregarEntrada(zip, "_rels/.rels", RelsRaizXml());
                AgregarEntrada(zip, "xl/workbook.xml", WorkbookXml(hojas.Select(h => h.nombre).ToArray()));
                AgregarEntrada(zip, "xl/_rels/workbook.xml.rels", WorkbookRelsXml(hojas.Length));
                AgregarEntrada(zip, "xl/styles.xml", StylesXml());
                for (int i = 0; i < hojas.Length; i++)
                    AgregarEntrada(zip, $"xl/worksheets/sheet{i + 1}.xml", SheetXml(hojas[i].celdas));
            }
            return ms.ToArray();
        }

        private static void AgregarEntrada(ZipArchive zip, string ruta, string contenido)
        {
            var entry = zip.CreateEntry(ruta, CompressionLevel.Optimal);
            using var s = entry.Open();
            using var w = new StreamWriter(s, new UTF8Encoding(false));
            w.Write(contenido);
        }

        private static string ContentTypesXml(int numHojas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
            sb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
            sb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
            sb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
            for (int i = 1; i <= numHojas; i++)
                sb.Append($"<Override PartName=\"/xl/worksheets/sheet{i}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
            sb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
            sb.Append("</Types>");
            return sb.ToString();
        }

        private static string RelsRaizXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>";

        private static string WorkbookXml(string[] nombres)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
            sb.Append("<sheets>");
            for (int i = 0; i < nombres.Length; i++)
                sb.Append($"<sheet name=\"{Escapar(nombres[i])}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
            sb.Append("</sheets>");
            // fullCalcOnLoad → Excel evalúa todas las fórmulas al abrir (no escribimos <v> cacheado).
            sb.Append("<calcPr fullCalcOnLoad=\"1\"/>");
            sb.Append("</workbook>");
            return sb.ToString();
        }

        private static string WorkbookRelsXml(int numHojas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
            for (int i = 1; i <= numHojas; i++)
                sb.Append($"<Relationship Id=\"rId{i}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i}.xml\"/>");
            sb.Append($"<Relationship Id=\"rId{numHojas + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
            sb.Append("</Relationships>");
            return sb.ToString();
        }

        private static string StylesXml() =>
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<numFmts count=\"2\">" +
            "<numFmt numFmtId=\"164\" formatCode=\"#,##0\"/>" +
            "<numFmt numFmtId=\"165\" formatCode=\"#,##0.00\"/>" +
            "</numFmts>" +
            "<fonts count=\"2\">" +
            "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "</fonts>" +
            "<fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"4\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\"/>" +
            "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "</cellXfs>" +
            "</styleSheet>";

        private static string SheetXml(List<Celda> celdas)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");

            foreach (var grupo in celdas.GroupBy(c => c.Fila).OrderBy(g => g.Key))
            {
                sb.Append("<row r=\"").Append(grupo.Key).Append("\">");
                foreach (var c in grupo.OrderBy(x => x.Col))
                {
                    string refCelda = RefCelda(c.Col, c.Fila);
                    if (c.Formula != null)
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo).Append("\">")
                          .Append("<f>").Append(Escapar(c.Formula)).Append("</f></c>");
                    }
                    else if (c.EsNumero)
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo).Append("\"><v>")
                          .Append(c.Numero.ToString(CultureInfo.InvariantCulture)).Append("</v></c>");
                    }
                    else
                    {
                        sb.Append("<c r=\"").Append(refCelda).Append("\" s=\"").Append(c.Estilo)
                          .Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
                          .Append(Escapar(c.Texto)).Append("</t></is></c>");
                    }
                }
                sb.Append("</row>");
            }

            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        private static string RefCelda(int col, int fila)
        {
            string letras = "";
            int c = col;
            while (c > 0)
            {
                int resto = (c - 1) % 26;
                letras = (char)('A' + resto) + letras;
                c = (c - 1) / 26;
            }
            return letras + fila;
        }

        private static string Escapar(string s) =>
            (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                     .Replace("\"", "&quot;").Replace("'", "&apos;");

        private static string LimpiarNombreHoja(string nombre)
        {
            foreach (char ch in new[] { ':', '\\', '/', '?', '*', '[', ']' })
                nombre = nombre.Replace(ch, '-');
            return nombre.Length > 31 ? nombre.Substring(0, 31) : nombre;
        }
    }
}
