using MiBilletera.Helpers;
using SQLite;

namespace MiBilletera.Models;

/// <summary>
/// Un movimiento del historial general: un ingreso o un gasto.
/// Los abonos a deuda también son transacciones (tipo Gasto, con <see cref="DeudaId"/>).
/// </summary>
[Table("Transacciones")]
public class Transaccion
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public TipoTransaccion Tipo { get; set; }

    /// <summary>Monto en centavos. Siempre positivo; el tipo indica si suma o resta.</summary>
    public long MontoCentavos { get; set; }

    [NotNull, MaxLength(50)]
    public string Categoria { get; set; } = string.Empty;

    /// <summary>Fecha del movimiento (solo la parte de fecha es relevante).</summary>
    [Indexed]
    public DateTime Fecha { get; set; }

    [MaxLength(250)]
    public string? Nota { get; set; }

    /// <summary>Si no es null, este gasto es un abono a la deuda con ese Id.</summary>
    [Indexed]
    public int? DeudaId { get; set; }

    public DateTime CreadoEn { get; set; }

    // ---- Propiedades calculadas (no se guardan) ----

    [Ignore]
    public decimal Monto
    {
        get => Dinero.DeCentavos(MontoCentavos);
        set => MontoCentavos = Dinero.ACentavos(value);
    }

    [Ignore]
    public bool EsIngreso => Tipo == TipoTransaccion.Ingreso;

    [Ignore]
    public bool EsAbonoDeuda => DeudaId is not null;

    [Ignore]
    public bool TieneNota => !string.IsNullOrWhiteSpace(Nota);

    [Ignore]
    public string Icono => Categorias.Icono(Categoria);

    /// <summary>Monto con signo para mostrar en listas, por ejemplo "+$500.00" o "−$120.00".</summary>
    [Ignore]
    public string MontoConSigno => (EsIngreso ? "+" : "−") + Dinero.Formatear(Monto);
}
