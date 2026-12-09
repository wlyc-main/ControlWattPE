using System.Globalization;
using System.Windows.Input;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloPresupuesto : GestionPropiedades
    {
        private string _limitePresupuestoTexto = string.Empty;
        private string? _tarifaSeleccionada;
        private double _limitePresupuesto;
        private double _gastoAcumulado;
        private bool _notificacionEnviada;

        public List<string> TarifasDisponibles { get; } = new List<string>
        {
            "Automática (CFE)",
            "Básico",
            "Intermedio",
            "Excedente"
        };

        public VistaModeloPresupuesto()
        {
            GuardarPresupuestoCommand = new Command(EjecutarGuardarPresupuesto);
        }

        public string LimitePresupuestoTexto
        {
            get { return _limitePresupuestoTexto; }
            set
            {
                if (_limitePresupuestoTexto != value)
                {
                    _limitePresupuestoTexto = value;
                    AlCambiarPropiedad(nameof(LimitePresupuestoTexto));
                }
            }
        }

        public string? TarifaSeleccionada
        {
            get { return _tarifaSeleccionada; }
            set
            {
                if (_tarifaSeleccionada != value)
                {
                    _tarifaSeleccionada = value;
                    AlCambiarPropiedad(nameof(TarifaSeleccionada));
                }
            }
        }

        public string TextoPresupuestoActual
        {
            get { return $"Presupuesto actual: ${_limitePresupuesto:0.00}"; }
        }

        public string TextoGastoAcumulado
        {
            get { return $"Gasto acumulado estimado (con IVA): ${_gastoAcumulado:0.00}"; }
        }

        public bool EstaExcedido
        {
            get { return _limitePresupuesto > 0 && _gastoAcumulado >= _limitePresupuesto; }
        }

        public Color ColorBarraPresupuesto
        {
            get
            {
                if (EstaExcedido)
                {
                    return Colors.Red;
                }

                return Colors.SeaGreen;
            }
        }

        public string TextoEstadoPresupuesto
        {
            get
            {
                if (_limitePresupuesto <= 0)
                {
                    return "Fija un presupuesto mensual para comenzar el seguimiento.";
                }

                double porcentaje = (_gastoAcumulado / _limitePresupuesto) * 100.0;
                if (EstaExcedido)
                {
                    return $"¡Presupuesto excedido! ({porcentaje:0.0}% del límite)";
                }

                return $"Presupuesto ocupado: {porcentaje:0.0}%";
            }
        }

        public double ProgresoPresupuesto
        {
            get
            {
                if (_limitePresupuesto <= 0)
                {
                    return 0.0;
                }

                double progreso = _gastoAcumulado / _limitePresupuesto;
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

        public ICommand GuardarPresupuestoCommand { get; }

        private async void EjecutarGuardarPresupuesto()
        {
            await GuardarPresupuestoAsync();
        }

        public async Task ActualizarResumenAsync()
        {
            try
            {
                int idUsuario = ObtenerIdUsuarioActual();
                List<Electrodomestico> dispositivos = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);

                double totalKwhMes = 0.0;
                foreach (Electrodomestico dispositivo in dispositivos)
                {
                    totalKwhMes += dispositivo.CalcularConsumoMensual();
                }

                string tarifaGuardada = Preferences.Default.Get($"presupuesto_tarifa_u{idUsuario}", "Automática (CFE)");
                _limitePresupuesto = Preferences.Default.Get($"presupuesto_limite_u{idUsuario}", 0.0);

                if (string.IsNullOrWhiteSpace(LimitePresupuestoTexto) && _limitePresupuesto > 0)
                {
                    LimitePresupuestoTexto = _limitePresupuesto.ToString("0.##", CultureInfo.InvariantCulture);
                }

                if (string.IsNullOrWhiteSpace(TarifaSeleccionada))
                {
                    TarifaSeleccionada = tarifaGuardada;
                }

                _gastoAcumulado = Tarifa.CalcularDesgloseMensual(totalKwhMes, tarifaGuardada).Total;

                AlCambiarPropiedad(nameof(TextoPresupuestoActual));
                AlCambiarPropiedad(nameof(TextoGastoAcumulado));
                AlCambiarPropiedad(nameof(EstaExcedido));
                AlCambiarPropiedad(nameof(ColorBarraPresupuesto));
                AlCambiarPropiedad(nameof(TextoEstadoPresupuesto));
                AlCambiarPropiedad(nameof(ProgresoPresupuesto));

                if (EstaExcedido && !_notificacionEnviada)
                {
                    _notificacionEnviada = true;
                    await ServicioNotificaciones.Instancia.NotificarExcesoPresupuestoAsync(_gastoAcumulado, _limitePresupuesto);
                }
                else if (!EstaExcedido)
                {
                    _notificacionEnviada = false;
                }
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al actualizar resumen", ex.Message);
            }
        }

        private async Task GuardarPresupuestoAsync()
        {
            double limite;
            if (!IntentarConvertirPositivo(LimitePresupuestoTexto, out limite))
            {
                await MostrarAlertaAsync("Dato inválido", "Ingresa un límite de presupuesto válido mayor a 0.");
                return;
            }

            if (string.IsNullOrWhiteSpace(TarifaSeleccionada))
            {
                await MostrarAlertaAsync("Campo requerido", "Selecciona un tipo de tarifa.");
                return;
            }

            int idUsuario = ObtenerIdUsuarioActual();
            Preferences.Default.Set($"presupuesto_limite_u{idUsuario}", limite);
            Preferences.Default.Set($"presupuesto_tarifa_u{idUsuario}", TarifaSeleccionada);

            _notificacionEnviada = false;
            await ActualizarResumenAsync();
            await MostrarAlertaAsync("Guardado", "Presupuesto guardado correctamente.");
        }
    }
}
