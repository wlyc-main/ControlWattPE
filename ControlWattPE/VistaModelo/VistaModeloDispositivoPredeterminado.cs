using System.Collections.ObjectModel;
using System.Globalization;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloDispositivoPredeterminado : GestionPropiedades
    {
        private class DatosDispositivo
        {
            public string Nombre { get; set; } = string.Empty;
            public double Watts { get; set; }
            public double Horas { get; set; }
        }

        private string? _electrodomesticoSeleccionado;
        private string _horasUsoTexto = string.Empty;
        private string _prioridadSeleccionada = "Media";
        private PerfilRegulador? _reguladorSeleccionado;
        private PerfilInstalacion? _instalacionSeleccionada;
        private bool _estaGuardando;

        private readonly List<DatosDispositivo> _catalogoActual = new List<DatosDispositivo>();

        private static readonly List<DatosDispositivo> PredeterminadosBase = new List<DatosDispositivo>
        {
            new DatosDispositivo { Nombre = "Refrigerador", Watts = 275, Horas = 24 },
            new DatosDispositivo { Nombre = "Aire Acondicionado (12k BTU)", Watts = 1200, Horas = 5 },
            new DatosDispositivo { Nombre = "Lavadora", Watts = 650, Horas = 0.57 },
            new DatosDispositivo { Nombre = "Secadora de ropa", Watts = 3000, Horas = 0.29 },
            new DatosDispositivo { Nombre = "Microondas", Watts = 1200, Horas = 0.25 },
            new DatosDispositivo { Nombre = "Televisor (LED 40'')", Watts = 80, Horas = 5 },
            new DatosDispositivo { Nombre = "Computadora (Laptop)", Watts = 50, Horas = 8 },
            new DatosDispositivo { Nombre = "Foco LED", Watts = 10.5, Horas = 5 },
            new DatosDispositivo { Nombre = "Plancha", Watts = 1200, Horas = 0.14 },
            new DatosDispositivo { Nombre = "Horno Eléctrico", Watts = 2000, Horas = 0.29 }
        };

        public ObservableCollection<string> ElectrodomesticosDisponibles { get; } = new ObservableCollection<string>();
        public ObservableCollection<PerfilRegulador> ReguladoresDisponibles { get; } = new ObservableCollection<PerfilRegulador>();
        public ObservableCollection<PerfilInstalacion> InstalacionesDisponibles { get; } = new ObservableCollection<PerfilInstalacion>();
        public List<string> PrioridadesDisponibles { get; } = new List<string> { "Alta", "Media", "Baja" };

        public VistaModeloDispositivoPredeterminado()
        {
            RegistrarCommand = new Command(EjecutarRegistro, PuedeRegistrar);
        }

        public string? ElectrodomesticoSeleccionado
        {
            get { return _electrodomesticoSeleccionado; }
            set
            {
                if (_electrodomesticoSeleccionado != value)
                {
                    _electrodomesticoSeleccionado = value;
                    AlCambiarPropiedad(nameof(ElectrodomesticoSeleccionado));
                    AlCambiarPropiedad(nameof(TextoPotenciaEstimada));

                    DatosDispositivo? datos = BuscarEnCatalogo(value);
                    if (datos != null)
                    {
                        HorasUsoTexto = datos.Horas.ToString("0.##", CultureInfo.InvariantCulture);
                    }

                    RegistrarCommand.ChangeCanExecute();
                }
            }
        }

        public string TextoPotenciaEstimada
        {
            get
            {
                DatosDispositivo? datos = BuscarEnCatalogo(ElectrodomesticoSeleccionado);
                if (datos != null)
                {
                    return $"Potencia estimada: {datos.Watts:0.##} W";
                }

                return "Potencia estimada: -- W";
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
                    RegistrarCommand.ChangeCanExecute();
                }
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
                List<Electrodomestico> previos = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);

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

                string? nombreSeleccionadoPrevio = ElectrodomesticoSeleccionado;
                _catalogoActual.Clear();
                ElectrodomesticosDisponibles.Clear();

                foreach (DatosDispositivo item in PredeterminadosBase)
                {
                    _catalogoActual.Add(new DatosDispositivo
                    {
                        Nombre = item.Nombre,
                        Watts = item.Watts,
                        Horas = item.Horas
                    });
                    ElectrodomesticosDisponibles.Add(item.Nombre);
                }

                foreach (Electrodomestico prev in previos)
                {
                    if (!string.IsNullOrWhiteSpace(prev.NombreElectrodomestico) &&
                        BuscarEnCatalogo(prev.NombreElectrodomestico) == null)
                    {
                        double horas = 1.0;
                        if (prev.HorasUsoDecimales > 0)
                        {
                            horas = prev.HorasUsoDecimales;
                        }

                        _catalogoActual.Add(new DatosDispositivo
                        {
                            Nombre = prev.NombreElectrodomestico,
                            Watts = prev.potenciaWatts,
                            Horas = horas
                        });
                        ElectrodomesticosDisponibles.Add(prev.NombreElectrodomestico);
                    }
                }

                if (!string.IsNullOrWhiteSpace(nombreSeleccionadoPrevio) &&
                    ElectrodomesticosDisponibles.Contains(nombreSeleccionadoPrevio))
                {
                    ElectrodomesticoSeleccionado = nombreSeleccionadoPrevio;
                }
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al cargar datos", ex.Message);
            }
        }

        private async Task RegistrarAsync()
        {
            if (string.IsNullOrWhiteSpace(ElectrodomesticoSeleccionado))
            {
                await MostrarAlertaAsync("Campo requerido", "Selecciona un electrodoméstico.");
                return;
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
                double potenciaWatts = 150.0;
                DatosDispositivo? datos = BuscarEnCatalogo(ElectrodomesticoSeleccionado);
                if (datos != null)
                {
                    potenciaWatts = datos.Watts;
                }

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

                Electrodomestico nuevoDispositivo = new Electrodomestico
                {
                    NombreElectrodomestico = ElectrodomesticoSeleccionado.Trim(),
                    potenciaWatts = potenciaWatts,
                    HorasUso = Electrodomestico.ConvertirDecimalAHorasTexto(horasUso),
                    IdUsuario_Fk = idUsuario
                };

                var db = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
                await db.InsertAsync(nuevoDispositivo);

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
                    nuevoDispositivo.IdElectrodomestico,
                    idReguladorAsignar,
                    idInstalacionAsignar,
                    PrioridadSeleccionada);

                ElectrodomesticoSeleccionado = null;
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

                await CargarPerfilesAsync();
                await ServicioNotificaciones.Instancia.VerificarYNotificarPresupuestoAsync(idUsuario);
                await MostrarAlertaAsync("Guardado", "El electrodoméstico se registró en la base de datos.");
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

        private DatosDispositivo? BuscarEnCatalogo(string? nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
            {
                return null;
            }

            foreach (DatosDispositivo item in _catalogoActual)
            {
                if (string.Equals(item.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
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
