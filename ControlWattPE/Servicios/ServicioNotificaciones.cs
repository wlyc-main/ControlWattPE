using ControlWattPE.Modelo;

#if ANDROID
using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
#endif

#if WINDOWS
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
#endif

namespace ControlWattPE.Servicios
{
    public class ServicioNotificaciones
    {
#if ANDROID
        private const string CanalId = "controlwatt_alertas";
        private const string CanalNombre = "Alertas de ControlWatt PE";
        private int _contadorNotificaciones = 1000;
#endif

        private static ServicioNotificaciones? _instancia;

        public static ServicioNotificaciones Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new ServicioNotificaciones();
                }

                return _instancia;
            }
        }

        public async Task EnviarNotificacionAsync(string titulo, string mensaje)
        {
            if (string.IsNullOrWhiteSpace(titulo) && string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            bool enviadaNativa = false;

#if ANDROID
            enviadaNativa = EnviarAndroid(titulo, mensaje);
#elif WINDOWS
            enviadaNativa = EnviarWindows(titulo, mensaje);
#endif

            if (!enviadaNativa)
            {
                if (Microsoft.Maui.Controls.Application.Current != null &&
                    Microsoft.Maui.Controls.Application.Current.Windows.Count > 0)
                {
                    Page? pagina = Microsoft.Maui.Controls.Application.Current.Windows[0].Page;
                    if (pagina != null)
                    {
                        await pagina.DisplayAlertAsync(titulo, mensaje, "Aceptar");
                    }
                }
            }
        }

        public Task NotificarExcesoPresupuestoAsync(double gastoActual, double limitePresupuesto)
        {
            string mensaje = $"Tu gasto estimado (${gastoActual:0.00} MXN) superó tu presupuesto límite (${limitePresupuesto:0.00} MXN).";
            return EnviarNotificacionAsync("Exceso de presupuesto", mensaje);
        }

        public Task NotificarExcesoConsumoReguladorAsync(string nombreRegulador, double wattsOcupados, double wattsMaximos)
        {
            string mensaje = $"El regulador \"{nombreRegulador}\" superó su límite ({wattsOcupados:0.##} W / {wattsMaximos:0.##} W).";
            return EnviarNotificacionAsync("Exceso de consumo en regulador", mensaje);
        }

        public Task NotificarExcesoConsumoInstalacionAsync(string nombreInstalacion, double wattsOcupados, double wattsMaximos)
        {
            string mensaje = $"La instalación \"{nombreInstalacion}\" superó su límite ({wattsOcupados:0.##} W / {wattsMaximos:0.##} W).";
            return EnviarNotificacionAsync("Exceso de consumo en instalación", mensaje);
        }

        public async Task VerificarYNotificarPresupuestoAsync(int idUsuario)
        {
            double limite = Preferences.Default.Get($"presupuesto_limite_u{idUsuario}", 0.0);
            if (limite <= 0)
            {
                return;
            }

            List<Electrodomestico> dispositivos = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(idUsuario);
            double totalKwhMes = 0.0;
            foreach (Electrodomestico dispositivo in dispositivos)
            {
                totalKwhMes += dispositivo.CalcularConsumoMensual();
            }

            string tarifaGuardada = Preferences.Default.Get($"presupuesto_tarifa_u{idUsuario}", "Automática (CFE)");
            double gastoTotal = Tarifa.CalcularDesgloseMensual(totalKwhMes, tarifaGuardada).Total;

            if (gastoTotal >= limite)
            {
                await NotificarExcesoPresupuestoAsync(gastoTotal, limite);
            }
        }

#if ANDROID
        private bool EnviarAndroid(string titulo, string mensaje)
        {
            try
            {
                var contexto = Android.App.Application.Context;

                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    Permission estado = ContextCompat.CheckSelfPermission(contexto, Android.Manifest.Permission.PostNotifications);
                    if (estado != Permission.Granted)
                    {
                        if (Platform.CurrentActivity != null)
                        {
                            ActivityCompat.RequestPermissions(
                                Platform.CurrentActivity,
                                new string[] { Android.Manifest.Permission.PostNotifications },
                                1001);
                        }

                        return false;
                    }
                }

                NotificationManager? manager = NotificationManager.FromContext(contexto);
                if (manager == null)
                {
                    return false;
                }

                if (OperatingSystem.IsAndroidVersionAtLeast(26))
                {
                    NotificationChannel canal = new NotificationChannel(CanalId, CanalNombre, NotificationImportance.High);
                    canal.Description = "Notificaciones de exceso de consumo y presupuesto";
                    manager.CreateNotificationChannel(canal);
                }

                NotificationCompat.BigTextStyle estilo = new NotificationCompat.BigTextStyle();
                estilo.BigText(mensaje);

                NotificationCompat.Builder builder = new NotificationCompat.Builder(contexto, CanalId);
                builder.SetContentTitle(titulo);
                builder.SetContentText(mensaje);
                builder.SetStyle(estilo);
                builder.SetSmallIcon(Android.Resource.Drawable.IcDialogAlert);
                builder.SetPriority(NotificationCompat.PriorityHigh);
                builder.SetAutoCancel(true);

                Notification? notificacion = builder.Build();
                if (notificacion != null)
                {
                    _contadorNotificaciones++;
                    int id = _contadorNotificaciones;
                    manager.Notify(id, notificacion);
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }
#endif

#if WINDOWS
        private bool EnviarWindows(string titulo, string mensaje)
        {
            try
            {
                AppNotification notificacion = new AppNotificationBuilder()
                    .AddText(titulo)
                    .AddText(mensaje)
                    .BuildNotification();

                AppNotificationManager.Default.Show(notificacion);
                return true;
            }
            catch
            {
                return false;
            }
        }
#endif
    }
}
