using MiBilletera.Helpers;
using SQLite;

namespace MiBilletera.Models;

/// <summary>
/// Un apartado (sobre o meta de ahorro). El dinero que contiene ya no forma parte del saldo disponible.
/// Su saldo solo cambia con abonos y retiros (ver <see cref="MovimientoApartado"/>).
/// </summary>
[Table("Apartados")]
public class Apartado
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(60)]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Monto objetivo en centavos (mayor que cero).</summary>
    public long MetaCentavos { get; set; }

    /// <summary>Dinero guardado actualmente en el apartado, en centavos. Empieza en 0.</summary>
    public long SaldoCentavos { get; set; }

    public DateTime CreadoEn { get; set; }

    // ---- Propiedades calculadas (no se guardan) ----

    [Ignore]
    public decimal Meta => Dinero.DeCentavos(MetaCentavos);

    [Ignore]
    public decimal Saldo => Dinero.DeCentavos(SaldoCentavos);

    /// <summary>Lo que falta para la meta (0 si ya se alcanzó).</summary>
    [Ignore]
    public decimal Faltante => Math.Max(0m, Meta - Saldo);

    /// <summary>Progreso entre 0 y 1, listo para un ProgressBar.</summary>
    [Ignore]
    public double Progreso => MetaCentavos <= 0 ? 0d : Math.Clamp((double)SaldoCentavos / MetaCentavos, 0d, 1d);

    [Ignore]
    public bool MetaAlcanzada => MetaCentavos > 0 && SaldoCentavos >= MetaCentavos;

    [Ignore]
    public string ProgresoTexto => $"{Math.Floor(Progreso * 100):0} %";
}
