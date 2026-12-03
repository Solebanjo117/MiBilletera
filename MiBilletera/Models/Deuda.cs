using MiBilletera.Helpers;
using SQLite;

namespace MiBilletera.Models;

/// <summary>
/// Una deuda (préstamo, tarjeta, pago pendiente). Recibir el dinero de un préstamo NO se registra
/// como ingreso automáticamente; si lo recibiste, regístralo tú como ingreso.
/// </summary>
[Table("Deudas")]
public class Deuda
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>Nombre del acreedor o concepto (por ejemplo "Tarjeta BBVA" o "Préstamo de Ana").</summary>
    [NotNull, MaxLength(80)]
    public string Acreedor { get; set; } = string.Empty;

    /// <summary>Monto total de la deuda, en centavos.</summary>
    public long MontoTotalCentavos { get; set; }

    /// <summary>
    /// Lo que ya se había pagado al registrar la deuda, en centavos.
    /// Es un pago histórico: NO genera un gasto en el historial.
    /// </summary>
    public long PagadoInicialCentavos { get; set; }

    /// <summary>Total pagado en centavos = pagado inicial + suma de abonos registrados en la app.</summary>
    public long PagadoCentavos { get; set; }

    public DateTime? FechaLimite { get; set; }

    [MaxLength(250)]
    public string? Nota { get; set; }

    public DateTime CreadoEn { get; set; }

    /// <summary>Momento en que la deuda quedó liquidada; null mientras siga pendiente.</summary>
    public DateTime? LiquidadaEn { get; set; }

    // ---- Propiedades calculadas (no se guardan) ----

    [Ignore]
    public decimal MontoTotal => Dinero.DeCentavos(MontoTotalCentavos);

    [Ignore]
    public decimal Pagado => Dinero.DeCentavos(PagadoCentavos);

    [Ignore]
    public long PendienteCentavos => Math.Max(0, MontoTotalCentavos - PagadoCentavos);

    [Ignore]
    public decimal Pendiente => Dinero.DeCentavos(PendienteCentavos);

    [Ignore]
    public bool EstaLiquidada => PendienteCentavos == 0;

    /// <summary>Progreso de pago entre 0 y 1.</summary>
    [Ignore]
    public double Progreso => MontoTotalCentavos <= 0 ? 0d : Math.Clamp((double)PagadoCentavos / MontoTotalCentavos, 0d, 1d);

    [Ignore]
    public bool EstaVencida => !EstaLiquidada && FechaLimite is { } limite && limite.Date < DateTime.Today;

    /// <summary>Días que faltan para la fecha límite (negativo si ya pasó); null si no tiene fecha.</summary>
    [Ignore]
    public int? DiasRestantes => FechaLimite is { } limite ? (int)(limite.Date - DateTime.Today).TotalDays : null;

    [Ignore]
    public bool TieneFechaLimite => FechaLimite is not null;
}
