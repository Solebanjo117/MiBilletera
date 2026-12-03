using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Formulario para crear un apartado o editar uno existente.
/// Si la navegación trae el parámetro <see cref="Rutas.Parametros.Id"/>, se abre en modo edición.
/// </summary>
public partial class NuevoApartadoViewModel : BaseViewModel, IQueryAttributable
{
    /// <summary>Largo máximo del nombre (igual que la columna Nombre de <see cref="Apartado"/>).</summary>
    public const int LargoMaximoNombre = 60;

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    // Id del apartado que se edita (null = crear uno nuevo) y si ya se cargaron sus datos.
    private int? _idApartado;
    private bool _datosCargados;

    public NuevoApartadoViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Nuevo apartado";
        Nombre = string.Empty;
        MetaTexto = string.Empty;
        MetaVistaPrevia = string.Empty;
        TextoBotonGuardar = "Crear apartado";
        TextoAyuda = $"Tu apartado empieza en {Dinero.Formatear(0m)}. Después, desde la lista, usa «Abonar» " +
                     "para pasarle dinero de tu saldo disponible. Ese dinero sigue siendo tuyo; solo queda separado.";
    }

    [ObservableProperty]
    public partial string Nombre { get; set; }

    /// <summary>Lo que el usuario escribe en el campo de la meta (se interpreta con Dinero.TryParse).</summary>
    [ObservableProperty]
    public partial string MetaTexto { get; set; }

    /// <summary>Cómo se entendió la meta escrita, por ejemplo "Meta: $5,000.00".</summary>
    [ObservableProperty]
    public partial string MetaVistaPrevia { get; set; }

    [ObservableProperty]
    public partial string TextoAyuda { get; set; }

    [ObservableProperty]
    public partial string TextoBotonGuardar { get; set; }

    [ObservableProperty]
    public partial bool EsEdicion { get; set; }

    // El toolkit genera este método parcial; se llama cada vez que cambia MetaTexto.
    partial void OnMetaTextoChanged(string value)
    {
        MetaVistaPrevia = Dinero.TryParse(value, out var meta) && meta > 0m
            ? $"Meta: {Dinero.Formatear(meta)}"
            : string.Empty;
    }

    /// <summary>Shell llama a este método con los parámetros de navegación antes de mostrar la página.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue(Rutas.Parametros.Id, out var valor))
            return;

        var id = valor switch
        {
            int n => n,
            string s when int.TryParse(s, out var n) => n,
            _ => 0
        };

        if (id <= 0)
            return;

        _idApartado = id;
        _datosCargados = false;
        EsEdicion = true;
        Titulo = "Editar apartado";
        TextoBotonGuardar = "Guardar cambios";
        TextoAyuda = "Cambiar el nombre o la meta no mueve dinero; para eso usa «Abonar» o «Retirar» en la lista.";
    }

    /// <summary>La página lo llama en OnAppearing: en modo edición carga los datos (una sola vez).</summary>
    public async Task InicializarAsync()
    {
        if (_idApartado is not int id || _datosCargados)
            return;

        Apartado? apartado = null;
        var ok = await EjecutarAsync(async () =>
        {
            apartado = await _db.ObtenerApartadoAsync(id);
        }, "No se pudo cargar el apartado");

        if (!ok)
            return;

        if (apartado is null)
        {
            await Dialogos.MostrarAlertaAsync("Apartado no encontrado", "Este apartado ya no existe. Es posible que se haya eliminado.");
            await _navegacion.VolverAsync();
            return;
        }

        _datosCargados = true;
        Nombre = apartado.Nombre;
        MetaTexto = apartado.Meta.ToString("N2", Dinero.Cultura);
        TextoAyuda = $"Este apartado tiene {Dinero.Formatear(apartado.Saldo)}. Cambiar el nombre o la meta no mueve dinero; " +
                     "para eso usa «Abonar» o «Retirar» en la lista.";
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        var nombre = (Nombre ?? string.Empty).Trim();

        if (nombre.Length == 0)
        {
            await Dialogos.MostrarAlertaAsync("Falta el nombre", "Escribe un nombre para tu apartado, por ejemplo «Emergencias» o «Vacaciones».");
            return;
        }

        if (nombre.Length > LargoMaximoNombre)
        {
            await Dialogos.MostrarAlertaAsync("Nombre muy largo", $"El nombre puede tener hasta {LargoMaximoNombre} caracteres.");
            return;
        }

        if (string.IsNullOrWhiteSpace(MetaTexto))
        {
            await Dialogos.MostrarAlertaAsync("Falta la meta", "Escribe cuánto quieres juntar, por ejemplo 5000.");
            return;
        }

        if (!Dinero.TryParse(MetaTexto, out var meta))
        {
            await Dialogos.MostrarAlertaAsync(
                "Meta no válida",
                $"Escribe solo el número, por ejemplo 5000 o 12,500.50 (máximo {Dinero.Formatear(Dinero.MontoMaximo)}).");
            return;
        }

        if (meta <= 0m)
        {
            await Dialogos.MostrarAlertaAsync("Meta no válida", "La meta debe ser mayor que cero.");
            return;
        }

        // El servicio también valida (nombre único, meta > 0) y su mensaje se muestra como alerta.
        var guardado = await EjecutarAsync(async () =>
        {
            if (_idApartado is int id)
                await _db.ActualizarApartadoAsync(id, nombre, meta);
            else
                await _db.CrearApartadoAsync(nombre, meta);
        }, "No se pudo guardar el apartado");

        if (guardado)
            await _navegacion.VolverAsync();
    }

    [RelayCommand]
    private Task CancelarAsync() => _navegacion.VolverAsync();
}
