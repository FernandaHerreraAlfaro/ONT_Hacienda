using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class TipoUsoOficina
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

        string codigoZonaHomogenea;

        public string CodigoZonaHomogenea
        {
            get { return codigoZonaHomogenea; }
            set { codigoZonaHomogenea = value; }
        }
        string anno;

        public string Anno
        {
            get { return anno; }
            set { anno = value; }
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


    }
}
