using System.Globalization;
using MiBilletera.Helpers;
using MiBilletera.Models;

namespace MiBilletera.Converters;

/// <summary>
/// Convierte un monto decimal en texto de moneda ("$1,234.50").
/// Registrado en App.xaml como <c>Moneda</c>.
/// </summary>
public sealed class MonedaConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        decimal d => Dinero.Formatear(d),
        double d => Dinero.Formatear((decimal)d),
        int i => Dinero.Formatear((decimal)i),
        _ => Dinero.Formatear(0m)
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Dinero.TryParse(value as string, out var monto) ? monto : 0m;
}

/// <summary>Invierte un bool. Registrado como <c>BoolInverso</c>.</summary>
public sealed class BoolInversoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;
}

/// <summary>true si el texto no es nulo ni vacío. Registrado como <c>TextoNoVacio</c>.</summary>
public sealed class TextoNoVacioConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        !string.IsNullOrWhiteSpace(value as string);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Color verde para ingresos y rojo para gastos. Acepta <see cref="TipoTransaccion"/> o un bool "es ingreso".
/// Registrado como <c>TipoAColor</c>.
/// </summary>
public sealed class TipoAColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var esIngreso = value switch
        {
            TipoTransaccion t => t == TipoTransaccion.Ingreso,
            bool b => b,
            _ => true
        };

        return ColoresApp.Obtener(esIngreso ? ColoresApp.Ingreso : ColoresApp.Gasto);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Color según el signo de un monto: rojo si es negativo; si no, el color del texto principal
/// (o verde si el parámetro es "verde"). Registrado como <c>SignoAColor</c>.
/// </summary>
public sealed class SignoAColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var monto = value switch
        {
            decimal d => d,
            double d => (decimal)d,
            int i => i,
            _ => 0m
        };

        if (monto < 0m)
            return ColoresApp.Obtener(ColoresApp.Gasto);

        return string.Equals(parameter as string, "verde", StringComparison.OrdinalIgnoreCase)
            ? ColoresApp.Obtener(ColoresApp.Ingreso)
            : ColoresApp.Obtener(ColoresApp.TextoPrincipal);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
