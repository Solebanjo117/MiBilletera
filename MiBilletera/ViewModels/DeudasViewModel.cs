using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Pestaña "Deudas": cada deuda es un pagaré. Resumen de lo que falta pagar, filtro
/// Pendientes / Liquidadas y acciones para crear, abonar y eliminar deudas.
/// </summary>
public partial class DeudasViewModel : BaseViewModel
{
    /// <summary>Opción destructiva del menú "más opciones" de cada pagaré.</summary>
    public const string OpcionEliminar = "Eliminar deuda";

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    // Todas las deudas leídas de la base (ya ordenadas); el filtro decide cuáles se muestran.
    private List<PagareViewModel> _todas = [];

    // Evita mostrar el estado vacío antes de la primera carga.
    private bool _cargado;

    public DeudasViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Deudas";
        DeudasVisibles = [];
        TextoDeudasActivas = string.Empty;
        TextoContexto = string.Empty;
        TituloVacio = string.Empty;
        MensajeVacio = string.Empty;
        TextoAccionVacio = string.Empty;

        // Al final: dispara OnMostrandoPendientesChanged, que aplica el filtro.
        MostrandoPendientes = true;
    }

    // ---------- Lista y resumen ----------

    /// <summary>Pagarés del filtro actual (ObtenerDeudasAsync ya los entrega ordenados).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<PagareViewModel> DeudasVisibles { get; set; }

    [ObservableProperty]
    public partial decimal DeudaPendienteTotal { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinDeudasPendientes))]
    public partial int ConteoPendientes { get; set; }

    [ObservableProperty]
    public partial int ConteoLiquidadas { get; set; }

    /// <summary>true si hay al menos una deuda registrada (pendiente o liquidada).</summary>
    [ObservableProperty]
    public partial bool HayDeudas { get; set; }

    /// <summary>"en 3 deudas activas", "en 1 deuda activa" o "No tienes deudas activas".</summary>
    [ObservableProperty]
    public partial string TextoDeudasActivas { get; set; }

    /// <summary>Línea de contexto bajo el título: deudas vencidas o cuánto llevas pagado.</summary>
    [ObservableProperty]
    public partial string TextoContexto { get; set; }

    /// <summary>true si la línea de contexto avisa de deudas vencidas (se pinta en rojo).</summary>
    [ObservableProperty]
    public partial bool ContextoEsAlerta { get; set; }

    public bool SinDeudasPendientes => ConteoPendientes == 0;

    // ---------- Filtro ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoLiquidadas))]
    public partial bool MostrandoPendientes { get; set; }

    public bool MostrandoLiquidadas => !MostrandoPendientes;

    // El toolkit genera este método parcial y lo llama cada vez que cambia MostrandoPendientes.
    partial void OnMostrandoPendientesChanged(bool value) => AplicarFiltro();

    // ---------- Estado vacío (distinto para cada segmento) ----------

    [ObservableProperty]
    public partial bool MostrarVacio { get; set; }

    [ObservableProperty]
    public partial string TituloVacio { get; set; }

    [ObservableProperty]
    public partial string MensajeVacio { get; set; }

    /// <summary>Texto del botón del estado vacío ("Registrar deuda" o "Ver pendientes").</summary>
    [ObservableProperty]
    public partial string TextoAccionVacio { get; set; }

    // ---------- Comandos ----------

    /// <summary>Recarga las deudas. La página lo llama en OnAppearing.</summary>
    [RelayCommand]
    private Task CargarAsync() => EjecutarAsync(RecargarAsync, "No se pudieron cargar tus deudas");

    [RelayCommand]
    private void VerPendientes() => MostrandoPendientes = true;

    [RelayCommand]
    private void VerLiquidadas() => MostrandoPendientes = false;

    [RelayCommand]
    private Task NuevaDeudaAsync() => _navegacion.IrAAsync(Rutas.NuevaDeuda);

    /// <summary>
    /// Botón secundario del estado vacío: cambia al otro segmento. (Sin ninguna deuda, la página
    /// muestra en su lugar el botón "Registrar deuda".)
    /// </summary>
    [RelayCommand]
    private void AccionVacio() => MostrandoPendientes = !MostrandoPendientes;

    /// <summary>Abre el formulario de abono pasando el Id de la deuda como parámetro de navegación.</summary>
    [RelayCommand]
    private Task AbonarAsync(PagareViewModel? pagare)
    {
        if (pagare is null || pagare.EstaLiquidada)
            return Task.CompletedTask;

        return _navegacion.IrAAsync(Rutas.AbonoDeuda, new Dictionary<string, object>
        {
            [Rutas.Parametros.Id] = pagare.Id
        });
    }

    /// <summary>Menú "más opciones" del pagaré: por ahora solo ofrece eliminar la deuda (con confirmación).</summary>
    [RelayCommand]
    private async Task MasOpcionesAsync(PagareViewModel? pagare)
    {
        if (pagare is null)
            return;

        var eleccion = await Dialogos.ElegirOpcionAsync(pagare.Acreedor, OpcionEliminar);
        if (eleccion == OpcionEliminar)
            await EliminarAsync(pagare.Deuda);
    }

    // ---------- Lógica interna ----------

    private async Task EliminarAsync(Deuda deuda)
    {
        // Abonos hechos desde la app (lo pagado al registrarla es histórico y no generó gastos).
        var abonadoEnApp = Math.Max(0, deuda.PagadoCentavos - deuda.PagadoInicialCentavos);
        var detalleAbonos = abonadoEnApp > 0
            ? $"Los abonos ya registrados ({Dinero.Formatear(abonadoEnApp)}) se conservan como gastos en tu historial de movimientos, porque ese dinero sí salió de tu bolsillo."
            : "Los abonos ya registrados se conservan como gastos en tu historial de movimientos, porque ese dinero sí salió de tu bolsillo.";

        var confirmado = await Dialogos.ConfirmarAsync(
            "¿Eliminar deuda?",
            $"Se eliminará \"{deuda.Acreedor}\".\n\n{detalleAbonos}\n\nEsta acción no se puede deshacer.",
            "Eliminar",
            "Cancelar");

        if (!confirmado)
            return;

        await EjecutarAsync(async () =>
        {
            await _db.EliminarDeudaAsync(deuda.Id);
            await RecargarAsync();
        }, "No se pudo eliminar la deuda");
    }

    private async Task RecargarAsync()
    {
        var deudas = await _db.ObtenerDeudasAsync();

        // Conserva los pagarés que ya existían y solo les cambia la deuda: así sus barras
        // se animan desde el valor anterior en lugar de aparecer ya llenas.
        var anteriores = _todas.ToDictionary(p => p.Id);
        _todas = deudas.Select(d =>
        {
            if (anteriores.TryGetValue(d.Id, out var existente))
            {
                existente.Actualizar(d);
                return existente;
            }
            return new PagareViewModel(d);
        }).ToList();

        var pendientes = deudas.Where(d => !d.EstaLiquidada).ToList();
        HayDeudas = deudas.Count > 0;
        ConteoPendientes = pendientes.Count;
        ConteoLiquidadas = deudas.Count - pendientes.Count;
        DeudaPendienteTotal = Dinero.DeCentavos(pendientes.Sum(d => d.PendienteCentavos));

        TextoDeudasActivas = ConteoPendientes switch
        {
            0 => "No tienes deudas activas",
            1 => "en 1 deuda activa",
            var n => $"en {n} deudas activas"
        };

        var vencidas = pendientes.Count(d => d.EstaVencida);
        ContextoEsAlerta = vencidas > 0;
        TextoContexto = (deudas.Count, ConteoPendientes, vencidas) switch
        {
            (0, _, _) => "Lleva el control de lo que debes y de cada abono.",
            (_, 0, _) => "Estás al corriente: liquidaste todas tus deudas.",
            (_, _, 1) => "Tienes 1 deuda vencida. Abona en cuanto puedas.",
            (_, _, > 1) => $"Tienes {vencidas} deudas vencidas. Abona en cuanto puedas.",
            _ => TextoAvance(pendientes)
        };

        _cargado = true;
        AplicarFiltro();
    }

    /// <summary>"Llevas pagado el 47% de tus deudas activas." (truncado, con centavos).</summary>
    private static string TextoAvance(List<Deuda> pendientes)
    {
        var total = pendientes.Sum(d => d.MontoTotalCentavos);
        var pagado = pendientes.Sum(d => d.PagadoCentavos);
        var porcentaje = total <= 0 ? 0 : (int)(pagado * 100 / total);

        return porcentaje == 0
            ? "Registra cada abono y mira cómo baja lo que debes."
            : $"Llevas pagado el {porcentaje}% de tus deudas activas.";
    }

    private void AplicarFiltro()
    {
        // Pendientes: EstaLiquidada == false. Liquidadas: EstaLiquidada == true.
        var visibles = _todas.Where(p => p.EstaLiquidada == MostrandoLiquidadas).ToList();

        // Si son los mismos pagarés en el mismo orden, la lista actual se queda (ya se actualizaron).
        if (!visibles.SequenceEqual(DeudasVisibles))
            DeudasVisibles = visibles;

        MostrarVacio = _cargado && visibles.Count == 0;

        if (MostrandoPendientes && _todas.Count == 0)
        {
            TituloVacio = "Registra tu primera deuda";
            MensajeVacio = "Anota tarjetas, préstamos o compras a plazos. Verás cuánto te falta y cuándo vence cada una.";
            TextoAccionVacio = "Registrar deuda";
        }
        else if (MostrandoPendientes)
        {
            TituloVacio = "Estás al corriente";
            MensajeVacio = "No debes nada por ahora. Revisa las deudas que ya liquidaste, cada una con su sello de pagado.";
            TextoAccionVacio = "Ver liquidadas";
        }
        else
        {
            TituloVacio = "Aquí llegan las deudas pagadas";
            MensajeVacio = "Abona a tus deudas pendientes. Cuando termines una, aparecerá aquí con su sello de pagado.";
            TextoAccionVacio = "Ver pendientes";
        }
    }
}
