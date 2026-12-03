using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Pestaña "Deudas": resumen de lo que debes, filtro Pendientes / Liquidadas
/// y acciones para crear, abonar y eliminar deudas.
/// </summary>
public partial class DeudasViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    // Todas las deudas leídas de la base; el filtro decide cuáles se muestran.
    private List<Deuda> _todas = [];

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
        TextoPagadoActivas = string.Empty;
        IconoVacio = string.Empty;
        TituloVacio = string.Empty;
        MensajeVacio = string.Empty;

        // Al final: dispara OnMostrandoPendientesChanged, que aplica el filtro.
        MostrandoPendientes = true;
    }

    // ---------- Lista y resumen ----------

    /// <summary>Deudas del filtro actual (ObtenerDeudasAsync ya las entrega ordenadas).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<Deuda> DeudasVisibles { get; set; }

    [ObservableProperty]
    public partial decimal DeudaPendienteTotal { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinDeudasPendientes))]
    public partial int ConteoPendientes { get; set; }

    [ObservableProperty]
    public partial int ConteoLiquidadas { get; set; }

    /// <summary>"2 deudas activas", "1 deuda activa"...</summary>
    [ObservableProperty]
    public partial string TextoDeudasActivas { get; set; }

    /// <summary>"Llevas pagado $X de $Y" de las deudas pendientes; vacío si no hay.</summary>
    [ObservableProperty]
    public partial string TextoPagadoActivas { get; set; }

    public bool SinDeudasPendientes => ConteoPendientes == 0;

    // ---------- Filtro ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrandoLiquidadas))]
    public partial bool MostrandoPendientes { get; set; }

    public bool MostrandoLiquidadas => !MostrandoPendientes;

    // El toolkit genera este método parcial y lo llama cada vez que cambia MostrandoPendientes.
    partial void OnMostrandoPendientesChanged(bool value) => AplicarFiltro();

    // ---------- Estado vacío (un texto distinto para cada filtro) ----------

    [ObservableProperty]
    public partial bool MostrarVacio { get; set; }

    [ObservableProperty]
    public partial string IconoVacio { get; set; }

    [ObservableProperty]
    public partial string TituloVacio { get; set; }

    [ObservableProperty]
    public partial string MensajeVacio { get; set; }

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

    /// <summary>Abre el formulario de abono pasando el Id de la deuda como parámetro de navegación.</summary>
    [RelayCommand]
    private Task AbonarAsync(Deuda? deuda)
    {
        if (deuda is null)
            return Task.CompletedTask;

        return _navegacion.IrAAsync(Rutas.AbonoDeuda, new Dictionary<string, object>
        {
            [Rutas.Parametros.Id] = deuda.Id
        });
    }

    [RelayCommand]
    private async Task EliminarAsync(Deuda? deuda)
    {
        if (deuda is null)
            return;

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

    // ---------- Lógica interna ----------

    private async Task RecargarAsync()
    {
        _todas = await _db.ObtenerDeudasAsync();

        var pendientes = _todas.Where(d => !d.EstaLiquidada).ToList();
        ConteoPendientes = pendientes.Count;
        ConteoLiquidadas = _todas.Count - pendientes.Count;
        DeudaPendienteTotal = Dinero.DeCentavos(pendientes.Sum(d => d.PendienteCentavos));

        TextoDeudasActivas = ConteoPendientes switch
        {
            0 when _todas.Count == 0 => "No tienes deudas registradas",
            0 => "¡No tienes deudas activas!",
            1 => "1 deuda activa",
            var n => $"{n} deudas activas"
        };

        TextoPagadoActivas = ConteoPendientes == 0
            ? string.Empty
            : $"Llevas pagado {Dinero.Formatear(pendientes.Sum(d => d.PagadoCentavos))} de {Dinero.Formatear(pendientes.Sum(d => d.MontoTotalCentavos))}";

        _cargado = true;
        AplicarFiltro();
    }

    private void AplicarFiltro()
    {
        // Pendientes: EstaLiquidada == false. Liquidadas: EstaLiquidada == true.
        DeudasVisibles = _todas.Where(d => d.EstaLiquidada == MostrandoLiquidadas).ToList();
        MostrarVacio = _cargado && DeudasVisibles.Count == 0;

        if (MostrandoPendientes && _todas.Count == 0)
        {
            IconoVacio = "💳";
            TituloVacio = "Aún no registras deudas";
            MensajeVacio = "Agrega tus tarjetas, préstamos o pagos pendientes con «+ Nueva deuda» y lleva el control de cada abono.";
        }
        else if (MostrandoPendientes)
        {
            IconoVacio = "🎉";
            TituloVacio = "¡Estás al corriente!";
            MensajeVacio = "No tienes deudas pendientes. Todas las que registraste ya están liquidadas.";
        }
        else
        {
            IconoVacio = "🏁";
            TituloVacio = "Todavía no liquidas ninguna deuda";
            MensajeVacio = "Cuando termines de pagar una deuda aparecerá aquí. ¡Cada abono cuenta!";
        }
    }
}
