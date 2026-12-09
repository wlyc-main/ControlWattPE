using ControlWattPE.Modelo;
using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class Perfiles : ContentPage
{
    private readonly VistaModeloPerfiles _vmp;

    public Perfiles()
    {
        InitializeComponent();
        BindingContext = _vmp = new VistaModeloPerfiles();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vmp.CargarPerfilesAsync();
    }

    private async void BtnQuitarRegulador_Clicked(object? sender, EventArgs e)
    {
        Button? boton = sender as Button;
        if (boton != null)
        {
            Electrodomestico? dispositivo = boton.BindingContext as Electrodomestico;
            if (dispositivo != null)
            {
                await _vmp.DesconectarDeReguladorAsync(dispositivo);
            }
        }
    }
}
