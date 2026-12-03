using CommunityToolkit.Mvvm.ComponentModel;
using MiBilletera.Models;

namespace MiBilletera.ViewModels;

/// <summary>
/// Ficha tocable de una categoría en el formulario de movimiento (ícono Phosphor + nombre).
/// La elegida se resalta con el color del tipo: verde si es ingreso, rojo si es gasto.
/// </summary>
public sealed partial class FichaCategoria : ObservableObject
{
    public FichaCategoria(string nombre, bool esIngreso)
    {
        Nombre = nombre;
        EsIngreso = esIngreso;
        Icono = Categorias.Icono(nombre);
    }

    public string Nombre { get; }

    /// <summary>Glifo de la fuente "Iconos": muéstralo con el estilo Icono, no como texto normal.</summary>
    public string Icono { get; }

    public bool EsIngreso { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElegidaIngreso), nameof(ElegidaGasto), nameof(DescripcionAccesible))]
    public partial bool Elegida { get; set; }

    // Los DataTrigger de la ficha usan estas dos propiedades para elegir el color.
    public bool ElegidaIngreso => Elegida && EsIngreso;

    public bool ElegidaGasto => Elegida && !EsIngreso;

    /// <summary>Lo que anuncia el lector de pantalla, por ejemplo "Comida, elegida".</summary>
    public string DescripcionAccesible => Elegida ? $"{Nombre}, elegida" : Nombre;
}
