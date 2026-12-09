using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloInicioSesion : GestionPropiedades
    {
        private Usuario _datosLogin = new Usuario();
        private Usuario _datosRegistro = new Usuario();
        private bool _estaOcupado;

        public event EventHandler? RegistroCompletado;

        public VistaModeloInicioSesion()
        {
            IniciarSesionCommand = new Command(EjecutarInicioSesion, PuedeEjecutar);
            RegistrarUsuarioCommand = new Command(EjecutarRegistroUsuario, PuedeEjecutar);
        }

        public Usuario DatosLogin
        {
            get { return _datosLogin; }
            set
            {
                if (_datosLogin != value)
                {
                    _datosLogin = value;
                    AlCambiarPropiedad(nameof(DatosLogin));
                }
            }
        }

        public Usuario DatosRegistro
        {
            get { return _datosRegistro; }
            set
            {
                if (_datosRegistro != value)
                {
                    _datosRegistro = value;
                    AlCambiarPropiedad(nameof(DatosRegistro));
                }
            }
        }

        public bool EstaOcupado
        {
            get { return _estaOcupado; }
            private set
            {
                if (_estaOcupado != value)
                {
                    _estaOcupado = value;
                    AlCambiarPropiedad(nameof(EstaOcupado));
                    IniciarSesionCommand.ChangeCanExecute();
                    RegistrarUsuarioCommand.ChangeCanExecute();
                }
            }
        }

        public Command IniciarSesionCommand { get; }

        public Command RegistrarUsuarioCommand { get; }

        private bool PuedeEjecutar()
        {
            return !EstaOcupado;
        }

        private async void EjecutarInicioSesion()
        {
            await IniciarSesionAsync();
        }

        private async void EjecutarRegistroUsuario()
        {
            await RegistrarUsuarioAsync();
        }

        private async Task IniciarSesionAsync()
        {
            EstaOcupado = true;
            try
            {
                Usuario? usuario = await ServicioUsuarios.Instancia.ValidarLoginAsync(
                    DatosLogin.NombreUsuario,
                    DatosLogin.Contrasena);

                if (usuario == null)
                {
                    await MostrarAlertaAsync("Inicio de sesión", "Usuario o contraseña incorrectos.");
                    return;
                }

                ServicioUsuarios.Instancia.UsuarioActual = usuario;
                DatosLogin = new Usuario { NombreUsuario = usuario.NombreUsuario };

                Dictionary<string, object> parametros = new Dictionary<string, object>();
                parametros["usuario"] = usuario;
                await Shell.Current.GoToAsync("menu", parametros);
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al iniciar sesión", ex.Message);
            }
            finally
            {
                EstaOcupado = false;
            }
        }

        private async Task RegistrarUsuarioAsync()
        {
            EstaOcupado = true;
            try
            {
                ResultadoRegistro resultado = await ServicioUsuarios.Instancia.RegistrarUsuarioAsync(DatosRegistro);

                string titulo = "Registro";
                if (resultado.Exito)
                {
                    titulo = "Cuenta creada";
                }

                await MostrarAlertaAsync(titulo, resultado.Mensaje);

                if (resultado.Exito)
                {
                    DatosRegistro = new Usuario();
                    if (RegistroCompletado != null)
                    {
                        RegistroCompletado(this, EventArgs.Empty);
                    }
                }
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al registrar", ex.Message);
            }
            finally
            {
                EstaOcupado = false;
            }
        }
    }
}
