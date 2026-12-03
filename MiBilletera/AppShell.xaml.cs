namespace MiBilletera;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Páginas que se abren encima de una pestaña (formularios).
        // Cada fase agrega aquí sus rutas usando las constantes de Helpers/Rutas.cs.

        // --- Fase 2: Movimientos ---
        Routing.RegisterRoute(Helpers.Rutas.NuevoMovimiento, typeof(Views.NuevoMovimientoPage));

        // --- Fase 3: Apartados ---
        Routing.RegisterRoute(Helpers.Rutas.NuevoApartado, typeof(Views.NuevoApartadoPage));

        // --- Fase 4: Deudas ---
        Routing.RegisterRoute(Helpers.Rutas.NuevaDeuda, typeof(Views.NuevaDeudaPage));
        Routing.RegisterRoute(Helpers.Rutas.AbonoDeuda, typeof(Views.AbonoDeudaPage));
    }
}
