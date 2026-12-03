using MiBilletera.Helpers;
using SQLite;

namespace MiBilletera.Models;

/// <summary>
/// Historial de abonos y retiros de un apartado. No aparece en el historial de ingresos/gastos,
/// porque mover dinero a un apartado no es gastarlo.
/// </summary>
[Table("MovimientosApartado")]
public class MovimientoApartado
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ApartadoId { get; set; }

    public TipoMovimientoApartado Tipo { get; set; }

    /// <summary>Monto en centavos. Siempre positivo.</summary>
    public long MontoCentavos { get; set; }

    public DateTime Fecha { get; set; }

    [MaxLength(250)]
    public string? Nota { get; set; }

    [Ignore]
    public decimal Monto => Dinero.DeCentavos(MontoCentavos);

    [Ignore]
    public bool EsAbono => Tipo == TipoMovimientoApartado.Abono;

    [Ignore]
    public string MontoConSigno => (EsAbono ? "+" : "−") + Dinero.Formatear(Monto);
}
