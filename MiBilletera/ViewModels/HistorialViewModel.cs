using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Converters;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>Filtro del historial de movimientos.</summary>
public enum FiltroMovimientos
{
    Todos,
    Ingresos,
    Gastos
}

/// <summary>
/// Historial (pestaña Movimientos): lista filtrable de ingresos y gastos, total del filtro y borrado.
/// </summary>
public partial class HistorialViewModel : BaseViewModel
{
    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public HistorialViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Movimientos";
        Filtro = FiltroMovimientos.Todos;
        Movimientos = [];
        TituloTotal = string.Empty;
        TotalTexto = Dinero.Formatear(0m);
        TotalEsPositivo = true;
        DetalleTotal = string.Empty;
        ConteoTexto = string.Empty;
    }

    // ---------- Estado ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FiltroEsTodos), nameof(FiltroEsIngresos), nameof(FiltroEsGastos))]
    [NotifyPropertyChangedFor(nameof(IconoVacio), nameof(TituloVacio), nameof(MensajeVacio))]
    public partial FiltroMovimientos Filtro { get; set; }

    /// <summary>
    /// Se reemplaza completa al recargar (un solo aviso a la lista) y se usa Remove al eliminar
    /// para que la lista no regrese al principio.
    /// </summary>
    [ObservableProperty]
    public partial ObservableCollection<Transaccion> Movimientos { get; set; }

    [ObservableProperty]
    public partial string TituloTotal { get; set; }

    [ObservableProperty]
    public partial string TotalTexto { get; set; }

    /// <summary>true = se muestra en verde; false = en rojo (DataTrigger del estilo TotalMovimientos).</summary>
    [ObservableProperty]
    public partial bool TotalEsPositivo { get; set; }

    [ObservableProperty]
    public partial string DetalleTotal { get; set; }

    [ObservableProperty]
    public partial string ConteoTexto { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarVacio))]
    public partial bool HayMovimientos { get; set; }

    /// <summary>Evita mostrar el estado vacío antes de la primera carga.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarVacio))]
    public partial bool YaCargo { get; set; }

    [ObservableProperty]
    public partial bool EstaRefrescando { get; set; }

    public bool FiltroEsTodos => Filtro == FiltroMovimientos.Todos;

    public bool FiltroEsIngresos => Filtro == FiltroMovimientos.Ingresos;

    public bool FiltroEsGastos => Filtro == FiltroMovimientos.Gastos;

    public bool MostrarVacio => YaCargo && !HayMovimientos;

    // Textos del estado vacío según el filtro
    public string IconoVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos => "💰",
        FiltroMovimientos.Gastos => "🧾",
        _ => "📭"
    };

    public string TituloVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos => "Sin ingresos registrados",
        FiltroMovimientos.Gastos => "Sin gastos registrados",
        _ => "Aún no hay movimientos"
    };

    public string MensajeVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos =>
            "Cuando registres un ingreso (salario, ventas, un regalo…) aparecerá aquí.",
        FiltroMovimientos.Gastos =>
            "Cuando registres un gasto aparecerá aquí. ¡Buen momento para empezar a llevar la cuenta!",
        _ =>
            "Registra tu primer ingreso o gasto. Si ya tienes dinero, empieza con un ingreso de la categoría «Saldo inicial»."
    };

    // ---------- Carga ----------

    /// <summary>La página la llama en OnAppearing para reflejar cambios hechos en otras pantallas.</summary>
    public Task CargarAsync() => EjecutarAsync(CargarMovimientosAsync, "No se pudieron cargar los movimientos");

    private async Task CargarMovimientosAsync()
    {
        FiltroMovimientos filtroCargado;
        List<Transaccion> lista;

        // Si el usuario cambia de filtro mientras se consulta la base, repetimos con el filtro nuevo.
        do
        {
            filtroCargado = Filtro;
            lista = await _db.ObtenerTransaccionesAsync(TipoDelFiltro(filtroCargado));
        }
        while (filtroCargado != Filtro);

        Movimientos = new ObservableCollection<Transaccion>(lista);
        ActualizarTotales();
        YaCargo = true;
    }

    /// <summary>Comando del RefreshView (ver la nota en MainViewModel sobre AllowConcurrentExecutions).</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RefrescarAsync()
    {
        try
        {
            await CargarAsync();
        }
        finally
        {
            EstaRefrescando = false;
        }
    }

    // ---------- Filtros ----------

    [RelayCommand]
    private Task MostrarTodosAsync() => CambiarFiltroAsync(FiltroMovimientos.Todos);

    [RelayCommand]
    private Task MostrarIngresosAsync() => CambiarFiltroAsync(FiltroMovimientos.Ingresos);

    [RelayCommand]
    private Task MostrarGastosAsync() => CambiarFiltroAsync(FiltroMovimientos.Gastos);

    private async Task CambiarFiltroAsync(FiltroMovimientos filtro)
    {
        if (Filtro == filtro && YaCargo)
            return;

        Filtro = filtro;
        await CargarAsync();
    }

    // ---------- Acciones ----------

    /// <summary>Abre el formulario; el tipo inicial sigue al filtro (en "Todos" se propone un gasto).</summary>
    [RelayCommand]
    private Task NuevoMovimientoAsync()
    {
        var tipo = Filtro == FiltroMovimientos.Ingresos ? TipoTransaccion.Ingreso : TipoTransaccion.Gasto;
        return _navegacion.IrAAsync(
            Rutas.NuevoMovimiento,
            new Dictionary<string, object> { [Rutas.Parametros.Tipo] = tipo });
    }

    /// <summary>
    /// Elimina un movimiento después de confirmar. Si era un abono a deuda, avisa que el abono se revierte;
    /// si era un ingreso y el saldo disponible quedará en negativo, lo dice antes de confirmar.
    /// En XAML se usa con CommandParameter="{Binding .}" desde cada fila.
    /// </summary>
    [RelayCommand]
    private async Task EliminarAsync(Transaccion? movimiento)
    {
        if (movimiento is null || EstaOcupado)
            return;

        var monto = Dinero.Formatear(movimiento.Monto);
        var fecha = FechasMovimientos.Corta(movimiento.Fecha);

        string titulo;
        string mensaje;
        if (movimiento.EsAbonoDeuda)
        {
            titulo = "¿Eliminar abono a deuda?";
            mensaje = $"Este gasto de {monto} ({fecha}) es un abono a una deuda.\n\n" +
                      $"Si lo eliminas, el abono se revierte: la deuda vuelve a aumentar {monto} " +
                      "y, si estaba liquidada, vuelve a quedar pendiente.";
        }
        else
        {
            var tipo = movimiento.EsIngreso ? "ingreso" : "gasto";
            titulo = "¿Eliminar movimiento?";
            mensaje = $"Se eliminará el {tipo} de {monto} en «{movimiento.Categoria}» del {fecha}.\n\n";

            // Quitar un ingreso baja el saldo disponible. Si quedará en negativo lo avisamos,
            // igual que al registrar un gasto mayor que el saldo.
            if (movimiento.EsIngreso && await SaldoTrasQuitarIngresoAsync(movimiento.Monto) is { } quedaria && quedaria < 0m)
                mensaje += $"⚠️ Tu saldo disponible quedará en negativo: {Dinero.Formatear(quedaria)}.\n\n";

            mensaje += "Esta acción no se puede deshacer.";
        }

        if (!await Dialogos.ConfirmarAsync(titulo, mensaje, "Eliminar", "Cancelar"))
            return;

        var filtroAntes = Filtro;
        var eliminado = await EjecutarAsync(
            () => _db.EliminarTransaccionAsync(movimiento.Id),
            "No se pudo eliminar");

        // Si todo salió bien y el filtro no cambió, quitamos la fila sin recargar (la lista conserva su posición).
        if (eliminado && filtroAntes == Filtro && Movimientos.Remove(movimiento))
            ActualizarTotales();
        else
            await CargarAsync();
    }

    /// <summary>
    /// Saldo disponible que quedaría al quitar un ingreso de <paramref name="monto"/>.
    /// Si no se puede leer el saldo devuelve null: el aviso es solo una ayuda y no debe impedir eliminar.
    /// </summary>
    private async Task<decimal?> SaldoTrasQuitarIngresoAsync(decimal monto)
    {
        try
        {
            return await _db.ObtenerSaldoDisponibleAsync() - monto;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[MiBilletera] No se pudo leer el saldo disponible: {ex}");
            return null;
        }
    }

    // ---------- Cálculos ----------

    private void ActualizarTotales()
    {
        var ingresos = Movimientos.Where(m => m.EsIngreso).Sum(m => m.Monto);
        var gastos = Movimientos.Where(m => !m.EsIngreso).Sum(m => m.Monto);
        var cantidad = Movimientos.Count;

        HayMovimientos = cantidad > 0;
        ConteoTexto = cantidad == 1 ? "1 movimiento" : $"{cantidad} movimientos";

        switch (Filtro)
        {
            case FiltroMovimientos.Ingresos:
                TituloTotal = "Total de ingresos";
                TotalTexto = "+" + Dinero.Formatear(ingresos);
                TotalEsPositivo = true;
                DetalleTotal = string.Empty;
                break;

            case FiltroMovimientos.Gastos:
                TituloTotal = "Total de gastos";
                TotalTexto = "−" + Dinero.Formatear(gastos);
                TotalEsPositivo = false;
                DetalleTotal = string.Empty;
                break;

            default:
                var neto = ingresos - gastos;
                TituloTotal = "Balance (ingresos − gastos)";
                TotalTexto = (neto < 0m ? "−" : "+") + Dinero.Formatear(Math.Abs(neto));
                TotalEsPositivo = neto >= 0m;
                DetalleTotal = $"Ingresos +{Dinero.Formatear(ingresos)}  ·  Gastos −{Dinero.Formatear(gastos)}";
                break;
        }
    }

    private static TipoTransaccion? TipoDelFiltro(FiltroMovimientos filtro) => filtro switch
    {
        FiltroMovimientos.Ingresos => TipoTransaccion.Ingreso,
        FiltroMovimientos.Gastos => TipoTransaccion.Gasto,
        _ => null
    };
}
