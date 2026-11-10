using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class AreasLoteTipo
    {
        string codZona;

        public string CodZona
        {
            get { return codZona; }
            set { codZona = value; }
        }

        Double[] areas;

        public Double[] Areas
        {
            get { return areas; }
            set { areas = value; }
        }

        Int32[] rangos;

        public Int32[] Rangos
        {
            get { return rangos; }
            set { rangos = value; }
        }

        Int32[] frecuencia;

        public Int32[] Frecuencia
        {
            get { return frecuencia; }
            set { frecuencia = value; }
        }

        string areaFinal;

        public string AreaFinal
        {
            get { return areaFinal; }
            set { areaFinal = value; }
        }

        string rangosFinales;

        public string RangosFinales
        {
            get { return rangosFinales; }
            set { rangosFinales = value; }
        }

        int numeroIteracion;

        public int NumeroIteracion
        {
            get { return numeroIteracion; }
            set { numeroIteracion = value; }
        }

        string rangoAplicado;

        public string RangoAplicado
        {
            get { return rangoAplicado; }
            set { rangoAplicado = value; }
        }

        string observaciones;

        public string Observaciones
        {
            get { return observaciones; }
            set { observaciones = value; }
        }

    }
}

