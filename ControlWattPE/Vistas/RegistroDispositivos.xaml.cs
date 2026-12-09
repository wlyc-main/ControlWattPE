namespace ControlWattPE.Vistas;

using ControlWattPE.VistaModelo;

public partial class RegistroDispositivos : ContentPage
{
    private readonly VistaModeloDispositivoPredeterminado _vistaModelo;
    public RegistroDispositivos()
    {
        InitializeComponent();
        _vistaModelo = new VistaModeloDispositivoPredeterminado();
        BindingContext = _vistaModelo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vistaModelo.CargarPerfilesAsync();
    }

    private async void BtnPersonalizado_Clicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("personalizado");
    }
}
