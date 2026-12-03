using CommunityToolkit.Mvvm.ComponentModel;
using MiBilletera.Helpers;
using MiBilletera.Models;

namespace MiBilletera.ViewModels;

/// <summary>
/// Un apartado con sus textos ya preparados para el sobre de la lista.
/// Cuando cambia (abono, retiro o edición) se actualiza en su lugar con <see cref="Actualizar"/>:
/// así la barra de progreso anima el cambio en vez de redibujarse desde cero.
/// </summary>
public sealed class ApartadoItemViewModel : ObservableObject
{
    // Propiedades que dependen del modelo; se notifican juntas cuando el modelo cambia.
    private static readonly string[] PropiedadesCalculadas =
    [
        nameof(Apartado), nameof(Nombre), nameof(Saldo), nameof(Meta), nameof(Faltante),
        nameof(Progreso), nameof(ProgresoTexto), nameof(MetaAlcanzada), nameof(MetaPendiente),
        nameof(TieneSaldo), nameof(SaldoTexto), nameof(MetaTexto), nameof(FaltanteTexto)
    ];

    public ApartadoItemViewModel(Apartado apartado)
    {
        Apartado = apartado;
    }

    /// <summary>El modelo original, por si se necesita algún dato extra.</summary>
    public Apartado Apartado { get; private set; }

    public int Id => Apartado.Id;

    public string Nombre => Apartado.Nombre;

    public decimal Saldo => Apartado.Saldo;

    public decimal Meta => Apartado.Meta;

    public decimal Faltante => Apartado.Faltante;

    /// <summary>Entre 0 y 1, listo para la BarraProgreso.</summary>
    public double Progreso => Apartado.Progreso;

    /// <summary>Por ejemplo "31 %".</summary>
    public string ProgresoTexto => Apartado.ProgresoTexto;

    public bool MetaAlcanzada => Apartado.MetaAlcanzada;

    public bool MetaPendiente => !Apartado.MetaAlcanzada;

    public bool TieneSaldo => Apartado.SaldoCentavos > 0;

    /// <summary>Lo guardado, por ejemplo "$1,200.00".</summary>
    public string SaldoTexto => Dinero.Formatear(Saldo);

    /// <summary>Por ejemplo "de $5,000.00".</summary>
    public string MetaTexto => $"de {Dinero.Formatear(Meta)}";

    /// <summary>Por ejemplo "Faltan $3,800.00".</summary>
    public string FaltanteTexto => $"Faltan {Dinero.Formatear(Faltante)}";

    /// <summary>true si el apartado guardado tiene los mismos datos que se muestran ahora.</summary>
    public bool TieneLosMismosDatos(Apartado otro) =>
        otro.Id == Apartado.Id
        && otro.Nombre == Apartado.Nombre
        && otro.MetaCentavos == Apartado.MetaCentavos
        && otro.SaldoCentavos == Apartado.SaldoCentavos;

    /// <summary>Muestra los datos nuevos del mismo apartado (mismo Id) sin recrear el sobre.</summary>
    public void Actualizar(Apartado apartado)
    {
        if (apartado.Id != Apartado.Id)
            throw new ArgumentException("Solo se puede actualizar con el mismo apartado.", nameof(apartado));

        if (TieneLosMismosDatos(apartado))
            return;

        Apartado = apartado;
        foreach (var propiedad in PropiedadesCalculadas)
            OnPropertyChanged(propiedad);
    }
}
