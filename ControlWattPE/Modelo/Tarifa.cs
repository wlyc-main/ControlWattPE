namespace ControlWattPE.Modelo
{
    public class DesgloseCosto
    {
        public double KwhTotales { get; set; }
        public double KwhBasico { get; set; }
        public double CostoBasico { get; set; }
        public double KwhIntermedio { get; set; }
        public double CostoIntermedio { get; set; }
        public double KwhExcedente { get; set; }
        public double CostoExcedente { get; set; }
        public double Subtotal { get; set; }
        public double Iva { get; set; }
        public double Total { get; set; }
    }

    public class Tarifa
    {
        public const double LimiteBasicoKwh = 75.0;
        public const double LimiteIntermedioKwh = 65.0;
        public const double PrecioBasico = 1.110;
        public const double PrecioIntermedio = 1.349;
        public const double PrecioExcedente = 3.944;
        public const double TasaIva = 0.16;

        public string Nombre { get; set; } = string.Empty;
        public double PrecioPorKwh { get; set; }

        public static readonly List<Tarifa> Catalogo = new List<Tarifa>
        {
            new Tarifa { Nombre = "Básico", PrecioPorKwh = PrecioBasico },
            new Tarifa { Nombre = "Intermedio", PrecioPorKwh = PrecioIntermedio },
            new Tarifa { Nombre = "Excedente", PrecioPorKwh = PrecioExcedente }
        };

        public static double ObtenerPrecio(string? nombreTarifa)
        {
            foreach (Tarifa tarifa in Catalogo)
            {
                if (string.Equals(tarifa.Nombre, nombreTarifa, StringComparison.OrdinalIgnoreCase))
                {
                    return tarifa.PrecioPorKwh;
                }
            }

            return PrecioBasico;
        }

        public static DesgloseCosto CalcularDesgloseMensual(double kwhMensuales, string? tipoTarifa = null)
        {
            double kwh = Math.Max(0.0, kwhMensuales);
            DesgloseCosto desglose = new DesgloseCosto();
            desglose.KwhTotales = kwh;

            if (string.Equals(tipoTarifa, "Básico", StringComparison.OrdinalIgnoreCase))
            {
                desglose.KwhBasico = kwh;
                desglose.CostoBasico = kwh * PrecioBasico;
            }
            else if (string.Equals(tipoTarifa, "Intermedio", StringComparison.OrdinalIgnoreCase))
            {
                desglose.KwhIntermedio = kwh;
                desglose.CostoIntermedio = kwh * PrecioIntermedio;
            }
            else if (string.Equals(tipoTarifa, "Excedente", StringComparison.OrdinalIgnoreCase))
            {
                desglose.KwhExcedente = kwh;
                desglose.CostoExcedente = kwh * PrecioExcedente;
            }
            else
            {
                desglose.KwhBasico = Math.Min(kwh, LimiteBasicoKwh);
                desglose.CostoBasico = desglose.KwhBasico * PrecioBasico;

                double restante = Math.Max(0.0, kwh - LimiteBasicoKwh);
                desglose.KwhIntermedio = Math.Min(restante, LimiteIntermedioKwh);
                desglose.CostoIntermedio = desglose.KwhIntermedio * PrecioIntermedio;

                desglose.KwhExcedente = Math.Max(0.0, restante - LimiteIntermedioKwh);
                desglose.CostoExcedente = desglose.KwhExcedente * PrecioExcedente;
            }

            desglose.Subtotal = desglose.CostoBasico + desglose.CostoIntermedio + desglose.CostoExcedente;
            desglose.Iva = desglose.Subtotal * TasaIva;
            desglose.Total = desglose.Subtotal + desglose.Iva;
            return desglose;
        }
    }
}
