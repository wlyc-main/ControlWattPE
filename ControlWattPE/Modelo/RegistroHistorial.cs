namespace ControlWattPE.Modelo
{
    public class RegistroHistorial
    {
        public string NombreElectrodomestico { get; set; } = string.Empty;
        public double PotenciaWatts { get; set; }
        public string HorasUso { get; set; } = "01:00:00";
        public string PrioridadUso { get; set; } = "Media";
    }
}
