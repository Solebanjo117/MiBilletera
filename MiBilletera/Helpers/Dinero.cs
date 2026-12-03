using System.Globalization;

namespace MiBilletera.Helpers;

/// <summary>
/// Utilidades para manejar dinero sin errores de redondeo.
/// Los montos se guardan en la base de datos como centavos (long) y se exponen como decimal.
/// </summary>
public static class Dinero
{
    /// <summary>Monto máximo aceptado en un solo movimiento: 999,999,999.99.</summary>
    public const decimal MontoMaximo = 999_999_999.99m;

    /// <summary>Cultura usada para mostrar montos y fechas (pesos mexicanos).</summary>
    public static CultureInfo Cultura { get; } = CrearCultura();

    public static long ACentavos(decimal monto) =>
        (long)Math.Round(monto * 100m, 0, MidpointRounding.AwayFromZero);

    public static decimal DeCentavos(long centavos) => centavos / 100m;

    /// <summary>Formatea un monto como moneda, por ejemplo <c>$1,234.50</c>.</summary>
    public static string Formatear(decimal monto) => monto.ToString("C2", Cultura);

    /// <summary>Formatea un monto en centavos como moneda.</summary>
    public static string Formatear(long centavos) => Formatear(DeCentavos(centavos));

    /// <summary>
    /// Convierte lo que escribe el usuario en un monto. Acepta "$1,234.50", "1234.5", "1234,50" o "1.234,50".
    /// Devuelve false si el texto no es un número válido, es negativo o supera <see cref="MontoMaximo"/>.
    /// El resultado se redondea a 2 decimales.
    /// </summary>
    public static bool TryParse(string? texto, out decimal monto)
    {
        monto = 0m;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var limpio = texto
            .Replace("MXN", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("$", string.Empty)
            .Replace(" ", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();

        if (limpio.Length == 0 || limpio.StartsWith('-'))
            return false;

        var ultimaComa = limpio.LastIndexOf(',');
        var ultimoPunto = limpio.LastIndexOf('.');

        if (ultimaComa >= 0 && ultimoPunto >= 0)
        {
            // Ambos separadores: el que aparece al final es el decimal.
            limpio = ultimaComa > ultimoPunto
                ? limpio.Replace(".", string.Empty).Replace(',', '.')
                : limpio.Replace(",", string.Empty);
        }
        else if (ultimaComa >= 0)
        {
            // Solo comas: "1,000" o "1,000,000" son miles; "12,5" o "12,50" es decimal.
            var digitosDespues = limpio.Length - ultimaComa - 1;
            var esDecimal = limpio.Count(c => c == ',') == 1 && digitosDespues is 1 or 2;
            limpio = esDecimal ? limpio.Replace(',', '.') : limpio.Replace(",", string.Empty);
        }
        else if (ultimoPunto >= 0 && limpio.Count(c => c == '.') > 1)
        {
            // Varios puntos: "1.000.000" son separadores de miles.
            limpio = limpio.Replace(".", string.Empty);
        }

        if (!decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor))
            return false;

        valor = Math.Round(valor, 2, MidpointRounding.AwayFromZero);
        if (valor < 0m || valor > MontoMaximo)
            return false;

        monto = valor;
        return true;
    }

    private static CultureInfo CrearCultura()
    {
        try
        {
            return CultureInfo.GetCultureInfo("es-MX");
        }
        catch (CultureNotFoundException)
        {
            // Plataformas sin datos de cultura completos: usamos un formato equivalente.
            var cultura = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            cultura.NumberFormat.CurrencySymbol = "$";
            cultura.NumberFormat.CurrencyPositivePattern = 0;
            cultura.NumberFormat.CurrencyNegativePattern = 1;
            return CultureInfo.ReadOnly(cultura);
        }
    }
}
