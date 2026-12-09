using System.Security.Cryptography;
using System.Text;
using ControlWattPE.Modelo;
using SQLite;

namespace ControlWattPE.Servicios
{
    public class ResultadoRegistro
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
    }

    public class ServicioUsuarios
    {
        private static ServicioUsuarios? _instancia;

        public static ServicioUsuarios Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new ServicioUsuarios();
                }

                return _instancia;
            }
        }

        public Usuario? UsuarioActual { get; set; }

        public async Task<bool> ExisteUsuarioAsync(string nombreUsuario)
        {
            string usuarioLimpio = string.Empty;
            if (nombreUsuario != null)
            {
                usuarioLimpio = nombreUsuario.Trim();
            }

            if (string.IsNullOrWhiteSpace(usuarioLimpio))
            {
                return false;
            }

            SQLiteAsyncConnection conexion = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
            Usuario? existente = await conexion.FindWithQueryAsync<Usuario>(
                "SELECT * FROM tbUsuario WHERE LOWER(NombreUsuario) = LOWER(?) LIMIT 1",
                usuarioLimpio);

            return existente != null;
        }

        public async Task<ResultadoRegistro> RegistrarUsuarioAsync(Usuario? nuevoUsuario)
        {
            string nombreUsuario = string.Empty;
            string contrasena = string.Empty;

            if (nuevoUsuario != null)
            {
                if (nuevoUsuario.NombreUsuario != null)
                {
                    nombreUsuario = nuevoUsuario.NombreUsuario.Trim();
                }

                if (nuevoUsuario.Contrasena != null)
                {
                    contrasena = nuevoUsuario.Contrasena;
                }
            }

            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(contrasena))
            {
                return new ResultadoRegistro
                {
                    Exito = false,
                    Mensaje = "Completa el usuario y la contraseña para crear la cuenta."
                };
            }

            if (nombreUsuario.Length < 3)
            {
                return new ResultadoRegistro
                {
                    Exito = false,
                    Mensaje = "El nombre de usuario debe tener al menos 3 caracteres."
                };
            }

            if (contrasena.Length < 4)
            {
                return new ResultadoRegistro
                {
                    Exito = false,
                    Mensaje = "La contraseña debe tener al menos 4 caracteres."
                };
            }

            bool existe = await ExisteUsuarioAsync(nombreUsuario);
            if (existe)
            {
                return new ResultadoRegistro
                {
                    Exito = false,
                    Mensaje = "El nombre de usuario ya está registrado."
                };
            }

            SQLiteAsyncConnection conexion = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
            Usuario usuarioGuardar = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Contrasena = EncriptarContrasena(contrasena)
            };

            try
            {
                await conexion.InsertAsync(usuarioGuardar);
                return new ResultadoRegistro
                {
                    Exito = true,
                    Mensaje = "Cuenta creada correctamente. Ahora puedes iniciar sesión."
                };
            }
            catch (SQLiteException)
            {
                return new ResultadoRegistro
                {
                    Exito = false,
                    Mensaje = "El nombre de usuario ya está registrado."
                };
            }
        }

        public async Task<Usuario?> ValidarLoginAsync(string nombreUsuario, string contrasena)
        {
            string usuarioLimpio = string.Empty;
            if (nombreUsuario != null)
            {
                usuarioLimpio = nombreUsuario.Trim();
            }

            if (string.IsNullOrWhiteSpace(usuarioLimpio) || string.IsNullOrWhiteSpace(contrasena))
            {
                return null;
            }

            SQLiteAsyncConnection conexion = await ServicioBaseDatos.Instancia.ObtenerConexionAsync();
            Usuario? usuarioEncontrado = await conexion.FindWithQueryAsync<Usuario>(
                "SELECT * FROM tbUsuario WHERE LOWER(NombreUsuario) = LOWER(?) LIMIT 1",
                usuarioLimpio);

            if (usuarioEncontrado == null)
            {
                return null;
            }

            string hashIngresado = EncriptarContrasena(contrasena);
            bool coincide = string.Equals(usuarioEncontrado.Contrasena, contrasena, StringComparison.Ordinal) ||
                            string.Equals(usuarioEncontrado.Contrasena, hashIngresado, StringComparison.Ordinal);

            if (coincide)
            {
                UsuarioActual = usuarioEncontrado;
                return usuarioEncontrado;
            }

            return null;
        }

        public void CerrarSesion()
        {
            UsuarioActual = null;
        }

        public Task CerrarConexionAsync()
        {
            return ServicioBaseDatos.Instancia.CerrarConexionAsync();
        }

        private static string EncriptarContrasena(string contrasena)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(contrasena);
            byte[] hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash);
        }
    }
}
