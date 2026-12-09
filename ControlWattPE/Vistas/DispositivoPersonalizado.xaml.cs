using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class DispositivoPersonalizado : ContentPage
{
    private readonly VistaModeloDispitivoPersonalizado _vm;

    public DispositivoPersonalizado()
    {
        InitializeComponent();
        _vm = new VistaModeloDispitivoPersonalizado();
        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarPerfilesAsync();
    }
}