using System.Globalization;
using MiBilletera.Models;

namespace MiBilletera.Converters;

/// <summary>
/// Convierte <see cref="Models.Deuda.DiasRestantes"/> (int?) en el texto de la insignia de vencimiento:
/// "Vence en 5 días", "Vence mañana", "Vence hoy", "Vencida hace 3 días"...
/// PagareViewModel usa <c>Texto</c> directamente; el convertidor queda para usarlo desde XAML.
/// </summary>
public sealed class DeudaVencimientoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int dias ? Texto(dias) : "Sin fecha límite";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    /// <summary>Texto amigable según los días que faltan (negativo = ya pasó la fecha).</summary>
    public static string Texto(int dias) => dias switch
    {
        0 => "Vence hoy",
        1 => "Vence mañana",
        > 1 => $"Vence en {dias} días",
        -1 => "Vencida hace 1 día",
        _ => $"Vencida hace {-dias} días"
    };
}

/// <summary>
/// Convierte una <see cref="Deuda"/> en el texto "87% pagado".
/// No usamos StringFormat='{0:P0}' porque P0 redondea: una deuda con 99.6 % pagado mostraría
/// "100% pagado" junto a "Pendiente: $4.00". Aquí se trunca, así que solo una deuda liquidada llega a 100 %.
/// PagareViewModel y AbonoDeudaViewModel usan <c>Texto</c> directamente (mismo cálculo en lista y abono).
/// </summary>
public sealed class DeudaPorcentajePagadoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Deuda deuda ? Texto(deuda) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    /// <summary>"87% pagado".</summary>
    public static string Texto(Deuda deuda) => $"{Porcentaje(deuda)}% pagado";

    /// <summary>
    /// Porcentaje pagado entre 0 y 100, truncado. Se calcula con centavos (enteros) para evitar errores
    /// de punto flotante: 0.29 * 100 en double da 28.999..., y truncarlo mostraría 28 %.
    /// </summary>
    public static int Porcentaje(Deuda deuda)
    {
        if (deuda.MontoTotalCentavos <= 0 || deuda.PagadoCentavos <= 0)
            return 0;
        if (deuda.EstaLiquidada)
            return 100;

        // División entera: trunca hacia abajo, así que una deuda pendiente nunca pasa de 99 %.
        return (int)(deuda.PagadoCentavos * 100 / deuda.MontoTotalCentavos);
    }
}
