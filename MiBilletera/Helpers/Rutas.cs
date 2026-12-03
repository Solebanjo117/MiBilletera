namespace MiBilletera.Helpers;

/// <summary>
/// Rutas de navegación de Shell. Las pestañas usan rutas absolutas ("//inicio");
/// las páginas de detalle o formulario se registran en AppShell.xaml.cs y se abren con rutas relativas.
/// </summary>
public static class Rutas
{
    // Pestañas (definidas en AppShell.xaml)
    public const string Inicio = "inicio";
    public const string Movimientos = "movimientos";
    public const string Apartados = "apartados";
    public const string Deudas = "deudas";

    // Páginas apiladas (registradas con Routing.RegisterRoute)
    public const string NuevoMovimiento = "nuevo-movimiento";
    public const string NuevoApartado = "nuevo-apartado";
    public const string NuevaDeuda = "nueva-deuda";
    public const string AbonoDeuda = "abono-deuda";

    /// <summary>Nombres de parámetros de navegación.</summary>
    public static class Parametros
    {
        /// <summary>TipoTransaccion para el formulario de movimiento.</summary>
        public const string Tipo = "tipo";

        /// <summary>Id (int) de un apartado o una deuda.</summary>
        public const string Id = "id";
    }
}
