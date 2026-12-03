using CommunityToolkit.Mvvm.ComponentModel;
using MiBilletera.Converters;
using MiBilletera.Helpers;
using MiBilletera.Models;

namespace MiBilletera.ViewModels;

/// <summary>
/// Una deuda vista como pagaré en la pestaña Deudas: talón con la fecha límite y cuerpo con
/// acreedor, pendiente, progreso e insignia de vencimiento. Todos los textos se calculan aquí
/// para que la plantilla XAML solo los muestre.
/// </summary>
public sealed partial class PagareViewModel : ObservableObject
{
    public PagareViewModel(Deuda deuda) => Deuda = deuda;

    public Deuda Deuda { get; private set; }

    public int Id => Deuda.Id;

    public string Acreedor => Deuda.Acreedor;

    public string Nota => Deuda.Nota?.Trim() ?? string.Empty;

    public bool TieneNota => Nota.Length > 0;

    public decimal Pendiente => Deuda.Pendiente;

    public decimal MontoTotal => Deuda.MontoTotal;

    public decimal Pagado => Deuda.Pagado;

    public double Progreso => Deuda.Progreso;

    /// <summary>"60% pagado" (truncado: una deuda pendiente nunca dice 100 %).</summary>
    public string TextoPorcentaje => DeudaPorcentajePagadoConverter.Texto(Deuda);

    public bool EstaLiquidada => Deuda.EstaLiquidada;

    public bool EstaPendiente => !Deuda.EstaLiquidada;

    /// <summary>Las liquidadas se ven atenuadas (el sello "PAGADO" no).</summary>
    public double Opacidad => Deuda.EstaLiquidada ? 0.55 : 1d;

    // ---------- Talón ----------

    public bool TieneFecha => Deuda.FechaLimite is not null;

    public bool SinFecha => Deuda.FechaLimite is null;

    /// <summary>Día de la fecha límite ("5", "30").</summary>
    public string Dia => Deuda.FechaLimite?.Day.ToString(Dinero.Cultura) ?? string.Empty;

    /// <summary>Mes corto ("dic"); con año si no es el año actual ("ene 2027").</summary>
    public string Mes => Deuda.FechaLimite is { } fecha ? PagareFormato.MesDelTalon(fecha) : string.Empty;

    // ---------- Vencimiento ----------

    /// <summary>La insignia solo aparece en deudas pendientes con fecha límite.</summary>
    public bool MostrarVencimiento => EstaPendiente && TieneFecha;

    /// <summary>"Vence en 3 días", "Vence hoy", "Vencida hace 2 días".</summary>
    public string TextoVencimiento => Deuda.DiasRestantes is int dias ? DeudaVencimientoConverter.Texto(dias) : string.Empty;

    public bool EsVencida => Deuda.EstaVencida;

    /// <summary>Glifo de la insignia: calendario, o advertencia si ya venció.</summary>
    public string IconoVencimiento => EsVencida ? Iconos.Advertencia : Iconos.Calendario;

    /// <summary>Vence en los próximos 7 días (incluye hoy): la insignia se pinta carmín.</summary>
    public bool EsProxima => EstaPendiente && Deuda.DiasRestantes is >= 0 and <= PagareFormato.DiasProxima;

    // ---------- Liquidada ----------

    public bool TieneFechaLiquidacion => Deuda.LiquidadaEn is not null;

    /// <summary>"Liquidada el 12 nov 2026".</summary>
    public string TextoLiquidada => Deuda.LiquidadaEn is { } fecha
        ? $"Liquidada el {PagareFormato.FechaCorta(fecha)}"
        : string.Empty;

    // ---------- Accesibilidad ----------

    public string DescripcionMasOpciones => $"Más opciones de {Acreedor}";

    public string DescripcionAbonar => $"Abonar a {Acreedor}";

    /// <summary>
    /// Reemplaza la deuda conservando este objeto: los bindings se refrescan y la BarraProgreso
    /// se desliza del valor anterior al nuevo (así se ve el efecto de un abono al volver a la lista).
    /// </summary>
    public void Actualizar(Deuda deuda)
    {
        Deuda = deuda;
        foreach (var propiedad in PropiedadesCalculadas)
            OnPropertyChanged(propiedad);
    }

    // Se notifican una por una (y no con string.Empty) para no depender de cómo cada tipo de binding lo interpreta.
    private static readonly string[] PropiedadesCalculadas =
    [
        nameof(Acreedor), nameof(Nota), nameof(TieneNota), nameof(Pendiente), nameof(MontoTotal), nameof(Pagado),
        nameof(Progreso), nameof(TextoPorcentaje), nameof(EstaLiquidada), nameof(EstaPendiente), nameof(Opacidad), nameof(TieneFecha),
        nameof(SinFecha), nameof(Dia), nameof(Mes), nameof(MostrarVencimiento), nameof(TextoVencimiento),
        nameof(EsVencida), nameof(IconoVencimiento), nameof(EsProxima), nameof(TieneFechaLiquidacion), nameof(TextoLiquidada),
        nameof(DescripcionMasOpciones), nameof(DescripcionAbonar)
    ];
}

/// <summary>Formatos de fecha de los pagarés (independientes de la abreviatura de mes de la cultura).</summary>
public static class PagareFormato
{
    /// <summary>Días antes de la fecha límite en que la insignia cambia a carmín.</summary>
    public const int DiasProxima = 7;

    private static readonly string[] MesesCortos =
        ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

    public static string MesCorto(DateTime fecha) => MesesCortos[fecha.Month - 1];

    /// <summary>"dic" si es del año actual; "ene 2027" si no.</summary>
    public static string MesDelTalon(DateTime fecha) =>
        fecha.Year == DateTime.Today.Year ? MesCorto(fecha) : $"{MesCorto(fecha)} {fecha.Year}";

    /// <summary>"12 nov 2026".</summary>
    public static string FechaCorta(DateTime fecha) => $"{fecha.Day} {MesCorto(fecha)} {fecha.Year}";
}
