namespace MiBilletera.Models;

/// <summary>
/// Catálogo fijo de categorías. Las categorías dependen del tipo de movimiento.
/// </summary>
public static class Categorias
{
    /// <summary>Categoría asignada automáticamente a los abonos a deuda. No se elige a mano.</summary>
    public const string AbonoDeuda = "Abono a deuda";

    /// <summary>Úsala para registrar el dinero que ya tenías al empezar a usar la app.</summary>
    public const string SaldoInicial = "Saldo inicial";

    public static IReadOnlyList<string> Ingresos { get; } =
    [
        "Salario",
        "Negocio",
        "Ventas",
        "Regalo",
        "Reembolso",
        SaldoInicial,
        "Otros ingresos"
    ];

    /// <summary>Categorías de gasto que el usuario puede elegir (no incluye <see cref="AbonoDeuda"/>).</summary>
    public static IReadOnlyList<string> Gastos { get; } =
    [
        "Comida",
        "Transporte",
        "Servicios",
        "Vivienda",
        "Salud",
        "Educación",
        "Ocio",
        "Compras",
        "Otros gastos"
    ];

    public static IReadOnlyList<string> Para(TipoTransaccion tipo) =>
        tipo == TipoTransaccion.Ingreso ? Ingresos : Gastos;

    public static bool EsValida(TipoTransaccion tipo, string? categoria) =>
        categoria is not null && Para(tipo).Contains(categoria);

    /// <summary>Emoji que representa la categoría en las listas.</summary>
    public static string Icono(string? categoria) => categoria switch
    {
        "Salario" => "💼",
        "Negocio" => "🏪",
        "Ventas" => "🛒",
        "Regalo" => "🎁",
        "Reembolso" => "↩️",
        SaldoInicial => "🏦",
        "Otros ingresos" => "💰",
        "Comida" => "🍽️",
        "Transporte" => "🚌",
        "Servicios" => "💡",
        "Vivienda" => "🏠",
        "Salud" => "🩺",
        "Educación" => "📚",
        "Ocio" => "🎮",
        "Compras" => "🛍️",
        AbonoDeuda => "🧾",
        _ => "💸"
    };
}
