using SQLite;

namespace ControlWattPE.Modelo
{
    [Table("tbRegulador")]
    public class PerfilRegulador
    {
        [PrimaryKey, AutoIncrement, Column("idRegulador")]
        public int IdRegulador { get; set; }

        [NotNull, Column("NombreRegulador")]
        public string? NombreRegulador { get; set; }

        [NotNull, Column("Voltaje")]
        public double Voltaje { get; set; }

        [NotNull, Column("Amperes")]
        public double Amperes { get; set; }

        [NotNull, Column("idUsuario_FK")]
        public int IdUsuario_Fk { get; set; }

        [Ignore]
        public double PotenciaMaxima
        {
            get { return CalcularPotenciaMaxima(); }
        }

        public double CalcularPotenciaMaxima()
        {
            return Voltaje * Amperes;
        }

        public double CalcularPorcentajeCarga(double wattsConectados)
        {
            double maxWatts = CalcularPotenciaMaxima();
            if (maxWatts > 0)
            {
                return (wattsConectados / maxWatts) * 100.0;
            }
            else
            {
                return 0.0;
            }
        }

        public override string ToString()
        {
            if (string.IsNullOrWhiteSpace(NombreRegulador))
            {
                return "Perfil sin nombre";
            }
            else
            {
                return NombreRegulador;
            }
        }
    }
}
