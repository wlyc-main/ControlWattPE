using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.VistaModelo;

namespace ControlWattPE.Vistas;

[QueryProperty(nameof(UsuarioRecibido), "usuario")]
public partial class MenuPrincipal : ContentPage
{
    private readonly VistaModeloMenuPrincipal _vm;

    public Usuario UsuarioRecibido { get; set; } = new Usuario();

    public MenuPrincipal()
    {
        InitializeComponent();
        _vm = new VistaModeloMenuPrincipal();
        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (UsuarioRecibido != null && UsuarioRecibido.IdUsuario > 0)
        {
            ServicioUsuarios.Instancia.UsuarioActual = UsuarioRecibido;
            _vm.UsuarioActual = UsuarioRecibido;
        }
        else if (ServicioUsuarios.Instancia.UsuarioActual != null)
        {
            _vm.UsuarioActual = ServicioUsuarios.Instancia.UsuarioActual;
        }

        await _vm.CargarResumenAsync();
    }
}
