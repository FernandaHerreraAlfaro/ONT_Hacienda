using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class LotesTipoTotal
    {
        bool consultar;

        public bool Consultar
        {
            get { return consultar; }
            set { consultar = value; }
        }

        int objectId;
        public int ObjectId
        {
            get { return objectId; }
            set { objectId = value; }
        }

        string nombreZonaH;
        public string NombreZonaH
        {
            get { return nombreZonaH; }
            set { nombreZonaH = value; }
        }

        string color;
        public string Color
        {
            get { return color; }
            set { color = value; }
        }

        string codProvincia;
        public string CodProvincia
        {
            get { return codProvincia; }
            set { codProvincia = value; }
        }

        string codCanton;
        public string CodCanton
        {
            get { return codCanton; }
            set { codCanton = value; }
        }

        string codDistrito;
        public string CodDistrito
        {
            get { return codDistrito; }
            set { codDistrito = value; }
        }

        string codZonaHomogenea;
        public string CodZonaHomogenea
        {
            get { return codZonaHomogenea; }
            set { codZonaHomogenea = value; }
        }

        string anno;
        public string Anno
        {
            get { return anno; }
            set { anno = value; }
        }

        string codTipoZona;
        public string CodTipoZona
        {
            get { return codTipoZona; }
            set { codTipoZona = value; }
        }

        string codTipoHidrologia;
        public string CodTipoHidrologia
        {
            get { return codTipoHidrologia; }
            set { codTipoHidrologia = value; }
        }

        string codTipoUsoTierra;
        public string CodTipoUsoTierra
        {
            get { return codTipoUsoTierra; }
            set { codTipoUsoTierra = value; }
        }

        string codTipoUbicacionManzana;
        public string CodTipoUbicacionManzana
        {
            get { return codTipoUbicacionManzana; }
            set { codTipoUbicacionManzana = value; }
        }

        string codTipovia;
        public string CodTipovia
        {
            get { return codTipovia; }
            set { codTipovia = value; }
        }

        double area;
        public double Area
        {
            get { return area; }
            set { area = value; }
        }

        double frente;
        public double Frente
        {
            get { return frente; }
            set { frente = value; }
        }

        double regularidad;
        public double Regularidad
        {
            get { return regularidad; }
            set { regularidad = value; }
        }

        double nivel;
        public double Nivel
        {
            get { return nivel; }
            set { nivel = value; }
        }

        double pendiente;
        public double Pendiente
        {
            get { return pendiente; }
            set { pendiente = value; }
        }

        int servicios1;
        public int Servicios1
        {
            get { return servicios1; }
            set { servicios1 = value; }
        }

        int servicios2;
        public int Servicios2
        {
            get { return servicios2; }
            set { servicios2 = value; }
        }

        double valor;
        public double Valor
        {
            get { return valor; }
            set { valor = value; }
        }

        double promedio;
        public double Promedio
        {
            get { return promedio; }
            set { promedio = value; }
        }

        double desviacionEstandar;
        public double DesviacionEstandar
        {
            get { return desviacionEstandar; }
            set { desviacionEstandar = value; }
        }

        double coeficienteVariacion;
        public double CoeficienteVariacion
        {
            get { return coeficienteVariacion; }
            set { coeficienteVariacion = value; }
        }

        double limiteInferior;
        public double LimiteInferior
        {
            get { return limiteInferior; }
            set { limiteInferior = value; }
        }

        double limiteSuperior;
        public double LimiteSuperior
        {
            get { return limiteSuperior; }
            set { limiteSuperior = value; }
        }

        int cantidadMuestras;
        public int CantidadMuestras
        {
            get { return cantidadMuestras; }
            set { cantidadMuestras = value; }
        }

        string observaciones;
        public string Observaciones
        {
            get { return observaciones; }
            set { observaciones = value; }
        }

        string ubicacionArchivo;
        public string UbicacionArchivo
        {
            get { return ubicacionArchivo; }
            set { ubicacionArchivo = value; }
        }

        string fechaAlta;
        public string FechaAlta
        {
            get { return fechaAlta; }
            set { fechaAlta = value; }
        }

        string fechaBaja;
        public string FechaBaja
        {
            get { return fechaBaja; }
            set { fechaBaja = value; }
        }

        int activa;
        public int Activa
        {
            get { return activa; }
            set { activa = value; }
        }

        int loteFincaTipoId;
        public int LoteFincaTipoId
        {
            get { return loteFincaTipoId; }
            set { loteFincaTipoId = value; }
        }

        int zonaId;
        public int ZonaId
        {
            get { return zonaId; }
            set { zonaId = value; }
        }

        string concatenado;
        public string Concatenado
        {
            get { return concatenado; }
            set { concatenado = value; }
        }

        string fincaTipoId;
        public string FincaTipoId
        {
            get { return fincaTipoId; }
            set { fincaTipoId = value; }
        }

        string usoConcatenado;
        public string UsoConcatenado
        {
            get { return usoConcatenado; }
            set { usoConcatenado = value; }
        }

        string codigoTipoZona;

        public string CodigoTipoZona
        {
            get { return codigoTipoZona; }
            set { codigoTipoZona = value; }
        }
        string codigoTipoUsoZona;

        public string CodigoTipoUsoZona
        {
            get { return codigoTipoUsoZona; }
            set { codigoTipoUsoZona = value; }
        }
        string codigoTipoConstruccion;

        public string CodigoTipoConstruccion
        {
            get { return codigoTipoConstruccion; }
            set { codigoTipoConstruccion = value; }
        }

        string comercio;

        public string Comercio
        {
            get { return comercio; }
            set { comercio = value; }
        }
        string residencia;

        public string Residencia
        {
            get { return residencia; }
            set { residencia = value; }
        }
        string industria;

        public string Industria
        {
            get { return industria; }
            set { industria = value; }
        }

        double valorAnterior;
        public double ValorAnterior
        {
            get { return valorAnterior; }
            set { valorAnterior = value; }
        }

        // Zona en formato concatenado para el grid "Lote a Valorar" del Valor Zonal:
        // prov+cant+dist + (R rural / U urbano, según CodTipoZona) + número de zona.
        // Ej: 6 + 10 + 01 + R + 07 = "61001R07".
        public string ZonaConcatenada
        {
            get
            {
                string num = new string(
                    (codZonaHomogenea ?? "").Split('/')[0].Where(char.IsDigit).ToArray());
                string prefijo = codTipoZona == "1" ? "U" : "R";
                return $"{codProvincia}{codCanton}{codDistrito}{prefijo}{num}";
            }
        }

        // ---- Columnas del grid "Lote a Valorar" (Valor Zonal), igual al legacy dgvLoteValorar.
        // No se persisten tal cual: se traducen al guardar (ver ValorZonalViewModel.GuardarAsync).

        // "Clase de Suelo": el grid la muestra/edita NUMÉRICA (1..8) y en la BD se guarda en
        // ROMANO (I..VIII) en CODIGO_TIPO_USO_TIERRA, como el legacy (PostProceso.cs:3647/3778).
        static readonly string[] Romanos = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };
        public string ClaseSueloNumero
        {
            get
            {
                int i = Array.IndexOf(Romanos, (codTipoUsoTierra ?? "").Trim().ToUpperInvariant());
                return i >= 0 ? (i + 1).ToString() : (codTipoUsoTierra ?? "");
            }
            set
            {
                string v = (value ?? "").Trim();
                codTipoUsoTierra = int.TryParse(v, out int n) && n >= 1 && n <= 8 ? Romanos[n - 1] : v;
            }
        }

        // "Tipo Residencia" / "Tipo Comercial": código de construcción de TIPO_USO_OFICINA.
        // Al guardar: Comercial C* → uso 1, I* → uso 3; si no, Residencia → uso 2 (legacy :3829).
        public string TipoResidencia { get; set; } = "";
        public string TipoComercial  { get; set; } = "";

        // Copia superficial: el Guardar de Valor Zonal arma objetos aparte para la BD y el
        // reporte (el legacy construía LotesTipoTotal nuevos desde el grid).
        public LotesTipoTotal Clonar() => (LotesTipoTotal)MemberwiseClone();
    }
}
