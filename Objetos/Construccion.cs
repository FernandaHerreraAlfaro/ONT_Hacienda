using CommunityToolkit.Mvvm.ComponentModel;

namespace ONT_Hacienda_Pro.Objetos
{
    // INotifyPropertyChanged (ObservableObject) para que las columnas CALCULADAS del
    // grid de construcciones (ValorTipología, VidaÚtil, DeprecEdad, DeprecEstado,
    // FactorFinal, ValorConstrucción) refresquen en vivo cuando el ViewModel las
    // recalcula al editar Tipo/Estado/Edad/Área — igual al legacy.
    public partial class Construccion : ObservableObject
    {
        [ObservableProperty] private string _codigoZona;
        [ObservableProperty] private int    _numeroMuestra;
        [ObservableProperty] private string _tipoConstruccion;
        [ObservableProperty] private double _areaConstruccion;
        [ObservableProperty] private double _edad;
        [ObservableProperty] private string _estadoConstruccion;
        [ObservableProperty] private string _vidaUtil;
        [ObservableProperty] private double _deprecEdad;
        [ObservableProperty] private double _deprecEstado;
        [ObservableProperty] private double _factorFinal;
        [ObservableProperty] private double _valorConstruccion;
        [ObservableProperty] private double _valorTipologia;
    }
}
