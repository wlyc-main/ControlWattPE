using System.Globalization;
using SQLite;

namespace ControlWattPE.Modelo
{
    [Table("tbElectrodomestico")]
    public class Electrodomestico
    {
        [PrimaryKey, AutoIncrement, Column("idElectrodomestico")]
        public int IdElectrodomestico { get; set; }

        [NotNull, Column("NombreElectrodomestico")]
        public string NombreElectrodomestico { get; set; } = string.Empty;

        [NotNull, Column("PotenciaWatts")]
        public double potenciaWatts { get; set; }

        [NotNull, Column("HorasUso")]
        public string HorasUso { get; set; } = "01:00:00";

        [Column("idUsuario_FK")]
        public int IdUsuario_Fk { get; set; }

        [Ignore]
        public int IdReguladorAsignado { get; set; }

        [Ignore]
        public int IdInstalacionAsignada { get; set; }

        [Ignore]
        public string PrioridadUso { get; set; } = "Media";

        [Ignore]
        public double HorasUsoDecimales
        {
            get { return ConvertirHorasADecimal(HorasUso); }
        }

        [Ignore]
        public double ConsumoMensualKwh
        {
            get { return CalcularConsumoMensual(); }
        }

        [Ignore]
        public string ConsumoMensualTexto
        {
            get { return $"{ConsumoMensualKwh:0.00} kWh/mes"; }
        }

        [Ignore]
        public string HorasUsoFormateado
        {
            get { return $"{HorasUsoDecimales:0.##} h/día ({HorasUso})"; }
        }

        public static double ConvertirHorasADecimal(string? horasTexto)
        {
            if (string.IsNullOrWhiteSpace(horasTexto))
            {
                return 0.0;
            }

            string limpio = horasTexto.Trim();
            TimeSpan ts;
            if (TimeSpan.TryParse(limpio, CultureInfo.InvariantCulture, out ts))
            {
                if (limpio == "23:59:59")
                {
                    return 24.0;
                }

                return ts.TotalHours;
            }

            double numero;
            if (double.TryParse(limpio.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out numero))
            {
                return Math.Max(0.0, numero);
            }

            return 0.0;
        }

        public static string ConvertirDecimalAHorasTexto(double horas)
        {
            if (horas <= 0)
            {
                return "00:00:00";
            }

            if (horas >= 24)
            {
                return "23:59:59";
            }

            TimeSpan ts = TimeSpan.FromHours(horas);
            return ts.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        }

        public double CalcularKw()
        {
            return potenciaWatts / 1000.0;
        }

        public double CalcularConsumoDiarioKwh()
        {
            return CalcularKw() * HorasUsoDecimales;
        }

        public double CalcularConsumoMensual()
        {
            return CalcularConsumoDiarioKwh() * 30.0;
        }

        public double CalcularCostoUnitario()
        {
            return CalcularConsumoDiarioKwh() * Tarifa.PrecioBasico;
        }

        public double CalcularCostoMensual()
        {
            return Tarifa.CalcularDesgloseMensual(CalcularConsumoMensual()).Total;
        }
    }
}
