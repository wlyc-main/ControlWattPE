using System.Collections.ObjectModel;
using System.Windows.Input;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloConsumos : GestionPropiedades
    {
        private string _periodoSeleccionado = "Mensual";
        private double _consumoTotalKwh;
        private double _consumoPromedioWatts;
        private DesgloseCosto _desgloseActual = new DesgloseCosto();
        private string _textoRecomendacion = "Registra electrodomésticos para obtener recomendaciones de ahorro.";

        public ObservableCollection<Electrodomestico> Dispositivos { get; } = new ObservableCollection<Electrodomestico>();

        public VistaModeloConsumos()
        {
            SeleccionarPeriodoCommand = new Command<string>(SeleccionarPeriodo);
        }

        public bool SinDispositivos
        {
            get { return Dispositivos.Count == 0; }
        }

        public Color ColorMensual
        {
            get
            {
                if (_periodoSeleccionado == "Mensual")
                {
                    return Colors.DarkGreen;
                }

                return Colors.SeaGreen;
            }
        }

        public Color ColorSemestral
        {
            get
            {
                if (_periodoSeleccionado == "Semestral")
                {
                    return Colors.DarkGreen;
                }

                return Colors.SeaGreen;
            }
        }

        public Color ColorAnual
        {
            get
            {
                if (_periodoSeleccionado == "Anual")
                {
                    return Colors.DarkGreen;
                }

                return Colors.SeaGreen;
            }
        }

        public string TextoPeriodoActual
        {
            get { return $"Periodo: {_periodoSeleccionado}"; }
        }

        public string TextoConsumoTotal
        {
            get { return $"Consumo Total ({_periodoSeleccionado}): {_consumoTotalKwh:0.00} kWh"; }
        }

        public string TextoConsumoPromedio
        {
            get { return $"Consumo Promedio (W): {_consumoPromedioWatts:0.0} W"; }
        }

        public string TextoBasico
        {
            get { return $"Básico ({_desgloseActual.KwhBasico:0.##} kWh x $1.110): ${_desgloseActual.CostoBasico:0.00}"; }
        }

        public string TextoIntermedio
        {
            get { return $"Intermedio ({_desgloseActual.KwhIntermedio:0.##} kWh x $1.349): ${_desgloseActual.CostoIntermedio:0.00}"; }
        }

        public string TextoExcedente
        {
            get { return $"Excedente ({_desgloseActual.KwhExcedente:0.##} kWh x $3.944): ${_desgloseActual.CostoExcedente:0.00}"; }
        }

        public string TextoSubtotal
        {
            get { return $"Subtotal Energía: ${_desgloseActual.Subtotal:0.00}"; }
        }

        public string TextoIva
        {
            get { return $"IVA (16%): ${_desgloseActual.Iva:0.00}"; }
        }

        public string TextoCostoEstimado
        {
            get { return $"Total a pagar: ${_desgloseActual.Total:0.00} MXN"; }
        }

        public string TextoRecomendacion
        {
            get { return _textoRecomendacion; }
        }

        public ICommand SeleccionarPeriodoCommand { get; }

        private void SeleccionarPeriodo(string periodo)
        {
            if (!string.IsNullOrWhiteSpace(periodo) && _periodoSeleccionado != periodo)
            {
                _periodoSeleccionado = periodo;
                RecalcularTotales();
            }
        }

        public async Task CargarConsumosAsync()
        {
            try
            {
                int idUsuario = ObtenerIdUsuarioActual();
                List<Electrodomestico> lista = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);

                Dispositivos.Clear();
                foreach (Electrodomestico dispositivo in lista)
                {
                    Dispositivos.Add(dispositivo);
                }

                RecalcularTotales();
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al cargar consumos", ex.Message);
            }
        }

        public async Task EliminarDispositivoAsync(Electrodomestico? dispositivo)
        {
            if (dispositivo == null || dispositivo.IdElectrodomestico <= 0)
            {
                return;
            }

            try
            {
                await ServicioBaseDatos.Instancia.EliminarElectrodomesticoAsync(dispositivo.IdElectrodomestico);
                await CargarConsumosAsync();
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al eliminar", ex.Message);
            }
        }

        private void RecalcularTotales()
        {
            int meses = 1;
            if (_periodoSeleccionado == "Semestral")
            {
                meses = 6;
            }
            else if (_periodoSeleccionado == "Anual")
            {
                meses = 12;
            }

            double kwhMensuales = 0.0;
            double sumaWatts = 0.0;
            foreach (Electrodomestico dispositivo in Dispositivos)
            {
                kwhMensuales += dispositivo.CalcularConsumoMensual();
                sumaWatts += dispositivo.potenciaWatts;
            }

            _consumoTotalKwh = kwhMensuales * meses;
            if (Dispositivos.Count > 0)
            {
                _consumoPromedioWatts = sumaWatts / Dispositivos.Count;
            }
            else
            {
                _consumoPromedioWatts = 0.0;
            }

            string tarifaGuardada = Preferences.Default.Get($"presupuesto_tarifa_u{ObtenerIdUsuarioActual()}", "Automática (CFE)");
            DesgloseCosto desgloseMes = Tarifa.CalcularDesgloseMensual(kwhMensuales, tarifaGuardada);

            _desgloseActual = new DesgloseCosto
            {
                KwhTotales = desgloseMes.KwhTotales * meses,
                KwhBasico = desgloseMes.KwhBasico * meses,
                CostoBasico = desgloseMes.CostoBasico * meses,
                KwhIntermedio = desgloseMes.KwhIntermedio * meses,
                CostoIntermedio = desgloseMes.CostoIntermedio * meses,
                KwhExcedente = desgloseMes.KwhExcedente * meses,
                CostoExcedente = desgloseMes.CostoExcedente * meses,
                Subtotal = desgloseMes.Subtotal * meses,
                Iva = desgloseMes.Iva * meses,
                Total = desgloseMes.Total * meses
            };

            Electrodomestico? candidato = ObtenerCandidatoRecomendacion(Dispositivos);
            if (candidato == null)
            {
                _textoRecomendacion = "Registra electrodomésticos para obtener recomendaciones de ahorro.";
            }
            else if (candidato.HorasUsoDecimales > 4)
            {
                _textoRecomendacion = $"Reduce horas de uso de {candidato.NombreElectrodomestico} ({candidato.CalcularConsumoMensual():0.0} kWh/mes).";
            }
            else
            {
                _textoRecomendacion = $"Desconecta {candidato.NombreElectrodomestico} cuando no lo uses para ahorrar.";
            }

            AlCambiarPropiedad(nameof(SinDispositivos));
            AlCambiarPropiedad(nameof(ColorMensual));
            AlCambiarPropiedad(nameof(ColorSemestral));
            AlCambiarPropiedad(nameof(ColorAnual));
            AlCambiarPropiedad(nameof(TextoPeriodoActual));
            AlCambiarPropiedad(nameof(TextoConsumoTotal));
            AlCambiarPropiedad(nameof(TextoConsumoPromedio));
            AlCambiarPropiedad(nameof(TextoBasico));
            AlCambiarPropiedad(nameof(TextoIntermedio));
            AlCambiarPropiedad(nameof(TextoExcedente));
            AlCambiarPropiedad(nameof(TextoSubtotal));
            AlCambiarPropiedad(nameof(TextoIva));
            AlCambiarPropiedad(nameof(TextoCostoEstimado));
            AlCambiarPropiedad(nameof(TextoRecomendacion));
        }
    }
}
