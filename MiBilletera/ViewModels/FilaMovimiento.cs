using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MiBilletera.Helpers;
using MiBilletera.Models;

namespace MiBilletera.ViewModels;

/// <summary>
/// Una fila de movimiento lista para mostrar (Inicio e Historial). Envuelve la transacción y agrega
/// lo que solo le importa a la vista: el texto secundario y si lleva la línea separadora arriba.
/// </summary>
public sealed partial class FilaMovimiento : ObservableObject
{
    public FilaMovimiento(Transaccion transaccion, string? detalle, bool mostrarSeparador)
    {
        Transaccion = transaccion;
        Detalle = detalle?.Trim() ?? string.Empty;
        MostrarSeparador = mostrarSeparador;
    }

    public Transaccion Transaccion { get; }

    public string Categoria => Transaccion.Categoria;

    public string Icono => Transaccion.Icono;

    public bool EsIngreso => Transaccion.EsIngreso;

    public bool EsAbonoDeuda => Transaccion.EsAbonoDeuda;

    /// <summary>Por ejemplo "+$500.00" o "−$120.00".</summary>
    public string MontoConSigno => Transaccion.MontoConSigno;

    /// <summary>Segunda línea de la fila: la nota o la fecha, según la pantalla. Puede estar vacía.</summary>
    public string Detalle { get; }

    public bool TieneDetalle => Detalle.Length > 0;

    /// <summary>Línea fina sobre la fila. La primera fila de cada grupo no la lleva.</summary>
    [ObservableProperty]
    public partial bool MostrarSeparador { get; set; }

    /// <summary>Lo que anuncia el lector de pantalla, por ejemplo "Comida, gasto de $350.00, Despensa".</summary>
    public string DescripcionAccesible
    {
        get
        {
            var tipo = EsAbonoDeuda ? "abono a deuda" : EsIngreso ? "ingreso" : "gasto";
            var texto = $"{Categoria}, {tipo} de {Dinero.Formatear(Transaccion.Monto)}";
            return TieneDetalle ? $"{texto}, {Detalle}" : texto;
        }
    }
}

/// <summary>
/// Movimientos de un mismo día para la lista agrupada del historial (CollectionView IsGrouped).
/// Es una ObservableCollection para poder quitar una fila sin recargar la lista.
/// </summary>
public sealed class GrupoMovimientosDia : ObservableCollection<FilaMovimiento>
{
    public GrupoMovimientosDia(DateTime dia, string titulo, IEnumerable<FilaMovimiento> filas)
        : base(filas)
    {
        Dia = dia;
        Titulo = titulo;
    }

    public DateTime Dia { get; }

    /// <summary>"Hoy", "Ayer" o "Lunes 30 de noviembre".</summary>
    public string Titulo { get; }
}
