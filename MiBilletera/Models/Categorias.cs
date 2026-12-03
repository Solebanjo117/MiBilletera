using MiBilletera.Helpers;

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

    /// <summary>
    /// Glifo de la fuente de íconos (Phosphor) que representa la categoría.
    /// Muéstralo en un Label con FontFamily="Iconos" (estilo "Icono"); no es un emoji.
    /// </summary>
    public static string Icono(string? categoria) => categoria switch
    {
        "Salario" => Iconos.Maletin,
        "Negocio" => Iconos.Tienda,
        "Ventas" => Iconos.Etiqueta,
        "Regalo" => Iconos.Regalo,
        "Reembolso" => Iconos.Reembolso,
        SaldoInicial => Iconos.Banco,
        "Otros ingresos" => Iconos.Monedas,
        "Comida" => Iconos.Comida,
        "Transporte" => Iconos.Autobus,
        "Servicios" => Iconos.Foco,
        "Vivienda" => Iconos.Casa,
        "Salud" => Iconos.Salud,
        "Educación" => Iconos.Educacion,
        "Ocio" => Iconos.Palomitas,
        "Compras" => Iconos.Bolsa,
        AbonoDeuda => Iconos.Recibo,
        _ => Iconos.Dinero
    };
}