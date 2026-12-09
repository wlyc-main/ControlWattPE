namespace ControlWattPE
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("menu", typeof(Vistas.MenuPrincipal));
            Routing.RegisterRoute("registrar", typeof(Vistas.RegistroDispositivos));
            Routing.RegisterRoute("personalizado", typeof(Vistas.DispositivoPersonalizado));
            Routing.RegisterRoute("consumo", typeof(Vistas.Consumos));
            Routing.RegisterRoute("historial", typeof(Vistas.HistorialConsumo));
            Routing.RegisterRoute("perfiles", typeof(Vistas.Perfiles));
            Routing.RegisterRoute("presupuesto", typeof(Vistas.Presupuesto));
        }
    }
}
