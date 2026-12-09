using ControlWattPE.Modelo;
using SQLite;

namespace ControlWattPE.Servicios
{
    public class ServicioBaseDatos
    {
        private const string NombreArchivoBaseDatos = "controlwatt.db3";

        private const string SqlActivarClavesForaneas = "PRAGMA foreign_keys = ON;";
        private const string SqlDesactivarClavesForaneas = "PRAGMA foreign_keys = OFF;";

        private const string SqlCrearTablaUsuario = @"
            CREATE TABLE IF NOT EXISTS ""tbUsuario"" (
                ""idUsuario"" INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                ""NombreUsuario"" VARCHAR(50) NOT NULL,
                ""Contrasena"" VARCHAR(50) NOT NULL
            );";

        private const string SqlCrearIndiceUsuarioNombre = @"
            CREATE UNIQUE INDEX IF NOT EXISTS ""tbUsuario_NombreUsuario""
            ON ""tbUsuario"" (""NombreUsuario"");";

        private const string SqlCrearTablaElectrodomestico = @"
            CREATE TABLE IF NOT EXISTS ""tbElectrodomestico"" (
                ""idElectrodomestico"" INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                ""NombreElectrodomestico"" VARCHAR(50) NOT NULL,
                ""PotenciaWatts"" REAL NOT NULL,
                ""HorasUso"" TIME NOT NULL,
                ""idUsuario_FK"" INTEGER,
                CONSTRAINT ""rel_elec_usua"" FOREIGN KEY(""idUsuario_FK"") REFERENCES ""tbUsuario""(""idUsuario"")
            );";

        private const string SqlCrearTablaRegulador = @"
            CREATE TABLE IF NOT EXISTS ""tbRegulador"" (
                ""idRegulador"" INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                ""NombreRegulador"" VARCHAR(50) NOT NULL,
                ""Voltaje"" REAL NOT NULL,
                ""Amperes"" REAL NOT NULL,
                ""idUsuario_FK"" INTEGER,
                CONSTRAINT ""rel_regu_usua"" FOREIGN KEY(""idUsuario_FK"") REFERENCES ""tbUsuario""(""idUsuario"")
            );";

        private const string SqlCrearTablaInstalacion = @"
            CREATE TABLE IF NOT EXISTS ""tbInstalacion"" (
                ""idInstalacion"" INTEGER PRIMARY KEY AUTOINCREMENT NOT NULL,
                ""TotalKw"" REAL NOT NULL,
                ""voltaje"" REAL NOT NULL,
                ""idUsuario_FK"" INTEGER,
                CONSTRAINT ""rel_int_usua"" FOREIGN KEY(""idUsuario_FK"") REFERENCES ""tbUsuario""(""idUsuario"")
            );";

        private static ServicioBaseDatos? _instancia;

        private readonly string _rutaBaseDatos;
        private Task? _tareaInicializacion;
        private SQLiteAsyncConnection? _conexion;

        public static ServicioBaseDatos Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new ServicioBaseDatos();
                }

                return _instancia;
            }
        }

        public ServicioBaseDatos()
        {
            _rutaBaseDatos = Path.Combine(FileSystem.AppDataDirectory, NombreArchivoBaseDatos);
        }

        public async Task<SQLiteAsyncConnection> ObtenerConexionAsync()
        {
            if (_conexion != null)
            {
                return _conexion;
            }

            if (_tareaInicializacion == null)
            {
                _tareaInicializacion = AbrirYPrepararBaseDatosAsync();
            }

            await _tareaInicializacion;
            return _conexion!;
        }

        private async Task AbrirYPrepararBaseDatosAsync()
        {
            string? directorio = Path.GetDirectoryName(_rutaBaseDatos);
            if (!string.IsNullOrWhiteSpace(directorio))
            {
                Directory.CreateDirectory(directorio);
            }

            SQLiteAsyncConnection conexion = new SQLiteAsyncConnection(
                _rutaBaseDatos,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            try
            {
                await MigrarEsquemaSiEsNecesarioAsync(conexion);
                await conexion.ExecuteAsync(SqlActivarClavesForaneas);
                await CrearTablasAsync(conexion);
                await InsertarRegistrosInicialesAsync(conexion);
                _conexion = conexion;
            }
            catch
            {
                await conexion.CloseAsync();
                _conexion = null;
                _tareaInicializacion = null;
                throw;
            }
        }

        public async Task InicializarBaseDatosAsync()
        {
            await ObtenerConexionAsync();
        }

        public async Task CerrarConexionAsync()
        {
            if (_conexion != null)
            {
                await _conexion.CloseAsync();
                _conexion = null;
                _tareaInicializacion = null;
            }
        }

        public void GuardarAsociacionElectrodomestico(int idElectrodomestico, int idRegulador, int idInstalacion, string prioridad)
        {
            if (idElectrodomestico <= 0)
            {
                return;
            }

            string prioridadGuardar = "Media";
            if (!string.IsNullOrWhiteSpace(prioridad))
            {
                prioridadGuardar = prioridad;
            }

            Preferences.Default.Set($"elec_reg_{idElectrodomestico}", idRegulador);
            Preferences.Default.Set($"elec_inst_{idElectrodomestico}", idInstalacion);
            Preferences.Default.Set($"elec_prio_{idElectrodomestico}", prioridadGuardar);
        }

        public void CargarAsociacionesElectrodomestico(Electrodomestico item)
        {
            item.IdReguladorAsignado = Preferences.Default.Get($"elec_reg_{item.IdElectrodomestico}", 0);
            item.IdInstalacionAsignada = Preferences.Default.Get($"elec_inst_{item.IdElectrodomestico}", 0);
            item.PrioridadUso = Preferences.Default.Get($"elec_prio_{item.IdElectrodomestico}", "Media");
        }

        public void EliminarAsociacionElectrodomestico(int idElectrodomestico)
        {
            Preferences.Default.Remove($"elec_reg_{idElectrodomestico}");
            Preferences.Default.Remove($"elec_inst_{idElectrodomestico}");
            Preferences.Default.Remove($"elec_prio_{idElectrodomestico}");
        }

        public async Task<List<Electrodomestico>> ObtenerElectrodomesticosUsuarioAsync(int idUsuario)
        {
            SQLiteAsyncConnection db = await ObtenerConexionAsync();
            List<Electrodomestico> lista = await db.QueryAsync<Electrodomestico>(
                "SELECT * FROM tbElectrodomestico WHERE idUsuario_FK = ?",
                idUsuario);

            foreach (Electrodomestico item in lista)
            {
                CargarAsociacionesElectrodomestico(item);
            }

            return lista;
        }

        public async Task<List<PerfilRegulador>> ObtenerReguladoresUsuarioAsync(int idUsuario)
        {
            SQLiteAsyncConnection db = await ObtenerConexionAsync();
            return await db.QueryAsync<PerfilRegulador>(
                "SELECT * FROM tbRegulador WHERE idUsuario_FK = ?",
                idUsuario);
        }

        public async Task<List<PerfilInstalacion>> ObtenerInstalacionesUsuarioAsync(int idUsuario)
        {
            SQLiteAsyncConnection db = await ObtenerConexionAsync();
            return await db.QueryAsync<PerfilInstalacion>(
                "SELECT * FROM tbInstalacion WHERE idUsuario_FK = ?",
                idUsuario);
        }

        public async Task EliminarElectrodomesticoAsync(int idElectrodomestico)
        {
            if (idElectrodomestico <= 0)
            {
                return;
            }

            SQLiteAsyncConnection db = await ObtenerConexionAsync();
            await db.ExecuteAsync(
                "DELETE FROM tbElectrodomestico WHERE idElectrodomestico = ?",
                idElectrodomestico);
            EliminarAsociacionElectrodomestico(idElectrodomestico);
        }

        public async Task<double> ObtenerWattsOcupadosReguladorAsync(int idUsuario, int idRegulador)
        {
            if (idRegulador <= 0)
            {
                return 0.0;
            }

            List<Electrodomestico> lista = await ObtenerElectrodomesticosUsuarioAsync(idUsuario);
            double totalWatts = 0.0;
            foreach (Electrodomestico item in lista)
            {
                if (item.IdReguladorAsignado == idRegulador)
                {
                    totalWatts += item.potenciaWatts;
                }
            }

            return totalWatts;
        }

        public async Task<double> ObtenerWattsOcupadosInstalacionAsync(int idUsuario, int idInstalacion)
        {
            if (idInstalacion <= 0)
            {
                return 0.0;
            }

            List<Electrodomestico> lista = await ObtenerElectrodomesticosUsuarioAsync(idUsuario);
            double totalWatts = 0.0;
            foreach (Electrodomestico item in lista)
            {
                if (item.IdInstalacionAsignada == idInstalacion)
                {
                    totalWatts += item.potenciaWatts;
                }
            }

            return totalWatts;
        }

        private static async Task MigrarEsquemaSiEsNecesarioAsync(SQLiteAsyncConnection conexion)
        {
            int existeTablaVieja = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Usuarios';");

            int existeTablaElectroViejos = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='tbElectrodomesticos';");

            if (existeTablaVieja > 0 || existeTablaElectroViejos > 0)
            {
                await conexion.ExecuteAsync(SqlDesactivarClavesForaneas);
                await conexion.ExecuteAsync("DROP TABLE IF EXISTS \"tbElectrodomesticos\";");
                await conexion.ExecuteAsync("DROP TABLE IF EXISTS \"tbRegulador\";");
                await conexion.ExecuteAsync("DROP TABLE IF EXISTS \"Usuarios\";");
            }
        }

        private static async Task CrearTablasAsync(SQLiteAsyncConnection conexion)
        {
            await conexion.ExecuteAsync(SqlCrearTablaUsuario);
            await conexion.ExecuteAsync(SqlCrearIndiceUsuarioNombre);
            await conexion.ExecuteAsync(SqlCrearTablaElectrodomestico);
            await conexion.ExecuteAsync(SqlCrearTablaRegulador);
            await conexion.ExecuteAsync(SqlCrearTablaInstalacion);
        }

        private async Task InsertarRegistrosInicialesAsync(SQLiteAsyncConnection conexion)
        {
            int totalUsuarios = await conexion.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM \"tbUsuario\";");

            if (totalUsuarios > 0)
            {
                return;
            }

            List<Usuario> usuarios = new List<Usuario>
            {
                new Usuario { NombreUsuario = "jperez", Contrasena = "Pass1234!" },
                new Usuario { NombreUsuario = "mgarcia", Contrasena = "Maria2026#" },
                new Usuario { NombreUsuario = "clopez", Contrasena = "Carlos$98" },
                new Usuario { NombreUsuario = "ahernandez", Contrasena = "Ana_Dev25" },
                new Usuario { NombreUsuario = "rmartinez", Contrasena = "Ramiro!77" },
                new Usuario { NombreUsuario = "lramirez", Contrasena = "Luisa*2026" },
                new Usuario { NombreUsuario = "dflores", Contrasena = "Diego@123" },
                new Usuario { NombreUsuario = "s morales", Contrasena = "Sofia#456" },
                new Usuario { NombreUsuario = "jcastillo", Contrasena = "Javier$321" },
                new Usuario { NombreUsuario = "vortiz", Contrasena = "Vale_2026!" }
            };
            await conexion.InsertAllAsync(usuarios);

            List<PerfilRegulador> reguladores = new List<PerfilRegulador>
            {
                new PerfilRegulador { NombreRegulador = "Koblenz ER-1200", Voltaje = 120.0, Amperes = 10.0, IdUsuario_Fk = 1 },
                new PerfilRegulador { NombreRegulador = "CDP R-2BR1010", Voltaje = 120.0, Amperes = 8.3, IdUsuario_Fk = 2 },
                new PerfilRegulador { NombreRegulador = "Tripplite LS606M", Voltaje = 120.0, Amperes = 5.0, IdUsuario_Fk = 3 },
                new PerfilRegulador { NombreRegulador = "CyberPower CP1500", Voltaje = 127.0, Amperes = 12.0, IdUsuario_Fk = 4 },
                new PerfilRegulador { NombreRegulador = "Vica VR-1500", Voltaje = 120.0, Amperes = 12.5, IdUsuario_Fk = 5 },
                new PerfilRegulador { NombreRegulador = "Sol Basic SB-1000", Voltaje = 120.0, Amperes = 8.0, IdUsuario_Fk = 6 },
                new PerfilRegulador { NombreRegulador = "APC Line-R 1200VA", Voltaje = 120.0, Amperes = 10.0, IdUsuario_Fk = 7 },
                new PerfilRegulador { NombreRegulador = "Koblenz ER-2500", Voltaje = 127.0, Amperes = 20.0, IdUsuario_Fk = 8 },
                new PerfilRegulador { NombreRegulador = "CDP AVR-1008", Voltaje = 120.0, Amperes = 8.0, IdUsuario_Fk = 9 },
                new PerfilRegulador { NombreRegulador = "Forza FVR-1202", Voltaje = 120.0, Amperes = 10.0, IdUsuario_Fk = 10 }
            };
            await conexion.InsertAllAsync(reguladores);

            List<PerfilInstalacion> instalaciones = new List<PerfilInstalacion>
            {
                new PerfilInstalacion { TotalKw = 12.23, Voltaje = 120.0, IdUsuario_Fk = 1 },
                new PerfilInstalacion { TotalKw = 7.15, Voltaje = 120.0, IdUsuario_Fk = 2 },
                new PerfilInstalacion { TotalKw = 15.98, Voltaje = 120.0, IdUsuario_Fk = 3 },
                new PerfilInstalacion { TotalKw = 6.37, Voltaje = 127.0, IdUsuario_Fk = 4 },
                new PerfilInstalacion { TotalKw = 5.23, Voltaje = 120.0, IdUsuario_Fk = 5 },
                new PerfilInstalacion { TotalKw = 2.74, Voltaje = 120.0, IdUsuario_Fk = 6 },
                new PerfilInstalacion { TotalKw = 15.53, Voltaje = 120.0, IdUsuario_Fk = 7 },
                new PerfilInstalacion { TotalKw = 9.80, Voltaje = 127.0, IdUsuario_Fk = 8 },
                new PerfilInstalacion { TotalKw = 14.37, Voltaje = 120.0, IdUsuario_Fk = 9 },
                new PerfilInstalacion { TotalKw = 2.43, Voltaje = 120.0, IdUsuario_Fk = 10 }
            };
            await conexion.InsertAllAsync(instalaciones);

            List<Electrodomestico> electrodomesticos = new List<Electrodomestico>
            {
                new Electrodomestico { NombreElectrodomestico = "Refrigerador Duplex", potenciaWatts = 350.0, HorasUso = "23:59:59", IdUsuario_Fk = 1 },
                new Electrodomestico { NombreElectrodomestico = "Microondas 1.1 pies", potenciaWatts = 1100.0, HorasUso = "00:45:00", IdUsuario_Fk = 1 },
                new Electrodomestico { NombreElectrodomestico = "Smart TV 55 pulgadas", potenciaWatts = 130.0, HorasUso = "05:00:00", IdUsuario_Fk = 1 },
                new Electrodomestico { NombreElectrodomestico = "Laptop Gamer", potenciaWatts = 180.0, HorasUso = "06:30:00", IdUsuario_Fk = 1 },
                new Electrodomestico { NombreElectrodomestico = "Licuadora Hogar", potenciaWatts = 600.0, HorasUso = "00:20:00", IdUsuario_Fk = 1 },

                new Electrodomestico { NombreElectrodomestico = "Lavadora Automática", potenciaWatts = 500.0, HorasUso = "01:30:00", IdUsuario_Fk = 2 },
                new Electrodomestico { NombreElectrodomestico = "Plancha de Vapor", potenciaWatts = 1200.0, HorasUso = "00:40:00", IdUsuario_Fk = 2 },
                new Electrodomestico { NombreElectrodomestico = "Ventilador de Pedestal", potenciaWatts = 75.0, HorasUso = "08:00:00", IdUsuario_Fk = 2 },
                new Electrodomestico { NombreElectrodomestico = "Cafetera Eléctrica", potenciaWatts = 900.0, HorasUso = "00:30:00", IdUsuario_Fk = 2 },
                new Electrodomestico { NombreElectrodomestico = "Monitor LED 24\"", potenciaWatts = 35.0, HorasUso = "07:00:00", IdUsuario_Fk = 2 },

                new Electrodomestico { NombreElectrodomestico = "Aire Acondicionado Inverter", potenciaWatts = 1450.0, HorasUso = "06:00:00", IdUsuario_Fk = 3 },
                new Electrodomestico { NombreElectrodomestico = "Refrigerador Top Mount", potenciaWatts = 280.0, HorasUso = "23:59:59", IdUsuario_Fk = 3 },
                new Electrodomestico { NombreElectrodomestico = "Consola de Videojuegos", potenciaWatts = 160.0, HorasUso = "03:00:00", IdUsuario_Fk = 3 },
                new Electrodomestico { NombreElectrodomestico = "Bocina Bluetooth", potenciaWatts = 20.0, HorasUso = "04:00:00", IdUsuario_Fk = 3 },
                new Electrodomestico { NombreElectrodomestico = "Horno Eléctrico", potenciaWatts = 1500.0, HorasUso = "00:50:00", IdUsuario_Fk = 3 },

                new Electrodomestico { NombreElectrodomestico = "Secadora de Cabello", potenciaWatts = 1800.0, HorasUso = "00:15:00", IdUsuario_Fk = 4 },
                new Electrodomestico { NombreElectrodomestico = "PC de Escritorio", potenciaWatts = 320.0, HorasUso = "05:30:00", IdUsuario_Fk = 4 },
                new Electrodomestico { NombreElectrodomestico = "Router Wi-Fi", potenciaWatts = 12.0, HorasUso = "23:59:59", IdUsuario_Fk = 4 },
                new Electrodomestico { NombreElectrodomestico = "Freidora de Aire", potenciaWatts = 1400.0, HorasUso = "00:35:00", IdUsuario_Fk = 4 },
                new Electrodomestico { NombreElectrodomestico = "Smart TV 43 pulgadas", potenciaWatts = 95.0, HorasUso = "04:00:00", IdUsuario_Fk = 4 },

                new Electrodomestico { NombreElectrodomestico = "Bombona / Bomba de Agua", potenciaWatts = 750.0, HorasUso = "01:00:00", IdUsuario_Fk = 5 },
                new Electrodomestico { NombreElectrodomestico = "Refrigerador Compacto", potenciaWatts = 150.0, HorasUso = "23:59:59", IdUsuario_Fk = 5 },
                new Electrodomestico { NombreElectrodomestico = "Aspiradora Inalámbrica", potenciaWatts = 400.0, HorasUso = "00:25:00", IdUsuario_Fk = 5 },
                new Electrodomestico { NombreElectrodomestico = "Cargador Rápido Laptop", potenciaWatts = 65.0, HorasUso = "04:00:00", IdUsuario_Fk = 5 },
                new Electrodomestico { NombreElectrodomestico = "Sandwichera Eléctrica", potenciaWatts = 750.0, HorasUso = "00:15:00", IdUsuario_Fk = 5 },

                new Electrodomestico { NombreElectrodomestico = "Lavavajillas", potenciaWatts = 1150.0, HorasUso = "01:15:00", IdUsuario_Fk = 6 },
                new Electrodomestico { NombreElectrodomestico = "Televisor 32 pulgadas", potenciaWatts = 60.0, HorasUso = "03:30:00", IdUsuario_Fk = 6 },
                new Electrodomestico { NombreElectrodomestico = "Ventilador de Techo", potenciaWatts = 85.0, HorasUso = "10:00:00", IdUsuario_Fk = 6 },
                new Electrodomestico { NombreElectrodomestico = "Tostador de Pan", potenciaWatts = 850.0, HorasUso = "00:10:00", IdUsuario_Fk = 6 },
                new Electrodomestico { NombreElectrodomestico = "Impresora Multifuncional", potenciaWatts = 45.0, HorasUso = "00:30:00", IdUsuario_Fk = 6 },

                new Electrodomestico { NombreElectrodomestico = "Minisplit 1 Tonelada", potenciaWatts = 1100.0, HorasUso = "05:00:00", IdUsuario_Fk = 7 },
                new Electrodomestico { NombreElectrodomestico = "Refrigerador Francés", potenciaWatts = 400.0, HorasUso = "23:59:59", IdUsuario_Fk = 7 },
                new Electrodomestico { NombreElectrodomestico = "Barra de Sonido", potenciaWatts = 55.0, HorasUso = "04:30:00", IdUsuario_Fk = 7 },
                new Electrodomestico { NombreElectrodomestico = "Procesador de Alimentos", potenciaWatts = 500.0, HorasUso = "00:15:00", IdUsuario_Fk = 7 },
                new Electrodomestico { NombreElectrodomestico = "Lámpara de Escritorio LED", potenciaWatts = 15.0, HorasUso = "05:00:00", IdUsuario_Fk = 7 },

                new Electrodomestico { NombreElectrodomestico = "Secadora de Ropa Eléctrica", potenciaWatts = 2400.0, HorasUso = "01:00:00", IdUsuario_Fk = 8 },
                new Electrodomestico { NombreElectrodomestico = "Microondas Compacto", potenciaWatts = 900.0, HorasUso = "00:30:00", IdUsuario_Fk = 8 },
                new Electrodomestico { NombreElectrodomestico = "Smart TV 65 pulgadas", potenciaWatts = 175.0, HorasUso = "06:00:00", IdUsuario_Fk = 8 },
                new Electrodomestico { NombreElectrodomestico = "Batidora de Inmersión", potenciaWatts = 300.0, HorasUso = "00:15:00", IdUsuario_Fk = 8 },
                new Electrodomestico { NombreElectrodomestico = "Calefactor Eléctrico", potenciaWatts = 1500.0, HorasUso = "03:00:00", IdUsuario_Fk = 8 },

                new Electrodomestico { NombreElectrodomestico = "Refrigerador Doble Puerta", potenciaWatts = 320.0, HorasUso = "23:59:59", IdUsuario_Fk = 9 },
                new Electrodomestico { NombreElectrodomestico = "Laptop Oficina", potenciaWatts = 90.0, HorasUso = "08:00:00", IdUsuario_Fk = 9 },
                new Electrodomestico { NombreElectrodomestico = "Hervidor Eléctrico", potenciaWatts = 1800.0, HorasUso = "00:12:00", IdUsuario_Fk = 9 },
                new Electrodomestico { NombreElectrodomestico = "Ventilador Torre", potenciaWatts = 65.0, HorasUso = "07:00:00", IdUsuario_Fk = 9 },
                new Electrodomestico { NombreElectrodomestico = "Proyector Multimedia", potenciaWatts = 220.0, HorasUso = "02:00:00", IdUsuario_Fk = 9 },

                new Electrodomestico { NombreElectrodomestico = "Lavadora Semi-Automática", potenciaWatts = 380.0, HorasUso = "01:20:00", IdUsuario_Fk = 10 },
                new Electrodomestico { NombreElectrodomestico = "Microondas Familiar", potenciaWatts = 1250.0, HorasUso = "00:40:00", IdUsuario_Fk = 10 },
                new Electrodomestico { NombreElectrodomestico = "Smart TV 50 pulgadas", potenciaWatts = 115.0, HorasUso = "04:30:00", IdUsuario_Fk = 10 },
                new Electrodomestico { NombreElectrodomestico = "Plancha Eléctrica", potenciaWatts = 1100.0, HorasUso = "00:30:00", IdUsuario_Fk = 10 },
                new Electrodomestico { NombreElectrodomestico = "Purificador de Aire", potenciaWatts = 50.0, HorasUso = "12:00:00", IdUsuario_Fk = 10 }
            };
            await conexion.InsertAllAsync(electrodomesticos);

            List<PerfilRegulador> regsGuardados = await conexion.QueryAsync<PerfilRegulador>("SELECT * FROM tbRegulador");

            foreach (PerfilRegulador reg in regsGuardados)
            {
                double limiteSeguro = reg.CalcularPotenciaMaxima() * 0.80;
                double acumuladoReg = 0;

                PerfilInstalacion? inst = await conexion.FindWithQueryAsync<PerfilInstalacion>(
                    "SELECT * FROM tbInstalacion WHERE idUsuario_FK = ? LIMIT 1",
                    reg.IdUsuario_Fk);

                int idInst = 0;
                if (inst != null)
                {
                    idInst = inst.IdInstalacion;
                }

                List<Electrodomestico> equiposUsuario = await conexion.QueryAsync<Electrodomestico>(
                    "SELECT * FROM tbElectrodomestico WHERE idUsuario_FK = ?",
                    reg.IdUsuario_Fk);

                foreach (Electrodomestico item in equiposUsuario)
                {
                    int idReg = 0;
                    if (acumuladoReg + item.potenciaWatts <= limiteSeguro)
                    {
                        idReg = reg.IdRegulador;
                        acumuladoReg += item.potenciaWatts;
                    }

                    GuardarAsociacionElectrodomestico(item.IdElectrodomestico, idReg, idInst, "Media");
                }
            }
        }
    }
}
