using System.Globalization;

namespace MiBilletera.Converters;

/// <summary>
/// Fechas en español con un formato fijo ("02 dic 2026", "Diciembre 2026").
/// No dependemos de los datos de cultura del dispositivo porque cada plataforma
/// abrevia los meses distinto (por ejemplo "dic." con punto).
/// </summary>
public static class FechasMovimientos
{
    private static readonly string[] MesesLargos =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    ];

    private static readonly string[] MesesCortos =
    [
        "ene", "feb", "mar", "abr", "may", "jun",
        "jul", "ago", "sep", "oct", "nov", "dic"
    ];

    /// <summary>Por ejemplo "02 dic 2026".</summary>
    public static string Corta(DateTime fecha) =>
        $"{fecha.Day:00} {MesesCortos[fecha.Month - 1]} {fecha.Year}";

    /// <summary>Por ejemplo "Diciembre 2026".</summary>
    public static string MesYAnio(DateTime fecha)
    {
        var mes = MesesLargos[fecha.Month - 1];
        return $"{char.ToUpperInvariant(mes[0])}{mes[1..]} {fecha.Year}";
    }
}

/// <summary>
/// Convierte un <see cref="DateTime"/> en texto corto: "02 dic 2026".
/// Se registra en Views/MovimientosRecursos.xaml, que incluyen las páginas de movimientos (no en App.xaml).
/// </summary>
/// <remarks>
/// Los colores verde/rojo de las filas no usan convertidor: van con DataTrigger + AppThemeBinding
/// (ver MovimientosRecursos.xaml) para que cambien solos con el modo claro/oscuro.
/// </remarks>
public sealed class FechaCortaMovimientoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTime fecha ? FechasMovimientos.Corta(fecha) : string.Empty;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
