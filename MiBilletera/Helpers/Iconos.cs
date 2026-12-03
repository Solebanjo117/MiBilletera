namespace MiBilletera.Helpers;

/// <summary>
/// Íconos de la fuente Phosphor (regular, licencia MIT), registrada en MauiProgram.cs con el alias "Iconos".
/// La app no usa emojis: se ven distinto en cada plataforma. Usa estos glifos en su lugar.
///
/// En XAML (con xmlns:helpers="clr-namespace:MiBilletera.Helpers"):
///   &lt;Label Style="{StaticResource Icono}" Text="{x:Static helpers:Iconos.Billetera}" /&gt;
///   &lt;FontImageSource FontFamily="Iconos" Glyph="{x:Static helpers:Iconos.Agregar}" Size="20" /&gt;
///
/// Catálogo completo: https://phosphoricons.com (el código de cada ícono está en src/regular/style.css del paquete @phosphor-icons/web).
/// </summary>
public static class Iconos
{
    /// <summary>Alias de la fuente registrado en MauiProgram.cs.</summary>
    public const string Fuente = "Iconos";

    // ---- Secciones de la app ----
    public const string Billetera = "";        // wallet
    public const string Inicio = "";           // house
    public const string Movimientos = "";      // arrows-left-right
    public const string Lista = "";            // list-bullets
    public const string Sobre = "";            // envelope-simple
    public const string SobreAbierto = "";     // envelope-simple-open
    public const string Recibo = "";           // receipt
    public const string ManoMonedas = "";      // hand-coins
    public const string Alcancia = "";         // piggy-bank

    // ---- Dinero y categorías ----
    public const string Banco = "";            // bank
    public const string Monedas = "";          // coins
    public const string Dinero = "";           // money
    public const string Maletin = "";          // briefcase
    public const string Tienda = "";           // storefront
    public const string Etiqueta = "";         // tag
    public const string Regalo = "";           // gift
    public const string Reembolso = "";        // arrow-counter-clockwise
    public const string Comida = "";           // fork-knife
    public const string Autobus = "";          // bus
    public const string Auto = "";             // car
    public const string Foco = "";             // lightbulb
    public const string Casa = "";             // house
    public const string Salud = "";            // first-aid
    public const string Educacion = "";        // graduation-cap
    public const string Palomitas = "";        // popcorn
    public const string Control = "";          // game-controller
    public const string Bolsa = "";            // shopping-bag

    // ---- Acciones ----
    public const string Agregar = "";          // plus
    public const string Editar = "";           // pencil-simple
    public const string Eliminar = "";         // trash
    public const string MasOpciones = "";      // dots-three
    public const string MasOpcionesCirculo = ""; // dots-three-circle
    public const string Cerrar = "";           // x
    public const string Siguiente = "";        // caret-right
    public const string Nota = "";             // note-pencil

    // ---- Dirección del dinero ----
    public const string Entrada = "";          // arrow-down-left (ingreso: el dinero entra)
    public const string Salida = "";           // arrow-up-right (gasto: el dinero sale)
    public const string TendenciaArriba = "";  // trend-up
    public const string TendenciaAbajo = "";   // trend-down

    // ---- Estados ----
    public const string Palomita = "";         // check
    public const string PalomitaCirculo = "";  // check-circle
    public const string SelloVerificado = "";  // seal-check
    public const string SelloGoma = "";        // stamp
    public const string Advertencia = "";      // warning
    public const string AdvertenciaCirculo = ""; // warning-circle
    public const string Info = "";             // info
    public const string RelojArena = "";       // hourglass
    public const string Meta = "";             // target
    public const string Calendario = "";       // calendar-blank
    public const string CalendarioPalomita = ""; // calendar-check
    public const string CalendarioPuntos = ""; // calendar-dots
}
