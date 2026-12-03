namespace MiBilletera.Models;

/// <summary>
/// Totales que muestra el dashboard. Se calculan en cada consulta; nada de esto se guarda.
/// </summary>
public sealed record ResumenFinanciero(
    decimal IngresosTotales,
    decimal GastosTotales,
    decimal TotalEnApartados,
    decimal IngresosMes,
    decimal GastosMes,
    decimal DeudaPendiente,
    int DeudasActivas)
{
    /// <summary>SaldoDisponible = ΣIngresos − ΣGastos − ΣApartados.Saldo. Puede ser negativo.</summary>
    public decimal SaldoDisponible => IngresosTotales - GastosTotales - TotalEnApartados;

    /// <summary>Ingresos del mes menos gastos del mes.</summary>
    public decimal BalanceMes => IngresosMes - GastosMes;

    public static ResumenFinanciero Vacio { get; } = new(0m, 0m, 0m, 0m, 0m, 0m, 0);
}
