using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Pestaña "Apartados": los sobres (metas de ahorro) con su progreso, totales y acciones
/// (abonar, retirar y, desde "más opciones", editar o eliminar).
/// </summary>
public partial class ApartadosViewModel : BaseViewModel
{
    private const string ErrorAlCargar = "No se pudieron cargar los apartados";

    // Opciones de la hoja "Más opciones" de cada sobre.
    private const string OpcionEditar = "Editar";
    private const string OpcionEliminar = "Eliminar apartado";

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public ApartadosViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Apartados";
        Apartados = [];
        ResumenLista = string.Empty;
    }

    /// <summary>Tarjetas de la lista. Es la misma colección siempre; solo cambia su contenido.</summary>
    public ObservableCollection<ApartadoItemViewModel> Apartados { get; }

    /// <summary>Dinero que todavía se puede mover a un apartado.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaldoDisponibleNegativo))]
    public partial decimal SaldoDisponible { get; set; }

    /// <summary>
    /// true si el saldo disponible es negativo. La página lo usa en un DataTrigger para
    /// pintar el monto de rojo (el color en sí lo decide el XAML con AppThemeBinding).
    /// </summary>
    public bool SaldoDisponibleNegativo => SaldoDisponible < 0m;

    /// <summary>Suma de los saldos de todos los apartados.</summary>
    [ObservableProperty]
    public partial decimal TotalEnApartados { get; set; }

    /// <summary>Línea de contexto bajo el título, por ejemplo "4 sobres, 1 meta cumplida".</summary>
    [ObservableProperty]
    public partial string ResumenLista { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarEstadoVacio))]
    public partial bool HayApartados { get; set; }

    /// <summary>Evita mostrar el estado vacío por un instante antes de la primera carga.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarEstadoVacio))]
    public partial bool YaCargo { get; set; }

    public bool MostrarEstadoVacio => YaCargo && !HayApartados;

    // ---------- Carga ----------

    /// <summary>La página lo ejecuta en OnAppearing para reflejar cambios hechos en otras pestañas.</summary>
    [RelayCommand]
    private Task CargarAsync() => EjecutarAsync(RecargarDatosAsync, ErrorAlCargar);

    /// <summary>Lee apartados y saldo disponible y actualiza la pantalla. Se usa dentro de EjecutarAsync.</summary>
    private async Task RecargarDatosAsync()
    {
        var apartados = await _db.ObtenerApartadosAsync();
        var disponible = await _db.ObtenerSaldoDisponibleAsync();

        SincronizarLista(apartados);

        SaldoDisponible = disponible;
        TotalEnApartados = apartados.Sum(a => a.Saldo);
        HayApartados = apartados.Count > 0;
        ResumenLista = CrearResumen(apartados);
        YaCargo = true;
    }

    /// <summary>
    /// Si los apartados son los mismos (mismo orden), actualiza cada sobre en su lugar:
    /// la lista no regresa al inicio y la barra anima el abono o el retiro.
    /// </summary>
    private void SincronizarLista(List<Apartado> apartados)
    {
        var mismosApartados = apartados.Count == Apartados.Count
            && apartados.Select(a => a.Id).SequenceEqual(Apartados.Select(i => i.Id));

        if (!mismosApartados)
        {
            Apartados.Clear();
            foreach (var apartado in apartados)
                Apartados.Add(new ApartadoItemViewModel(apartado));
            return;
        }

        for (var i = 0; i < apartados.Count; i++)
            Apartados[i].Actualizar(apartados[i]);
    }

    private static string CrearResumen(List<Apartado> apartados)
    {
        var total = apartados.Count;
        if (total == 0)
            return "Separa dinero para lo que viene";

        var texto = total == 1 ? "1 sobre" : $"{total} sobres";

        var cumplidas = apartados.Count(a => a.MetaAlcanzada);
        if (cumplidas > 0)
            texto += cumplidas == 1 ? ", 1 meta cumplida" : $", {cumplidas} metas cumplidas";

        return texto;
    }

    // ---------- Navegación ----------

    [RelayCommand]
    private Task NuevoApartadoAsync() => _navegacion.IrAAsync(Rutas.NuevoApartado);

    /// <summary>Botón "más opciones" del sobre: hoja de acciones con Editar y Eliminar apartado.</summary>
    [RelayCommand]
    private async Task MasOpcionesAsync(ApartadoItemViewModel? item)
    {
        if (item is null || EstaOcupado)
            return;

        var opcion = await Dialogos.ElegirOpcionAsync(item.Nombre, OpcionEliminar, OpcionEditar);
        switch (opcion)
        {
            case OpcionEditar:
                await EditarAsync(item);
                break;
            case OpcionEliminar:
                await EliminarAsync(item);
                break;
        }
    }

    private Task EditarAsync(ApartadoItemViewModel item)
    {
        // El formulario recibe el Id y se abre en modo edición.
        return _navegacion.IrAAsync(Rutas.NuevoApartado, new Dictionary<string, object>
        {
            [Rutas.Parametros.Id] = item.Id
        });
    }

    // ---------- Abonar, retirar y eliminar ----------

    [RelayCommand]
    private async Task AbonarAsync(ApartadoItemViewModel? item)
    {
        if (item is null || EstaOcupado)
            return;

        if (SaldoDisponible <= 0m)
        {
            await Dialogos.MostrarAlertaAsync(
                "Sin saldo disponible",
                "Ahora no tienes dinero disponible para apartar. Registra un ingreso o retira dinero de otro apartado.");
            return;
        }

        var mensaje = $"¿Cuánto quieres pasar a «{item.Nombre}»?\nDisponible para apartar: {Dinero.Formatear(SaldoDisponible)}";
        if (!item.MetaAlcanzada)
            mensaje += $"\nTe faltan {Dinero.Formatear(item.Faltante)} para la meta.";

        var monto = await PedirMontoAsync("Abonar al apartado", mensaje, "Abonar");
        if (monto is null)
            return;

        var yaEstabaCumplida = item.MetaAlcanzada;
        Apartado? actualizado = null;
        var ok = await EjecutarAsync(async () =>
        {
            // El servicio valida que el monto no supere el saldo disponible.
            actualizado = await _db.AbonarApartadoAsync(item.Id, monto.Value);
            await RecargarDatosAsync();
        }, "No se pudo abonar");

        if (!ok)
        {
            await RecargarSinAvisoAsync();
            return;
        }

        // "item" ya muestra los datos nuevos, por eso se compara con el estado previo guardado aquí.
        if (!yaEstabaCumplida && actualizado?.MetaAlcanzada == true)
        {
            await Dialogos.MostrarAlertaAsync(
                "Meta cumplida",
                $"Juntaste {Dinero.Formatear(actualizado.Meta)} en «{actualizado.Nombre}». Ese dinero sigue apartado hasta que lo retires.");
        }
    }

    [RelayCommand]
    private async Task RetirarAsync(ApartadoItemViewModel? item)
    {
        if (item is null || EstaOcupado)
            return;

        if (!item.TieneSaldo)
        {
            await Dialogos.MostrarAlertaAsync(
                "Apartado vacío",
                $"«{item.Nombre}» no tiene dinero para retirar todavía.");
            return;
        }

        var mensaje = $"¿Cuánto quieres sacar de «{item.Nombre}»?\nEn el apartado hay {Dinero.Formatear(item.Saldo)}. " +
                      "El dinero regresa a tu saldo disponible.";

        var monto = await PedirMontoAsync("Retirar del apartado", mensaje, "Retirar");
        if (monto is null)
            return;

        var ok = await EjecutarAsync(async () =>
        {
            // El servicio valida que el monto no supere el saldo del apartado.
            await _db.RetirarApartadoAsync(item.Id, monto.Value);
            await RecargarDatosAsync();
        }, "No se pudo retirar");

        if (!ok)
            await RecargarSinAvisoAsync();
    }

    private async Task EliminarAsync(ApartadoItemViewModel item)
    {
        var mensaje = item.TieneSaldo
            ? $"Se eliminará «{item.Nombre}» y su historial. Los {Dinero.Formatear(item.Saldo)} que tiene regresarán a tu saldo disponible."
            : $"Se eliminará «{item.Nombre}». Está vacío, así que tu saldo disponible no cambia.";

        var confirmado = await Dialogos.ConfirmarAsync("¿Eliminar apartado?", mensaje, "Eliminar", "Cancelar");
        if (!confirmado)
            return;

        var ok = await EjecutarAsync(async () =>
        {
            await _db.EliminarApartadoAsync(item.Id);
            await RecargarDatosAsync();
        }, "No se pudo eliminar");

        if (!ok)
            await RecargarSinAvisoAsync();
    }

    // ---------- Ayudantes ----------

    /// <summary>
    /// Pide un monto con un diálogo numérico. Devuelve null si el usuario cancela
    /// o si escribe algo que no es un monto válido (en ese caso le avisa).
    /// </summary>
    private async Task<decimal?> PedirMontoAsync(string titulo, string mensaje, string aceptar)
    {
        var texto = await Dialogos.PedirTextoAsync(
            titulo,
            mensaje,
            aceptar,
            "Cancelar",
            placeholder: "0.00",
            numerico: true);

        if (texto is null)
            return null; // Canceló.

        if (!Dinero.TryParse(texto, out var monto) || monto <= 0m)
        {
            await Dialogos.MostrarAlertaAsync(
                "Monto no válido",
                "Escribe un monto mayor que cero, por ejemplo 500 o 1,250.50.");
            return null;
        }

        return monto;
    }

    /// <summary>
    /// Tras un error (por ejemplo, el apartado ya no existe) recargamos para que la pantalla
    /// muestre el estado real. El error ya se mostró, así que no avisamos de nuevo.
    /// </summary>
    private async Task RecargarSinAvisoAsync()
    {
        try
        {
            await RecargarDatosAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[MiBilletera] No se pudo recargar apartados: {ex}");
        }
    }
}
