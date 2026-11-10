using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class TipoConstruccion
    {
        private int edadUtil;
        public int EdadUtil
        {
            get { return edadUtil; }
            set { edadUtil = value; }
        }

        private float valor;
        public float Valor
        {
            get { return valor; }
            set { valor = value; }
        }
    }
}
