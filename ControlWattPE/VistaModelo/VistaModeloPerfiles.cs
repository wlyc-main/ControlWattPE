using System.Collections.ObjectModel;
using System.Windows.Input;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloPerfiles : GestionPropiedades
    {
        private List<Electrodomestico> _todosDispositivos = new List<Electrodomestico>();

        private PerfilRegulador? _reguladorSeleccionado;
        private PerfilInstalacion? _instalacionSeleccionada;

        private string _tipoNuevoPerfil = "Regulador";
        private string _nombre = string.Empty;
        private string _voltajeTexto = "120";
        private string _amperesTexto = string.Empty;
        private string _soporteWattsTexto = string.Empty;

        private double _wattsOcupadosRegulador;
        private double _wattsMaximosRegulador;
        private double _wattsOcupadosInstalacion;
        private double _wattsMaximosInstalacion;
        private double _corrienteInstalacion;

        public List<string> TiposPerfil { get; } = new List<string> { "Regulador", "Instalación" };

        public ObservableCollection<PerfilRegulador> PerfilesGuardados { get; } = new ObservableCollection<PerfilRegulador>();
        public ObservableCollection<PerfilInstalacion> InstalacionesGuardadas { get; } = new ObservableCollection<PerfilInstalacion>();
        public ObservableCollection<Electrodomestico> ElectrodomesticosRegulador { get; } = new ObservableCollection<Electrodomestico>();

        public VistaModeloPerfiles()
        {
            GuardarPerfilCommand = new Command(EjecutarGuardarPerfil);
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
                    ActualizarReguladorAlSeleccionar();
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
                    ActualizarInstalacionAlSeleccionar();
                }
            }
        }

        public string TipoNuevoPerfil
        {
            get { return _tipoNuevoPerfil; }
            set
            {
                if (_tipoNuevoPerfil != value)
                {
                    _tipoNuevoPerfil = value;
                    AlCambiarPropiedad(nameof(TipoNuevoPerfil));
                    AlCambiarPropiedad(nameof(EsRegulador));
                    AlCambiarPropiedad(nameof(EsInstalacion));
                    AlCambiarPropiedad(nameof(TextoResumenNuevoPerfil));
                }
            }
        }

        public bool EsRegulador
        {
            get { return TipoNuevoPerfil == "Regulador"; }
        }

        public bool EsInstalacion
        {
            get { return TipoNuevoPerfil == "Instalación"; }
        }

        public string Nombre
        {
            get { return _nombre; }
            set
            {
                if (_nombre != value)
                {
                    _nombre = value;
                    AlCambiarPropiedad(nameof(Nombre));
                }
            }
        }

        public string VoltajeTexto
        {
            get { return _voltajeTexto; }
            set
            {
                if (_voltajeTexto != value)
                {
                    _voltajeTexto = value;
                    AlCambiarPropiedad(nameof(VoltajeTexto));
                    AlCambiarPropiedad(nameof(TextoResumenNuevoPerfil));
                }
            }
        }

        public string AmperesTexto
        {
            get { return _amperesTexto; }
            set
            {
                if (_amperesTexto != value)
                {
                    _amperesTexto = value;
                    AlCambiarPropiedad(nameof(AmperesTexto));
                    AlCambiarPropiedad(nameof(TextoResumenNuevoPerfil));
                }
            }
        }

        public string SoporteWattsTexto
        {
            get { return _soporteWattsTexto; }
            set
            {
                if (_soporteWattsTexto != value)
                {
                    _soporteWattsTexto = value;
                    AlCambiarPropiedad(nameof(SoporteWattsTexto));
                    AlCambiarPropiedad(nameof(TextoResumenNuevoPerfil));
                }
            }
        }

        public string TextoResumenNuevoPerfil
        {
            get
            {
                double v;
                double w;
                double a;
                IntentarConvertirPositivo(VoltajeTexto, out v);
                IntentarConvertirPositivo(SoporteWattsTexto, out w);
                IntentarConvertirPositivo(AmperesTexto, out a);

                if (EsInstalacion)
                {
                    double kw = 0.0;
                    if (w > 0)
                    {
                        kw = w / 1000.0;
                    }

                    return $"Equivalente a guardar: {kw:0.##} kW a {v:0.##} V";
                }

                if (w > 0 && v > 0 && a <= 0)
                {
                    return $"Amperes calculados: {(w / v):0.##} A (Capacidad: {w:0.##} W)";
                }

                if (a > 0 && v > 0 && w <= 0)
                {
                    return $"Soporte calculado: {(v * a):0.##} W";
                }

                if (w > 0)
                {
                    return $"Soporte máximo: {w:0.##} W";
                }

                return "Ingresa el soporte en Watts de tu regulador o instalación.";
            }
        }

        public bool SinPerfiles
        {
            get { return PerfilesGuardados.Count == 0; }
        }

        public bool SinInstalaciones
        {
            get { return InstalacionesGuardadas.Count == 0; }
        }

        public bool SinConectadosRegulador
        {
            get { return ElectrodomesticosRegulador.Count == 0; }
        }

        public string TextoCapacidadRegulador
        {
            get
            {
                if (ReguladorSeleccionado == null)
                {
                    return "Selecciona un regulador";
                }

                return $"Capacidad máxima: {_wattsMaximosRegulador:0.##} W ({ReguladorSeleccionado.Voltaje:0} V / {ReguladorSeleccionado.Amperes:0.##} A)";
            }
        }

        public string TextoConsumoRegulador
        {
            get
            {
                if (ReguladorSeleccionado == null || _wattsMaximosRegulador <= 0)
                {
                    return "Consumo ocupado: 0 W (0%)";
                }

                double porcentaje = ReguladorSeleccionado.CalcularPorcentajeCarga(_wattsOcupadosRegulador);
                return $"Consumo ocupado: {_wattsOcupadosRegulador:0.##} W ({porcentaje:0.0}%)";
            }
        }

        public double ProgresoRegulador
        {
            get
            {
                if (_wattsMaximosRegulador <= 0)
                {
                    return 0.0;
                }

                double progreso = _wattsOcupadosRegulador / _wattsMaximosRegulador;
                if (progreso < 0.0)
                {
                    progreso = 0.0;
                }
                else if (progreso > 1.0)
                {
                    progreso = 1.0;
                }

                return progreso;
            }
        }

        public bool ReguladorExcedido
        {
            get { return _wattsMaximosRegulador > 0 && _wattsOcupadosRegulador >= _wattsMaximosRegulador; }
        }

        public Color ColorBarraRegulador
        {
            get
            {
                if (ReguladorExcedido)
                {
                    return Colors.Red;
                }

                return Colors.SeaGreen;
            }
        }

        public string TextoCapacidadInstalacion
        {
            get
            {
                if (InstalacionSeleccionada == null)
                {
                    return "Selecciona una instalación";
                }

                return $"Capacidad máxima: {_wattsMaximosInstalacion:0.##} W ({InstalacionSeleccionada.TotalKw:0.##} kW - {InstalacionSeleccionada.Voltaje:0} V)";
            }
        }

        public string TextoConsumoInstalacion
        {
            get
            {
                if (InstalacionSeleccionada == null || _wattsMaximosInstalacion <= 0)
                {
                    return "Consumo ocupado: 0 W (0%)";
                }

                double porcentaje = InstalacionSeleccionada.CalcularPorcentajeCarga(_wattsOcupadosInstalacion);
                return $"Consumo ocupado: {_wattsOcupadosInstalacion:0.##} W ({porcentaje:0.0}%) | I total: {_corrienteInstalacion:0.00} A";
            }
        }

        public double ProgresoInstalacion
        {
            get
            {
                if (_wattsMaximosInstalacion <= 0)
                {
                    return 0.0;
                }

                double progreso = _wattsOcupadosInstalacion / _wattsMaximosInstalacion;
                if (progreso < 0.0)
                {
                    progreso = 0.0;
                }
                else if (progreso > 1.0)
                {
                    progreso = 1.0;
                }

                return progreso;
            }
        }

        public bool InstalacionExcedida
        {
            get { return _wattsMaximosInstalacion > 0 && _wattsOcupadosInstalacion >= _wattsMaximosInstalacion; }
        }

        public Color ColorBarraInstalacion
        {
            get
            {
                if (InstalacionExcedida)
                {
                    return Colors.Red;
                }

                return Colors.SeaGreen;
            }
        }

        public ICommand GuardarPerfilCommand { get; }

        private async void EjecutarGuardarPerfil()
        {
            await GuardarPerfilAsync();
        }

        private async void ActualizarReguladorAlSeleccionar()
        {
            await ActualizarResumenReguladorAsync(true);
        }

        private async void ActualizarInstalacionAlSeleccionar()
        {
            await ActualizarResumenInstalacionAsync(true);
        }

        public async Task CargarPerfilesAsync()
        {
            try
            {
                int idUsuario = ObtenerIdUsuarioActual();
                List<PerfilRegulador> reguladores = await ServicioBaseDatos.Instancia.ObtenerReguladoresUsuarioAsync(idUsuario);
                List<PerfilInstalacion> instalaciones = await ServicioBaseDatos.Instancia.ObtenerInstalacionesUsuarioAsync(idUsuario);
                _todosDispositivos = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);

                int idRegPrevio = 0;
                if (ReguladorSeleccionado != null)
                {
                    idRegPrevio = ReguladorSeleccionado.IdRegulador;
                }

                PerfilesGuardados.Clear();
                foreach (PerfilRegulador reg in reguladores)
                {
                    PerfilesGuardados.Add(reg);
                }

                _reguladorSeleccionado = BuscarReguladorPorId(PerfilesGuardados, idRegPrevio);
                if (_reguladorSeleccionado == null && PerfilesGuardados.Count > 0)
                {
                    _reguladorSeleccionado = PerfilesGuardados[0];
                }

                int idInstPrevia = 0;
                if (InstalacionSeleccionada != null)
                {
                    idInstPrevia = InstalacionSeleccionada.IdInstalacion;
                }

                InstalacionesGuardadas.Clear();
                foreach (PerfilInstalacion inst in instalaciones)
                {
                    InstalacionesGuardadas.Add(inst);
                }

                _instalacionSeleccionada = BuscarInstalacionPorId(InstalacionesGuardadas, idInstPrevia);
                if (_instalacionSeleccionada == null && InstalacionesGuardadas.Count > 0)
                {
                    _instalacionSeleccionada = InstalacionesGuardadas[0];
                }

                AlCambiarPropiedad(nameof(SinPerfiles));
                AlCambiarPropiedad(nameof(SinInstalaciones));
                AlCambiarPropiedad(nameof(ReguladorSeleccionado));
                AlCambiarPropiedad(nameof(InstalacionSeleccionada));

                await ActualizarResumenReguladorAsync(false);
                await ActualizarResumenInstalacionAsync(false);
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al cargar perfiles", ex.Message);
            }
        }

        public async Task DesconectarDeReguladorAsync(Electrodomestico? dispositivo)
        {
            if (dispositivo == null)
            {
                return;
            }

            ServicioBaseDatos.Instancia.GuardarAsociacionElectrodomestico(
                dispositivo.IdElectrodomestico,
                0,
                dispositivo.IdInstalacionAsignada,
                dispositivo.PrioridadUso);

            await CargarPerfilesAsync();
        }

        private async Task ActualizarResumenReguladorAsync(bool notificarSiExcede)
        {
            ElectrodomesticosRegulador.Clear();

            if (ReguladorSeleccionado == null)
            {
                _wattsOcupadosRegulador = 0;
                _wattsMaximosRegulador = 0;
            }
            else
            {
                _wattsMaximosRegulador = ReguladorSeleccionado.CalcularPotenciaMaxima();
                double wattsOcupados = 0;

                foreach (Electrodomestico item in _todosDispositivos)
                {
                    if (item.IdReguladorAsignado == ReguladorSeleccionado.IdRegulador)
                    {
                        ElectrodomesticosRegulador.Add(item);
                        wattsOcupados += item.potenciaWatts;
                    }
                }

                _wattsOcupadosRegulador = wattsOcupados;
            }

            AlCambiarPropiedad(nameof(SinConectadosRegulador));
            AlCambiarPropiedad(nameof(TextoCapacidadRegulador));
            AlCambiarPropiedad(nameof(TextoConsumoRegulador));
            AlCambiarPropiedad(nameof(ProgresoRegulador));
            AlCambiarPropiedad(nameof(ReguladorExcedido));
            AlCambiarPropiedad(nameof(ColorBarraRegulador));

            if (notificarSiExcede && ReguladorExcedido && ReguladorSeleccionado != null)
            {
                await ServicioNotificaciones.Instancia.NotificarExcesoConsumoReguladorAsync(
                    ReguladorSeleccionado.ToString(),
                    _wattsOcupadosRegulador,
                    _wattsMaximosRegulador);
            }
        }

        private async Task ActualizarResumenInstalacionAsync(bool notificarSiExcede)
        {
            if (InstalacionSeleccionada == null)
            {
                _wattsOcupadosInstalacion = 0;
                _wattsMaximosInstalacion = 0;
                _corrienteInstalacion = 0;
            }
            else
            {
                _wattsMaximosInstalacion = InstalacionSeleccionada.CalcularPotenciaMaximaWatts();
                double wattsOcupados = 0;

                foreach (Electrodomestico dispositivo in _todosDispositivos)
                {
                    if (dispositivo.IdInstalacionAsignada == InstalacionSeleccionada.IdInstalacion)
                    {
                        wattsOcupados += dispositivo.potenciaWatts;
                    }
                }

                _wattsOcupadosInstalacion = wattsOcupados;
                _corrienteInstalacion = InstalacionSeleccionada.CalcularCorrienteTotal(_wattsOcupadosInstalacion);
            }

            AlCambiarPropiedad(nameof(TextoCapacidadInstalacion));
            AlCambiarPropiedad(nameof(TextoConsumoInstalacion));
            AlCambiarPropiedad(nameof(ProgresoInstalacion));
            AlCambiarPropiedad(nameof(InstalacionExcedida));
            AlCambiarPropiedad(nameof(ColorBarraInstalacion));

            if (notificarSiExcede && InstalacionExcedida && InstalacionSeleccionada != null)
            {
                await ServicioNotificaciones.Instancia.NotificarExcesoConsumoInstalacionAsync(
                    InstalacionSeleccionada.NombreMostrar,
                    _wattsOcupadosInstalacion,
                    _wattsMaximosInstalacion);
            }
        }

        private async Task GuardarPerfilAsync()
        {
            double voltaje;
            if (!IntentarConvertirPositivo(VoltajeTexto, out voltaje))
            {
                await MostrarAlertaAsync("Dato inválido", "Ingresa un voltaje válido mayor a 0.");
                return;
            }

            try
            {
                var db = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
                int idUsuario = ObtenerIdUsuarioActual();

                if (EsInstalacion)
                {
                    double wattsSoporte;
                    if (!IntentarConvertirPositivo(SoporteWattsTexto, out wattsSoporte))
                    {
                        await MostrarAlertaAsync("Dato inválido", "Ingresa el soporte en Watts de tu instalación mayor a 0.");
                        return;
                    }

                    PerfilInstalacion nuevaInstalacion = new PerfilInstalacion
                    {
                        TotalKw = Math.Round(wattsSoporte / 1000.0, 2),
                        Voltaje = voltaje,
                        IdUsuario_Fk = idUsuario
                    };

                    await db.InsertAsync(nuevaInstalacion);
                    await CargarPerfilesAsync();

                    PerfilInstalacion? creada = BuscarInstalacionPorId(InstalacionesGuardadas, nuevaInstalacion.IdInstalacion);
                    if (creada != null)
                    {
                        InstalacionSeleccionada = creada;
                    }

                    SoporteWattsTexto = string.Empty;
                    await MostrarAlertaAsync("Guardado", "Instalación eléctrica guardada correctamente.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(Nombre))
                {
                    await MostrarAlertaAsync("Campo requerido", "Ingresa el nombre del regulador.");
                    return;
                }

                double amperes;
                double soporteWattsReg;
                double amperesIngresados;
                if (IntentarConvertirPositivo(SoporteWattsTexto, out soporteWattsReg))
                {
                    amperes = Math.Round(soporteWattsReg / voltaje, 2);
                }
                else if (IntentarConvertirPositivo(AmperesTexto, out amperesIngresados))
                {
                    amperes = amperesIngresados;
                }
                else
                {
                    await MostrarAlertaAsync("Dato inválido", "Ingresa el soporte en Watts o los Amperes del regulador.");
                    return;
                }

                PerfilRegulador nuevoPerfil = new PerfilRegulador
                {
                    NombreRegulador = Nombre.Trim(),
                    Voltaje = voltaje,
                    Amperes = amperes,
                    IdUsuario_Fk = idUsuario
                };

                await db.InsertAsync(nuevoPerfil);
                await CargarPerfilesAsync();

                PerfilRegulador? creado = BuscarReguladorPorId(PerfilesGuardados, nuevoPerfil.IdRegulador);
                if (creado != null)
                {
                    ReguladorSeleccionado = creado;
                }

                Nombre = string.Empty;
                AmperesTexto = string.Empty;
                SoporteWattsTexto = string.Empty;

                await MostrarAlertaAsync("Guardado", "Regulador guardado correctamente.");
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al guardar", ex.Message);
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
