using System.Collections.ObjectModel;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloDispitivoPersonalizado : GestionPropiedades
    {
        private string? _electrodomesticoCreado;
        private string _horasUsoTexto = string.Empty;
        private string? _potenciaWattsTexto;
        private bool _esOscilante;
        private string _potenciaMinTexto = string.Empty;
        private string _potenciaMaxTexto = string.Empty;
        private string _prioridadSeleccionada = "Media";
        private PerfilRegulador? _reguladorSeleccionado;
        private PerfilInstalacion? _instalacionSeleccionada;
        private bool _estaGuardando;

        public ObservableCollection<PerfilRegulador> ReguladoresDisponibles { get; } = new ObservableCollection<PerfilRegulador>();
        public ObservableCollection<PerfilInstalacion> InstalacionesDisponibles { get; } = new ObservableCollection<PerfilInstalacion>();
        public List<string> PrioridadesDisponibles { get; } = new List<string> { "Alta", "Media", "Baja" };

        public VistaModeloDispitivoPersonalizado()
        {
            RegistrarCommand = new Command(EjecutarRegistro, PuedeRegistrar);
        }

        public string? ElectrodomesticoCreado
        {
            get { return _electrodomesticoCreado; }
            set
            {
                if (_electrodomesticoCreado != value)
                {
                    _electrodomesticoCreado = value;
                    AlCambiarPropiedad(nameof(ElectrodomesticoCreado));
                }
            }
        }

        public string HorasUsoTexto
        {
            get { return _horasUsoTexto; }
            set
            {
                if (_horasUsoTexto != value)
                {
                    _horasUsoTexto = value;
                    AlCambiarPropiedad(nameof(HorasUsoTexto));
                }
            }
        }

        public string? PotenciaWatts
        {
            get { return _potenciaWattsTexto; }
            set
            {
                if (_potenciaWattsTexto != value)
                {
                    _potenciaWattsTexto = value;
                    AlCambiarPropiedad(nameof(PotenciaWatts));
                }
            }
        }

        public bool EsOscilante
        {
            get { return _esOscilante; }
            set
            {
                if (_esOscilante != value)
                {
                    _esOscilante = value;
                    AlCambiarPropiedad(nameof(EsOscilante));
                    AlCambiarPropiedad(nameof(NoEsOscilante));
                    AlCambiarPropiedad(nameof(TextoPromedioOscilante));
                }
            }
        }

        public bool NoEsOscilante
        {
            get { return !EsOscilante; }
        }

        public string PotenciaMinTexto
        {
            get { return _potenciaMinTexto; }
            set
            {
                if (_potenciaMinTexto != value)
                {
                    _potenciaMinTexto = value;
                    AlCambiarPropiedad(nameof(PotenciaMinTexto));
                    AlCambiarPropiedad(nameof(TextoPromedioOscilante));
                }
            }
        }

        public string PotenciaMaxTexto
        {
            get { return _potenciaMaxTexto; }
            set
            {
                if (_potenciaMaxTexto != value)
                {
                    _potenciaMaxTexto = value;
                    AlCambiarPropiedad(nameof(PotenciaMaxTexto));
                    AlCambiarPropiedad(nameof(TextoPromedioOscilante));
                }
            }
        }

        public string TextoPromedioOscilante
        {
            get
            {
                double min;
                double max;
                if (IntentarConvertirPositivo(PotenciaMinTexto, out min) &&
                    IntentarConvertirPositivo(PotenciaMaxTexto, out max))
                {
                    double promedio = (min + max) / 2.0;
                    return $"Promedio calculado: {promedio:0.##} W";
                }

                return "Promedio calculado: -- W";
            }
        }

        public string PrioridadSeleccionada
        {
            get { return _prioridadSeleccionada; }
            set
            {
                if (_prioridadSeleccionada != value)
                {
                    _prioridadSeleccionada = value;
                    AlCambiarPropiedad(nameof(PrioridadSeleccionada));
                }
            }
        }

        public PerfilRegulador? ReguladorSeleccionado
        {
            get { return _reguladorSeleccionado; }
            set
            {
                if (_reguladorSeleccionado != value)
                {
                    _reguladorSeleccionado = value;
                    AlCambiarPropiedad(nameof(ReguladorSeleccionado));
                }
            }
        }

        public PerfilInstalacion? InstalacionSeleccionada
        {
            get { return _instalacionSeleccionada; }
            set
            {
                if (_instalacionSeleccionada != value)
                {
                    _instalacionSeleccionada = value;
                    AlCambiarPropiedad(nameof(InstalacionSeleccionada));
                }
            }
        }

        public bool EstaGuardando
        {
            get { return _estaGuardando; }
            private set
            {
                if (_estaGuardando != value)
                {
                    _estaGuardando = value;
                    AlCambiarPropiedad(nameof(EstaGuardando));
                    RegistrarCommand.ChangeCanExecute();
                }
            }
        }

        public Command RegistrarCommand { get; }

        private bool PuedeRegistrar()
        {
            return !EstaGuardando;
        }

        private async void EjecutarRegistro()
        {
            await RegistrarAsync();
        }

        public async Task CargarPerfilesAsync()
        {
            try
            {
                int idUsuario = ObtenerIdUsuarioActual();
                List<PerfilRegulador> reguladores = await ServicioBaseDatos.Instancia.ObtenerReguladoresUsuarioAsync(idUsuario);
                List<PerfilInstalacion> instalaciones = await ServicioBaseDatos.Instancia.ObtenerInstalacionesUsuarioAsync(idUsuario);

                int regPrevio = 0;
                if (ReguladorSeleccionado != null)
                {
                    regPrevio = ReguladorSeleccionado.IdRegulador;
                }

                ReguladoresDisponibles.Clear();
                ReguladoresDisponibles.Add(new PerfilRegulador { IdRegulador = 0, NombreRegulador = "Sin regulador" });
                foreach (PerfilRegulador reg in reguladores)
                {
                    ReguladoresDisponibles.Add(reg);
                }

                PerfilRegulador? reguladorEncontrado = BuscarReguladorPorId(ReguladoresDisponibles, regPrevio);
                if (reguladorEncontrado != null)
                {
                    ReguladorSeleccionado = reguladorEncontrado;
                }
                else if (ReguladoresDisponibles.Count > 0)
                {
                    ReguladorSeleccionado = ReguladoresDisponibles[0];
                }

                int instPrevia = 0;
                if (InstalacionSeleccionada != null)
                {
                    instPrevia = InstalacionSeleccionada.IdInstalacion;
                }

                InstalacionesDisponibles.Clear();
                InstalacionesDisponibles.Add(new PerfilInstalacion { IdInstalacion = 0 });
                foreach (PerfilInstalacion inst in instalaciones)
                {
                    InstalacionesDisponibles.Add(inst);
                }

                PerfilInstalacion? instalacionEncontrada = BuscarInstalacionPorId(InstalacionesDisponibles, instPrevia);
                if (instalacionEncontrada != null)
                {
                    InstalacionSeleccionada = instalacionEncontrada;
                }
                else if (InstalacionesDisponibles.Count > 0)
                {
                    InstalacionSeleccionada = InstalacionesDisponibles[0];
                }
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al cargar perfiles", ex.Message);
            }
        }

        private async Task RegistrarAsync()
        {
            if (string.IsNullOrWhiteSpace(ElectrodomesticoCreado))
            {
                await MostrarAlertaAsync("Campo requerido", "Ingresa el nombre del electrodoméstico.");
                return;
            }

            double potenciaWatts;
            if (EsOscilante)
            {
                double potenciaMin;
                double potenciaMax;
                if (!IntentarConvertirPositivo(PotenciaMinTexto, out potenciaMin) ||
                    !IntentarConvertirPositivo(PotenciaMaxTexto, out potenciaMax))
                {
                    await MostrarAlertaAsync("Dato inválido", "Ingresa valores válidos mayores a 0 para mínimo y máximo.");
                    return;
                }

                potenciaWatts = (potenciaMin + potenciaMax) / 2.0;
            }
            else
            {
                if (!IntentarConvertirPositivo(PotenciaWatts, out potenciaWatts))
                {
                    await MostrarAlertaAsync("Dato inválido", "Ingresa una potencia válida mayor a 0.");
                    return;
                }
            }

            double horasUso;
            if (!IntentarConvertirPositivo(HorasUsoTexto, out horasUso) || horasUso > 24)
            {
                await MostrarAlertaAsync("Dato inválido", "Ingresa horas de uso válidas entre 0.1 y 24.");
                return;
            }

            EstaGuardando = true;
            try
            {
                int idUsuario = ObtenerIdUsuarioActual();

                if (ReguladorSeleccionado != null && ReguladorSeleccionado.IdRegulador > 0)
                {
                    double wattsActualesReg = await ServicioBaseDatos.Instancia.ObtenerWattsOcupadosReguladorAsync(
                        idUsuario,
                        ReguladorSeleccionado.IdRegulador);
                    double totalConNuevo = wattsActualesReg + potenciaWatts;
                    double maxRegulador = ReguladorSeleccionado.CalcularPotenciaMaxima();

                    if (totalConNuevo > maxRegulador)
                    {
                        await ServicioNotificaciones.Instancia.NotificarExcesoConsumoReguladorAsync(
                            ReguladorSeleccionado.ToString(),
                            totalConNuevo,
                            maxRegulador);
                        return;
                    }
                }

                if (InstalacionSeleccionada != null && InstalacionSeleccionada.IdInstalacion > 0)
                {
                    double wattsActualesInst = await ServicioBaseDatos.Instancia.ObtenerWattsOcupadosInstalacionAsync(
                        idUsuario,
                        InstalacionSeleccionada.IdInstalacion);
                    double totalConNuevo = wattsActualesInst + potenciaWatts;
                    double maxInstalacion = InstalacionSeleccionada.CalcularPotenciaMaximaWatts();

                    if (totalConNuevo > maxInstalacion)
                    {
                        await ServicioNotificaciones.Instancia.NotificarExcesoConsumoInstalacionAsync(
                            InstalacionSeleccionada.NombreMostrar,
                            totalConNuevo,
                            maxInstalacion);
                        return;
                    }
                }

                var conexion = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
                Electrodomestico nuevoElectrodomestico = new Electrodomestico
                {
                    NombreElectrodomestico = ElectrodomesticoCreado.Trim(),
                    potenciaWatts = potenciaWatts,
                    HorasUso = Electrodomestico.ConvertirDecimalAHorasTexto(horasUso),
                    IdUsuario_Fk = idUsuario
                };

                await conexion.InsertAsync(nuevoElectrodomestico);

                int idReguladorAsignar = 0;
                if (ReguladorSeleccionado != null)
                {
                    idReguladorAsignar = ReguladorSeleccionado.IdRegulador;
                }

                int idInstalacionAsignar = 0;
                if (InstalacionSeleccionada != null)
                {
                    idInstalacionAsignar = InstalacionSeleccionada.IdInstalacion;
                }

                ServicioBaseDatos.Instancia.GuardarAsociacionElectrodomestico(
                    nuevoElectrodomestico.IdElectrodomestico,
                    idReguladorAsignar,
                    idInstalacionAsignar,
                    PrioridadSeleccionada);

                ElectrodomesticoCreado = string.Empty;
                PotenciaWatts = string.Empty;
                PotenciaMinTexto = string.Empty;
                PotenciaMaxTexto = string.Empty;
                EsOscilante = false;
                HorasUsoTexto = string.Empty;
                PrioridadSeleccionada = "Media";
                if (ReguladoresDisponibles.Count > 0)
                {
                    ReguladorSeleccionado = ReguladoresDisponibles[0];
                }
                if (InstalacionesDisponibles.Count > 0)
                {
                    InstalacionSeleccionada = InstalacionesDisponibles[0];
                }

                await ServicioNotificaciones.Instancia.VerificarYNotificarPresupuestoAsync(idUsuario);
                await MostrarAlertaAsync("Éxito", "Electrodoméstico registrado correctamente.");
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al guardar", ex.Message);
            }
            finally
            {
                EstaGuardando = false;
            }
        }

        private static PerfilRegulador? BuscarReguladorPorId(IList<PerfilRegulador> lista, int idRegulador)
        {
            foreach (PerfilRegulador reg in lista)
            {
                if (reg.IdRegulador == idRegulador)
                {
                    return reg;
                }
            }

            return null;
        }

        private static PerfilInstalacion? BuscarInstalacionPorId(IList<PerfilInstalacion> lista, int idInstalacion)
        {
            foreach (PerfilInstalacion inst in lista)
            {
                if (inst.IdInstalacion == idInstalacion)
                {
                    return inst;
                }
            }

            return null;
        }
    }
}
