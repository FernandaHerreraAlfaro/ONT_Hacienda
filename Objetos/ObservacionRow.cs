using CommunityToolkit.Mvvm.ComponentModel;

namespace ONT_Hacienda_Pro.Objetos
{
    // DTO observable para el grid del diálogo de Observaciones.
    // Incluir es bindeable al checkbox de la columna.
    public partial class ObservacionRow : ObservableObject
    {
        public int    Id          { get; set; }
        public string Texto       { get; set; } = "";
        [ObservableProperty] private bool _incluir;
    }
}
