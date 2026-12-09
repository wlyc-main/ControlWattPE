using ControlWattPE.Modelo;
using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class Consumos : ContentPage
{
    private readonly VistaModeloConsumos _vmc;

    public Consumos()
    {
        InitializeComponent();
        BindingContext = _vmc = new VistaModeloConsumos();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vmc.CargarConsumosAsync();
    }

    private async void BtnEliminarDispositivo_Clicked(object? sender, EventArgs e)
    {
        Button? boton = sender as Button;
        if (boton != null)
        {
            Electrodomestico? dispositivo = boton.BindingContext as Electrodomestico;
            if (dispositivo != null)
            {
                await _vmc.EliminarDispositivoAsync(dispositivo);
            }
        }
    }
}
