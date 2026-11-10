using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class Muestra
    {
        string codigoProvincia;
        public string CodigoProvincia
        {
            get { return codigoProvincia; }
            set { codigoProvincia = value; }
        }

        string codigoCanton;
        public string CodigoCanton
        {
            get { return codigoCanton; }
            set { codigoCanton = value; }
        }

        string codigoDistrito;
        public string CodigoDistrito
        {
            get { return codigoDistrito; }
            set { codigoDistrito = value; }
        }

        // Nombres descriptivos — no se almacenan en la GDB, se resuelven al cargar
        public string NombreProvincia { get; set; } = "";
        public string NombreCanton    { get; set; } = "";
        public string NombreDistrito  { get; set; } = "";

        string anno;
        public string Anno
        {
            get { return anno; }
            set { anno = value; }
        }

        string hidrologia;
        public string Hidrologia
        {
            get { return hidrologia; }
            set { hidrologia = value; }
        }

        string capacidadUsoSuelo;
        public string CapacidadUsoSuelo
        {
            get { return capacidadUsoSuelo; }
            set { capacidadUsoSuelo = value; }
        }

        string ubicacion;
        public string Ubicacion
        {
            get { return ubicacion; }
            set { ubicacion = value; }
        }

        string tipoVia;
        public string TipoVia
        {
            get { return tipoVia; }
            set { tipoVia = value; }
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

        double valorVm2;
        public double ValorVm2
        {
            get { return valorVm2; }
            set { valorVm2 = value; }
        }

        string observaciones;
        public string Observaciones
        {
            get { return observaciones; }
            set { observaciones = value; }
        }

        double telefono;
        public double Telefono
        {
            get { return telefono; }
            set { telefono = value; }
        }

        double numeroFinca;
        public double NumeroFinca
        {
            get { return numeroFinca; }
            set { numeroFinca = value; }
        }

        string fecha;
        public string Fecha
        {
            get { return fecha; }
            set { fecha = value; }
        }

        Int64 numeroMuestra;
        public Int64 NumeroMuestra
        {
            get { return numeroMuestra; }
            set { numeroMuestra = value; }
        }

        string responsable;
        public string Responsable
        {
            get { return responsable; }
            set { responsable = value; }
        }

        double codigoZona;
        public double CodigoZona
        {
            get { return codigoZona; }
            set { codigoZona = value; }
        }

        Int64 servicios1;
        public Int64 Servicios1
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

        string tipoZona;
        public string TipoZona
        {
            get { return tipoZona; }
            set { tipoZona = value; }
        }

        string usoInmueble;
        public string UsoInmueble
        {
            get { return usoInmueble; }
            set { usoInmueble = value; }
        }

        string tipoConst;
        public string TipoConst
        {
            get { return tipoConst; }
            set { tipoConst = value; }
        }

        string vidaUtilConstruccion;
        public string VidaUtilConstruccion
        {
            get { return vidaUtilConstruccion; }
            set { vidaUtilConstruccion = value; }
        }

        double areaConstruccion;
        public double AreaConstruccion
        {
            get { return areaConstruccion; }
            set { areaConstruccion = value; }
        }

        double edadConstruccion;
        public double EdadConstruccion
        {
            get { return edadConstruccion; }
            set { edadConstruccion = value; }
        }

        string estadoConstruccion;
        public string EstadoConstruccion
        {
            get { return estadoConstruccion; }
            set { estadoConstruccion = value; }
        }

        double valorConstruccion;
        public double ValorConstruccion
        {
            get { return valorConstruccion; }
            set { valorConstruccion = value; }
        }

        string imagen1;
        public string Imagen1
        {
            get { return imagen1; }
            set { imagen1 = value; }
        }

        string imagen2;
        public string Imagen2
        {
            get { return imagen2; }
            set { imagen2 = value; }
        }

        string imagen3;
        public string Imagen3
        {
            get { return imagen3; }
            set { imagen3 = value; }
        }

        string tipoMuestra;
        public string TipoMuestra
        {
            get { return tipoMuestra; }
            set { tipoMuestra = value; }
        }

        string codZonah;
        public string CodZonah
        {
            get { return codZonah; }
            set { codZonah = value; }
        }

        int acera;
        public int Acera
        {
            get { return acera; }
            set { acera = value; }
        }

        int cordonCano;
        public int CordonCano
        {
            get { return cordonCano; }
            set { cordonCano = value; }
        }

        int alumbrado;
        public int Alumbrado
        {
            get { return alumbrado; }
            set { alumbrado = value; }
        }

        int telefonoFinca;
        public int TelefonoFinca
        {
            get { return telefonoFinca; }
            set { telefonoFinca = value; }
        }

        int electricidad;
        public int Electricidad
        {
            get { return electricidad; }
            set { electricidad = value; }
        }

        int caneria;
        public int Caneria
        {
            get { return caneria; }
            set { caneria = value; }
        }

        string zHPreliminar;
        public string ZHPreliminar
        {
            get { return zHPreliminar; }
            set { zHPreliminar = value; }
        }

        string naturaleza;
        public string Naturaleza
        {
            get { return naturaleza; }
            set { naturaleza = value; }
        }

        string email;
        public string Email
        {
            get { return email; }
            set { email = value; }
        }

        string nombreBarrio;
        public string NombreBarrio
        {
            get { return nombreBarrio; }
            set { nombreBarrio = value; }
        }

        string paginaWeb;
        public string PaginaWeb
        {
            get { return paginaWeb; }
            set { paginaWeb = value; }
        }

        double valorPedido;
        public double ValorPedido
        {
            get { return valorPedido; }
            set { valorPedido = value; }
        }

        double valorPedidoDolares;

        public double ValorPedidoDolares
        {
            get { return valorPedidoDolares; }
            set { valorPedidoDolares = value; }
        }


        double tipoCambio;

        public double TipoCambio
        {
            get { return tipoCambio; }
            set { tipoCambio = value; }
        }
       
        int negociacion;
        public int Negociacion
        {
            get { return negociacion; }
            set { negociacion = value; }
        }

        int comercializacion;
        public int Comercializacion
        {
            get { return comercializacion; }
            set { comercializacion = value; }
        }

        double valorNegociado;
        public double ValorNegociado
        {
            get { return valorNegociado; }
            set { valorNegociado = value; }
        }

        double valorTotalTerreno;
        public double ValorTotalTerreno
        {
            get { return valorTotalTerreno; }
            set { valorTotalTerreno = value; }
        }

        double valorUnitarioTerreno;
        public double ValorUnitarioTerreno
        {
            get { return valorUnitarioTerreno; }
            set { valorUnitarioTerreno = value; }
        }

        double valorUnitario20;
        public double ValorUnitario20
        {
            get { return valorUnitario20; }
            set { valorUnitario20 = value; }
        }

        string direccion;
        public string Direccion
        {
            get { return direccion; }
            set { direccion = value; }
        }

        string propietario;
        public string Propietario
        {
            get { return propietario; }
            set { propietario = value; }
        }       

        string numeroPlano;
        public string NumeroPlano
        {
            get { return numeroPlano; }
            set { numeroPlano = value; }
        }

        string ontId;
        public string OntId
        {
            get { return ontId; }
            set { ontId = value; }
        }

        string condicionMuestra;

        public string CondicionMuestra
        {
            get { return condicionMuestra; }
            set { condicionMuestra = value; }
        }

        string editadoPor;

        public string EditadoPor
        {
            get { return editadoPor; }
            set { editadoPor = value; }
        }

        string x;

        public string X
        {
            get { return x; }
            set { x = value; }
        }

        string y;

        public string Y
        {
            get { return y; }
            set { y = value; }
        }

    }
}
