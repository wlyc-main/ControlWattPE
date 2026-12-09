using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class Presupuesto : ContentPage
{
    private readonly VistaModeloPresupuesto _vmp;

    public Presupuesto()
    {
        InitializeComponent();
        BindingContext = _vmp = new VistaModeloPresupuesto();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vmp.ActualizarResumenAsync();
    }
}
