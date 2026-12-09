using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;

namespace ControlWattPE.Utilerias
{
    public class GestionPropiedades : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public void AlCambiarPropiedad([CallerMemberName] string nombrepropiedad = "")
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(nombrepropiedad));
            }
        }

        protected static Page? ObtenerPaginaActual()
        {
            if (Application.Current != null && Application.Current.Windows.Count > 0)
            {
                return Application.Current.Windows[0].Page;
            }

            return null;
        }

        protected static async Task MostrarAlertaAsync(string titulo, string mensaje)
        {
            Page? pagina = ObtenerPaginaActual();
            if (pagina != null)
            {
                await pagina.DisplayAlertAsync(titulo, mensaje, "Aceptar");
            }
        }

        protected static int ObtenerIdUsuarioActual()
        {
            if (ServicioUsuarios.Instancia.UsuarioActual != null &&
                ServicioUsuarios.Instancia.UsuarioActual.IdUsuario > 0)
            {
                return ServicioUsuarios.Instancia.UsuarioActual.IdUsuario;
            }

            return 1;
        }

        protected static bool IntentarConvertirPositivo(string? texto, out double valor)
        {
            valor = 0;
            if (string.IsNullOrWhiteSpace(texto))
            {
                return false;
            }

            string textoNormalizado = texto.Replace(',', '.');
            bool convertido = double.TryParse(
                textoNormalizado,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out valor);

            return convertido && valor > 0;
        }

        protected static int ObtenerPesoPrioridad(string? prioridad)
        {
            if (prioridad == "Baja")
            {
                return 0;
            }
            else if (prioridad == "Alta")
            {
                return 2;
            }

            return 1;
        }

        protected static Electrodomestico? ObtenerCandidatoRecomendacion(IList<Electrodomestico> lista)
        {
            if (lista.Count == 0)
            {
                return null;
            }

            Electrodomestico candidato = lista[0];
            int mejorPeso = ObtenerPesoPrioridad(candidato.PrioridadUso);
            double mayorConsumo = candidato.CalcularConsumoMensual();

            for (int i = 1; i < lista.Count; i++)
            {
                Electrodomestico actual = lista[i];
                int pesoActual = ObtenerPesoPrioridad(actual.PrioridadUso);
                double consumoActual = actual.CalcularConsumoMensual();

                if (pesoActual < mejorPeso || (pesoActual == mejorPeso && consumoActual > mayorConsumo))
                {
                    candidato = actual;
                    mejorPeso = pesoActual;
                    mayorConsumo = consumoActual;
                }
            }

            return candidato;
        }
    }
}
