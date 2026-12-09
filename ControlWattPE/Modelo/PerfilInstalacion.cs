using SQLite;

namespace ControlWattPE.Modelo
{
    [Table("tbInstalacion")]
    public class PerfilInstalacion
    {
        [PrimaryKey, AutoIncrement, Column("idInstalacion")]
        public int IdInstalacion { get; set; }

        [NotNull, Column("TotalKw")]
        public double TotalKw { get; set; }

        [NotNull, Column("voltaje")]
        public double Voltaje { get; set; }

        [NotNull, Column("idUsuario_FK")]
        public int IdUsuario_Fk { get; set; }

        [Ignore]
        public double PotenciaMaximaWatts
        {
            get { return CalcularPotenciaMaximaWatts(); }
        }

        [Ignore]
        public string NombreMostrar
        {
            get
            {
                if (IdInstalacion > 0)
                {
                    return $"Instalación #{IdInstalacion} ({TotalKw:0.##} kW - {Voltaje:0} V)";
                }
                else
                {
                    return "Sin instalación asignada";
                }
            }
        }

        public double CalcularPotenciaMaximaWatts()
        {
            return TotalKw * 1000.0;
        }

        public double CalcularCorrienteTotal(double wattsCircuito)
        {
            if (Voltaje > 0)
            {
                return wattsCircuito / Voltaje;
            }
            else
            {
                return 0.0;
            }
        }

        public double CalcularPorcentajeCarga(double wattsCircuito)
        {
            double maxWatts = CalcularPotenciaMaximaWatts();
            if (maxWatts > 0)
            {
                return (wattsCircuito / maxWatts) * 100.0;
            }
            else
            {
                return 0.0;
            }
        }

        public override string ToString()
        {
            return NombreMostrar;
        }
    }
}
