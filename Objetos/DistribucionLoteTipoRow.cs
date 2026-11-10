namespace ONT_Hacienda_Pro.Objetos
{
    // DTOs que matchean exactamente los <Field> definidos en Report12.rdlc (áreas)
    // y Report13.rdlc (frentes). Las propiedades extra no se renderizan, pero
    // los nombres deben coincidir con los Field Name de la RDLC.

    public class DistribucionAreaRow
    {
        public double Areas           { get; set; }
        public double Rangos          { get; set; }
        public int    Frecuencia      { get; set; }
        public string RangoAplicado   { get; set; } = "";
        public string AreaFinal       { get; set; } = "";
        public string CodZona         { get; set; } = "";
        public int    NumeroIteracion { get; set; }
        public double RangosFinales   { get; set; }
    }

    public class DistribucionFrenteRow
    {
        public double Frentes         { get; set; }
        public double Rangos          { get; set; }
        public int    Frecuencia      { get; set; }
        public string RangoAplicado   { get; set; } = "";
        public string FrenteFinal     { get; set; } = "";
        public string CodZona         { get; set; } = "";
        public int    NumeroIteracion { get; set; }
        public double RangosFinales   { get; set; }
    }
}
