using System.Windows.Input;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloMenuPrincipal : GestionPropiedades
    {
        private Usuario _usuarioActual = new Usuario();
        private string _textoRecomendacionDiaria = "Recomendación diaria:\nRegistra tus electrodomésticos para recibir sugerencias de ahorro.";
        private string _textoConsumoPromedio = "Consumo Promedio (W): 0.0";

        public VistaModeloMenuPrincipal()
        {
            IrARegistrarCommand = new Command(IrARegistrar);
            IrAConsumosCommand = new Command(IrAConsumos);
            IrAHistorialCommand = new Command(IrAHistorial);
            IrAPerfilesCommand = new Command(IrAPerfiles);
            IrAPresupuestoCommand = new Command(IrAPresupuesto);
            CuentaCommand = new Command(EjecutarCuenta);
        }

        public Usuario UsuarioActual
        {
            get { return _usuarioActual; }
            set
            {
                if (_usuarioActual != value)
                {
                    _usuarioActual = value;
                    AlCambiarPropiedad(nameof(UsuarioActual));
                    AlCambiarPropiedad(nameof(TextoBienvenida));
                }
            }
        }

        public string TextoBienvenida
        {
            get
            {
                if (UsuarioActual == null || string.IsNullOrWhiteSpace(UsuarioActual.NombreUsuario))
                {
                    return "Bienvenido";
                }

                return $"Bienvenido, {UsuarioActual.NombreUsuario}";
            }
        }

        public string TextoRecomendacionDiaria
        {
            get { return _textoRecomendacionDiaria; }
            private set
            {
                if (_textoRecomendacionDiaria != value)
                {
                    _textoRecomendacionDiaria = value;
                    AlCambiarPropiedad(nameof(TextoRecomendacionDiaria));
                }
            }
        }

        public string TextoConsumoPromedio
        {
            get { return _textoConsumoPromedio; }
            private set
            {
                if (_textoConsumoPromedio != value)
                {
                    _textoConsumoPromedio = value;
                    AlCambiarPropiedad(nameof(TextoConsumoPromedio));
                }
            }
        }

        public ICommand IrARegistrarCommand { get; }

        public ICommand IrAConsumosCommand { get; }

        public ICommand IrAHistorialCommand { get; }

        public ICommand IrAPerfilesCommand { get; }

        public ICommand IrAPresupuestoCommand { get; }

        public ICommand CuentaCommand { get; }

        private async void IrARegistrar()
        {
            await Shell.Current.GoToAsync("registrar");
        }

        private async void IrAConsumos()
        {
            await Shell.Current.GoToAsync("consumo");
        }

        private async void IrAHistorial()
        {
            await Shell.Current.GoToAsync("historial");
        }

        private async void IrAPerfiles()
        {
            await Shell.Current.GoToAsync("perfiles");
        }

        private async void IrAPresupuesto()
        {
            await Shell.Current.GoToAsync("presupuesto");
        }

        private async void EjecutarCuenta()
        {
            await AbrirOpcionesCuentaAsync();
        }

        public async Task CargarResumenAsync()
        {
            int idUsuario = ObtenerIdUsuarioActual();
            if (UsuarioActual != null && UsuarioActual.IdUsuario > 0)
            {
                idUsuario = UsuarioActual.IdUsuario;
            }

            try
            {
                List<Electrodomestico> lista = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);
                if (lista.Count == 0)
                {
                    TextoConsumoPromedio = "Consumo Promedio (W): 0.0 W";
                    TextoRecomendacionDiaria = "Recomendación diaria:\nRegistra tus electrodomésticos para recibir sugerencias de ahorro.";
                    return;
                }

                double sumaWatts = 0.0;
                foreach (Electrodomestico dispositivo in lista)
                {
                    sumaWatts += dispositivo.potenciaWatts;
                }

                double promedioWatts = sumaWatts / lista.Count;
                TextoConsumoPromedio = $"Consumo Promedio (W): {promedioWatts:0.0} W";

                Electrodomestico? candidato = ObtenerCandidatoRecomendacion(lista);
                if (candidato != null)
                {
                    double horas = candidato.HorasUsoDecimales;
                    if (horas > 4)
                    {
                        TextoRecomendacionDiaria = $"Recomendación diaria:\nReduce las horas de uso de \"{candidato.NombreElectrodomestico}\" ({candidato.CalcularConsumoMensual():0.0} kWh/mes).";
                    }
                    else
                    {
                        TextoRecomendacionDiaria = $"Recomendación diaria:\nDesconecta \"{candidato.NombreElectrodomestico}\" cuando no esté en uso para ahorrar energía.";
                    }
                }
            }
            catch
            {
                TextoConsumoPromedio = "Consumo Promedio (W): 0.0 W";
            }
        }

        private async Task AbrirOpcionesCuentaAsync()
        {
            Page? pagina = ObtenerPaginaActual();
            if (pagina == null)
            {
                return;
            }

            string nombre = "Usuario";
            if (UsuarioActual != null && !string.IsNullOrWhiteSpace(UsuarioActual.NombreUsuario))
            {
                nombre = UsuarioActual.NombreUsuario;
            }

            string opcion = await pagina.DisplayActionSheetAsync($"Cuenta: {nombre}", "Cancelar", null, "Cerrar sesión");
            if (opcion == "Cerrar sesión")
            {
                ServicioUsuarios.Instancia.CerrarSesion();
                await Shell.Current.GoToAsync("//MainPage");
            }
        }
    }
}
