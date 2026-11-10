using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class ObservacionesObj
    {
        int id_observacion;

        public int Id_observacion
        {
            get { return id_observacion; }
            set { id_observacion = value; }
        }
        string observacion;

        public string Observacion
        {
            get { return observacion; }
            set { observacion = value; }
        }
        string tipo;

        public string Tipo
        {
            get { return tipo; }
            set { tipo = value; }
        }

    }
}
