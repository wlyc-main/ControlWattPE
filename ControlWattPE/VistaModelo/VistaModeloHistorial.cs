using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using ControlWattPE.Modelo;
using ControlWattPE.Servicios;
using ControlWattPE.Utilerias;

namespace ControlWattPE.VistaModelo
{
    public class VistaModeloHistorial : GestionPropiedades
    {
        private Electrodomestico? _electrodomesticoSeleccionado;
        private bool _estaCargando;

        public ObservableCollection<Electrodomestico> Electrodomesticos { get; } = new ObservableCollection<Electrodomestico>();

        public bool SinRegistros
        {
            get { return Electrodomesticos.Count == 0; }
        }

        public string TextoTotalDispositivos
        {
            get { return $"Electrodomésticos registrados: {Electrodomesticos.Count}"; }
        }

        public VistaModeloHistorial()
        {
            ExportarCommand = new Command(EjecutarExportar);
            ImportarCommand = new Command(EjecutarImportar);
            BorrarHistorialCommand = new Command(EjecutarBorrarHistorial);
        }

        private string CarpetaExportaciones
        {
            get { return Path.Combine(FileSystem.AppDataDirectory, "Exportaciones"); }
        }

        public Electrodomestico? ElectrodomesticoSeleccionado
        {
            get { return _electrodomesticoSeleccionado; }
            set
            {
                if (_electrodomesticoSeleccionado != value)
                {
                    _electrodomesticoSeleccionado = value;
                    AlCambiarPropiedad(nameof(ElectrodomesticoSeleccionado));
                }
            }
        }

        public bool EstaCargando
        {
            get { return _estaCargando; }
            private set
            {
                if (_estaCargando != value)
                {
                    _estaCargando = value;
                    AlCambiarPropiedad(nameof(EstaCargando));
                }
            }
        }

        public ICommand ExportarCommand { get; }
        public ICommand ImportarCommand { get; }
        public ICommand BorrarHistorialCommand { get; }

        private async void EjecutarExportar()
        {
            await ExportarElectrodomesticosAsync();
        }

        private async void EjecutarImportar()
        {
            await ImportarElectrodomesticosAsync();
        }

        private async void EjecutarBorrarHistorial()
        {
            await BorrarHistorialAsync();
        }

        public async Task CargarHistorialAsync()
        {
            EstaCargando = true;
            try
            {
                List<Electrodomestico> lista = await ServicioBaseDatos.Instancia.ObtenerElectrodomesticosUsuarioAsync(ObtenerIdUsuarioActual());

                Electrodomesticos.Clear();
                foreach (Electrodomestico item in lista)
                {
                    Electrodomesticos.Add(item);
                }

                AlCambiarPropiedad(nameof(SinRegistros));
                AlCambiarPropiedad(nameof(TextoTotalDispositivos));
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al cargar lista", ex.Message);
            }
            finally
            {
                EstaCargando = false;
            }
        }

        private async Task ExportarElectrodomesticosAsync()
        {
            if (Electrodomesticos.Count == 0)
            {
                await MostrarAlertaAsync("Lista vacía", "No tienes electrodomésticos registrados para exportar.");
                return;
            }

            try
            {
                Directory.CreateDirectory(CarpetaExportaciones);
                string nombreArchivo = $"ControlWatt_Electrodomesticos_{DateTime.Now:yyyyMMdd_HHmmss}.json";
                string rutaArchivo = Path.Combine(CarpetaExportaciones, nombreArchivo);

                List<RegistroHistorial> copia = new List<RegistroHistorial>();
                foreach (Electrodomestico e in Electrodomesticos)
                {
                    string prioridad = "Media";
                    if (!string.IsNullOrWhiteSpace(e.PrioridadUso))
                    {
                        prioridad = e.PrioridadUso;
                    }

                    copia.Add(new RegistroHistorial
                    {
                        NombreElectrodomestico = e.NombreElectrodomestico,
                        PotenciaWatts = e.potenciaWatts,
                        HorasUso = e.HorasUso,
                        PrioridadUso = prioridad
                    });
                }

                string json = JsonSerializer.Serialize(copia, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(rutaArchivo, json);

                Page? pagina = ObtenerPaginaActual();
                if (pagina != null)
                {
                    bool compartir = await pagina.DisplayAlertAsync(
                        "Lista exportada",
                        $"Se guardaron {copia.Count} electrodomésticos en:\n{nombreArchivo}\n\n¿Deseas compartir el archivo para llevarlo a otro dispositivo?",
                        "Compartir",
                        "Solo guardar");

                    if (compartir)
                    {
                        try
                        {
                            await Share.Default.RequestAsync(new ShareFileRequest
                            {
                                Title = "Exportar electrodomésticos",
                                File = new ShareFile(rutaArchivo)
                            });
                        }
                        catch
                        {
                            await MostrarAlertaAsync("Archivo guardado", $"Ruta del archivo:\n{rutaArchivo}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al exportar", ex.Message);
            }
        }

        private async Task ImportarElectrodomesticosAsync()
        {
            Page? pagina = ObtenerPaginaActual();
            if (pagina == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(CarpetaExportaciones);
                string[] archivosEnCarpeta = Directory.GetFiles(CarpetaExportaciones, "*.json");
                List<string> locales = new List<string>(archivosEnCarpeta);

                for (int i = 0; i < locales.Count - 1; i++)
                {
                    for (int j = i + 1; j < locales.Count; j++)
                    {
                        if (File.GetCreationTime(locales[j]) > File.GetCreationTime(locales[i]))
                        {
                            string temporal = locales[i];
                            locales[i] = locales[j];
                            locales[j] = temporal;
                        }
                    }
                }

                string? json = null;

                if (locales.Count > 0)
                {
                    List<string> opciones = new List<string> { "Seleccionar archivo del dispositivo..." };
                    foreach (string archivo in locales)
                    {
                        string? nombre = Path.GetFileName(archivo);
                        if (!string.IsNullOrWhiteSpace(nombre))
                        {
                            opciones.Add(nombre);
                        }
                    }

                    string seleccion = await pagina.DisplayActionSheetAsync(
                        "Importar lista de electrodomésticos",
                        "Cancelar",
                        null,
                        opciones.ToArray());

                    if (string.IsNullOrWhiteSpace(seleccion) || seleccion == "Cancelar")
                    {
                        return;
                    }

                    if (seleccion == "Seleccionar archivo del dispositivo...")
                    {
                        json = await LeerJsonConPickerAsync();
                    }
                    else
                    {
                        string rutaLocal = Path.Combine(CarpetaExportaciones, seleccion);
                        if (File.Exists(rutaLocal))
                        {
                            json = await File.ReadAllTextAsync(rutaLocal);
                        }
                    }
                }
                else
                {
                    json = await LeerJsonConPickerAsync();
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                List<RegistroHistorial>? importados = null;
                try
                {
                    importados = JsonSerializer.Deserialize<List<RegistroHistorial>>(json);
                }
                catch
                {
                    RegistroHistorial? uno = JsonSerializer.Deserialize<RegistroHistorial>(json);
                    if (uno != null)
                    {
                        importados = new List<RegistroHistorial> { uno };
                    }
                }

                if (importados == null || importados.Count == 0)
                {
                    await MostrarAlertaAsync("Archivo inválido", "El archivo no contiene electrodomésticos válidos.");
                    return;
                }

                List<RegistroHistorial> validos = new List<RegistroHistorial>();
                foreach (RegistroHistorial item in importados)
                {
                    if (!string.IsNullOrWhiteSpace(item.NombreElectrodomestico) && item.PotenciaWatts > 0)
                    {
                        validos.Add(item);
                    }
                }

                if (validos.Count == 0)
                {
                    await MostrarAlertaAsync("Archivo inválido", "No se encontraron electrodomésticos válidos para importar.");
                    return;
                }

                bool reemplazar = false;
                if (Electrodomesticos.Count > 0)
                {
                    string modo = await pagina.DisplayActionSheetAsync(
                        $"Se encontraron {validos.Count} electrodomésticos",
                        "Cancelar",
                        null,
                        "Agregar a mi lista",
                        "Reemplazar mi lista");

                    if (string.IsNullOrWhiteSpace(modo) || modo == "Cancelar")
                    {
                        return;
                    }

                    reemplazar = modo == "Reemplazar mi lista";
                }

                var db = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
                int idUsuario = ObtenerIdUsuarioActual();

                if (reemplazar)
                {
                    List<Electrodomestico> copiaActual = new List<Electrodomestico>(Electrodomesticos);
                    foreach (Electrodomestico actual in copiaActual)
                    {
                        await ServicioBaseDatos.Instancia.EliminarElectrodomesticoAsync(actual.IdElectrodomestico);
                    }
                }

                foreach (RegistroHistorial item in validos)
                {
                    string horasNormalizadas = NormalizarHorasUso(item.HorasUso);
                    Electrodomestico nuevo = new Electrodomestico
                    {
                        NombreElectrodomestico = item.NombreElectrodomestico.Trim(),
                        potenciaWatts = item.PotenciaWatts,
                        HorasUso = horasNormalizadas,
                        IdUsuario_Fk = idUsuario
                    };

                    await db.InsertAsync(nuevo);

                    string prioridadGuardar = "Media";
                    if (!string.IsNullOrWhiteSpace(item.PrioridadUso))
                    {
                        prioridadGuardar = item.PrioridadUso;
                    }

                    ServicioBaseDatos.Instancia.GuardarAsociacionElectrodomestico(
                        nuevo.IdElectrodomestico,
                        0,
                        0,
                        prioridadGuardar);
                }

                await CargarHistorialAsync();
                await ServicioNotificaciones.Instancia.VerificarYNotificarPresupuestoAsync(idUsuario);
                await MostrarAlertaAsync("Importación completa", $"Se cargaron {validos.Count} electrodomésticos en tu cuenta.");
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al importar", ex.Message);
            }
        }

        private async Task BorrarHistorialAsync()
        {
            if (Electrodomesticos.Count == 0)
            {
                await MostrarAlertaAsync("Lista vacía", "No hay electrodomésticos registrados para borrar.");
                return;
            }

            Page? pagina = ObtenerPaginaActual();
            if (pagina == null)
            {
                return;
            }

            try
            {
                if (ElectrodomesticoSeleccionado != null)
                {
                    string opcion = await pagina.DisplayActionSheetAsync(
                        "Borrar electrodomésticos",
                        "Cancelar",
                        null,
                        "Borrar seleccionado",
                        "Borrar todos");

                    if (opcion == "Borrar seleccionado")
                    {
                        Electrodomestico elegido = ElectrodomesticoSeleccionado;
                        ElectrodomesticoSeleccionado = null;
                        await ServicioBaseDatos.Instancia.EliminarElectrodomesticoAsync(elegido.IdElectrodomestico);
                        await CargarHistorialAsync();
                        return;
                    }

                    if (opcion != "Borrar todos")
                    {
                        return;
                    }
                }
                else
                {
                    bool confirmar = await pagina.DisplayAlertAsync(
                        "Borrar historial",
                        "¿Deseas eliminar todos tus electrodomésticos registrados?",
                        "Sí, borrar",
                        "Cancelar");
                    if (!confirmar)
                    {
                        return;
                    }
                }

                List<Electrodomestico> copiaBorrar = new List<Electrodomestico>(Electrodomesticos);
                foreach (Electrodomestico item in copiaBorrar)
                {
                    await ServicioBaseDatos.Instancia.EliminarElectrodomesticoAsync(item.IdElectrodomestico);
                }

                ElectrodomesticoSeleccionado = null;
                await CargarHistorialAsync();
            }
            catch (Exception ex)
            {
                await MostrarAlertaAsync("Error al borrar", ex.Message);
            }
        }

        private static async Task<string?> LeerJsonConPickerAsync()
        {
            FileResult? picker = await FilePicker.Default.PickAsync();
            if (picker == null)
            {
                return null;
            }

            using Stream stream = await picker.OpenReadAsync();
            using StreamReader reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }

        private static string NormalizarHorasUso(string? horas)
        {
            if (string.IsNullOrWhiteSpace(horas))
            {
                return "01:00:00";
            }

            string limpio = horas.Trim();
            TimeSpan tiempo;
            if (TimeSpan.TryParse(limpio, CultureInfo.InvariantCulture, out tiempo))
            {
                return limpio;
            }

            double numero;
            if (double.TryParse(limpio.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out numero))
            {
                return Electrodomestico.ConvertirDecimalAHorasTexto(numero);
            }

            return "01:00:00";
        }
    }
}
