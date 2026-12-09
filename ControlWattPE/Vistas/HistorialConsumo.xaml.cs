using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class HistorialConsumo : ContentPage
{
    private readonly VistaModeloHistorial _vmh;

    public HistorialConsumo()
    {
        InitializeComponent();
        BindingContext = _vmh = new VistaModeloHistorial();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vmh.CargarHistorialAsync();
    }
}
