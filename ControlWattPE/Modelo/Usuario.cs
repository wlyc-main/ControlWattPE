using SQLite;

namespace ControlWattPE.Modelo
{
    [Table("tbUsuario")]
    public class Usuario
    {
        [PrimaryKey, AutoIncrement, Column("idUsuario")]
        public int IdUsuario { get; set; }

        [Unique, NotNull, Column("NombreUsuario")]
        public string NombreUsuario { get; set; } = string.Empty;

        [NotNull, Column("Contrasena")]
        public string Contrasena { get; set; } = string.Empty;
    }
}
