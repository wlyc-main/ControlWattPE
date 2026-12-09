using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

public partial class InicioSesion : ContentPage
{
    private readonly VistaModeloInicioSesion _vm;
    private bool _animando;

    public InicioSesion()
    {
        InitializeComponent();
        _vm = new VistaModeloInicioSesion();
        _vm.RegistroCompletado += OnRegistroCompletado;
        BindingContext = _vm;
    }

    private async void OnRegistroCompletado(object? sender, EventArgs e)
    {
        await MostrarVistaLoginAsync();
    }

    private async void BtnRegistro_Clicked(object? sender, EventArgs e)
    {
        await MostrarVistaRegistroAsync();
    }

    private async void BtnVolver_Clicked(object? sender, EventArgs e)
    {
        await MostrarVistaLoginAsync();
    }

    private async Task MostrarVistaRegistroAsync()
    {
        if (_animando || VistaRegistro.IsVisible)
        {
            return;
        }

        _animando = true;
        try
        {
            await BrdContenedor.RotateYToAsync(90, 250, Easing.CubicIn);
            VistaLogin.IsVisible = false;
            VistaRegistro.IsVisible = true;
            BrdContenedor.RotationY = -90;
            await BrdContenedor.RotateYToAsync(0, 250, Easing.CubicOut);
        }
        finally
        {
            _animando = false;
        }
    }

    private async Task MostrarVistaLoginAsync()
    {
        if (_animando || VistaLogin.IsVisible)
        {
            return;
        }

        _animando = true;
        try
        {
            await BrdContenedor.RotateYToAsync(-90, 250, Easing.CubicIn);
            VistaRegistro.IsVisible = false;
            VistaLogin.IsVisible = true;
            BrdContenedor.RotationY = 90;
            await BrdContenedor.RotateYToAsync(0, 250, Easing.CubicOut);
        }
        finally
        {
            _animando = false;
        }
    }
}
