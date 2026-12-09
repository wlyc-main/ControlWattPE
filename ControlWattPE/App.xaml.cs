using ControlWattPE.Servicios;
using Microsoft.Extensions.DependencyInjection;

namespace ControlWattPE
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            UserAppTheme = AppTheme.Light;
        }

        protected override async void OnStart()
        {
            base.OnStart();
            try
            {
                await ServicioBaseDatos.Instancia.InicializarBaseDatosAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al inicializar la base de datos: {ex.Message}");
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}