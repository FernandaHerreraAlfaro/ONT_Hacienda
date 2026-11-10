using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class AreaLoteTipo
    {
        string codigoZona;
        public string CodigoZona
        {
            get { return codigoZona; }
            set { codigoZona = value; }
        }

        double areaFinal;
        public double AreaFinal
        {
            get { return areaFinal; }
            set { areaFinal = value; }
        }

        string rangoFinal;
        public string RangoFinal
        {
            get { return rangoFinal; }
            set { rangoFinal = value; }
        }

        int numIteracion;
        public int NumIteracion
        {
            get { return numIteracion; }
            set { numIteracion = value; }
        }
    }
}
