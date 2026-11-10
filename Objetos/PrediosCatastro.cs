using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ONT_Hacienda_Pro.Objetos
{
    public class PrediosCatastro
    {

        bool consultar;

        public bool Consultar
        {
            get { return consultar; }
            set { consultar = value; }
        }

        string codZonaHomogenea;
        public string CodZonaHomogenea
        {
            get { return codZonaHomogenea; }
            set { codZonaHomogenea = value; }
        }
    }
}
