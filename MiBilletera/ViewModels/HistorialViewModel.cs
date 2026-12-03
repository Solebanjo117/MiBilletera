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
/// Historial (pestaña Movimientos): lista filtrable agrupada por día, total del filtro y borrado.
/// </summary>
public partial class HistorialViewModel : BaseViewModel
{
    /// <summary>Opción destructiva de la hoja de acciones de una fila.</summary>
    public const string OpcionEliminar = "Eliminar movimiento";

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public HistorialViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Movimientos";
        Filtro = FiltroMovimientos.Todos;
        Grupos = [];
        TituloTotal = string.Empty;
        TotalTexto = Dinero.Formatear(0m);
        TotalEsPositivo = true;
        ConteoTexto = string.Empty;
    }

    // ---------- Estado ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FiltroEsTodos), nameof(FiltroEsIngresos), nameof(FiltroEsGastos))]
    [NotifyPropertyChangedFor(nameof(IconoVacio), nameof(TituloVacio), nameof(MensajeVacio), nameof(BotonVacio))]
    public partial FiltroMovimientos Filtro { get; set; }

    /// <summary>
    /// Movimientos agrupados por día (más reciente arriba). Se reemplaza completa al recargar
    /// (un solo aviso a la lista); al eliminar se quita solo la fila para que la lista no regrese al principio.
    /// </summary>
    [ObservableProperty]
    public partial ObservableCollection<GrupoMovimientosDia> Grupos { get; set; }

    /// <summary>"Balance", "Total de ingresos" o "Total de gastos".</summary>
    [ObservableProperty]
    public partial string TituloTotal { get; set; }

    [ObservableProperty]
    public partial string TotalTexto { get; set; }

    /// <summary>true = se muestra en verde; false = en rojo (DataTrigger del estilo TotalMovimientos).</summary>
    [ObservableProperty]
    public partial bool TotalEsPositivo { get; set; }

    /// <summary>Línea de contexto del encabezado, por ejemplo "21 movimientos registrados".</summary>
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

    // Estado vacío según el filtro: una invitación a registrar, no un lamento.

    /// <summary>Glifo Phosphor del estado vacío (se muestra con el estilo Icono): hacia dónde va el dinero.</summary>
    public string IconoVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos => Iconos.Entrada,
        FiltroMovimientos.Gastos => Iconos.Salida,
        _ => Iconos.Movimientos
    };

    public string TituloVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos => "Registra tu primer ingreso",
        FiltroMovimientos.Gastos => "Registra tu primer gasto",
        _ => "Registra tu primer movimiento"
    };

    public string MensajeVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos =>
            "Salario, ventas, un regalo: todo lo que entra suma a tu saldo disponible.",
        FiltroMovimientos.Gastos =>
            "Anota cada gasto y sabrás a dónde se va tu dinero.",
        _ =>
            "Anota lo que entra y lo que sale. Si ya tienes dinero, empieza con un ingreso de la categoría «Saldo inicial»."
    };

    public string BotonVacio => Filtro switch
    {
        FiltroMovimientos.Ingresos => "Registrar ingreso",
        FiltroMovimientos.Gastos => "Registrar gasto",
        _ => "Registrar movimiento"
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

        Grupos = AgruparPorDia(lista, DateTime.Today);
        ActualizarTotales();
        YaCargo = true;
    }

    /// <summary>La base ya los entrega del más reciente al más antiguo; se conserva ese orden dentro de cada día.</summary>
    private static ObservableCollection<GrupoMovimientosDia> AgruparPorDia(List<Transaccion> lista, DateTime hoy) =>
        new(lista
            .GroupBy(t => t.Fecha.Date)
            .Select(g => new GrupoMovimientosDia(
                g.Key,
                FechasMovimientos.Dia(g.Key, hoy),
                g.Select((t, i) => new FilaMovimiento(t, t.Nota, mostrarSeparador: i > 0)))));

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
    /// Al tocar una fila se abre una hoja de acciones con "Eliminar movimiento" como opción destructiva.
    /// En XAML se usa con CommandParameter="{Binding .}" desde cada fila.
    /// </summary>
    [RelayCommand]
    private async Task OpcionesAsync(FilaMovimiento? fila)
    {
        if (fila is null || EstaOcupado)
            return;

        var t = fila.Transaccion;
        var titulo = $"{t.Categoria}, {t.MontoConSigno} ({FechasMovimientos.Corta(t.Fecha)})";

        if (await Dialogos.ElegirOpcionAsync(titulo, OpcionEliminar) == OpcionEliminar)
            await EliminarAsync(fila);
    }

    /// <summary>
    /// Elimina un movimiento después de confirmar. Si era un abono a deuda, avisa que el abono se revierte;
    /// si era un ingreso y el saldo disponible quedará en negativo, lo dice antes de confirmar.
    /// </summary>
    private async Task EliminarAsync(FilaMovimiento fila)
    {
        var movimiento = fila.Transaccion;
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
                mensaje += $"Atención: tu saldo disponible quedará en negativo ({Dinero.Formatear(quedaria)}).\n\n";

            mensaje += "Esta acción no se puede deshacer.";
        }

        if (!await Dialogos.ConfirmarAsync(titulo, mensaje, "Eliminar", "Cancelar"))
            return;

        var filtroAntes = Filtro;
        var eliminado = await EjecutarAsync(
            () => _db.EliminarTransaccionAsync(movimiento.Id),
            "No se pudo eliminar");

        // Si todo salió bien y el filtro no cambió, quitamos la fila sin recargar (la lista conserva su posición).
        if (eliminado && filtroAntes == Filtro && QuitarFila(fila))
            ActualizarTotales();
        else
            await CargarAsync();
    }

    /// <summary>Quita la fila de su día; si el día queda vacío, quita también el día.</summary>
    private bool QuitarFila(FilaMovimiento fila)
    {
        var grupo = Grupos.FirstOrDefault(g => g.Contains(fila));
        if (grupo is null || !grupo.Remove(fila))
            return false;

        if (grupo.Count == 0)
            Grupos.Remove(grupo);
        else
            grupo[0].MostrarSeparador = false; // la nueva primera fila del día no lleva línea arriba

        return true;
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
        var movimientos = Grupos.SelectMany(g => g).Select(f => f.Transaccion).ToList();
        var ingresos = movimientos.Where(m => m.EsIngreso).Sum(m => m.Monto);
        var gastos = movimientos.Where(m => !m.EsIngreso).Sum(m => m.Monto);
        var cantidad = movimientos.Count;

        HayMovimientos = cantidad > 0;

        switch (Filtro)
        {
            case FiltroMovimientos.Ingresos:
                ConteoTexto = cantidad == 1 ? "1 ingreso registrado" : $"{cantidad} ingresos registrados";
                TituloTotal = "Total de ingresos";
                TotalTexto = "+" + Dinero.Formatear(ingresos);
                TotalEsPositivo = true;
                break;

            case FiltroMovimientos.Gastos:
                ConteoTexto = cantidad == 1 ? "1 gasto registrado" : $"{cantidad} gastos registrados";
                TituloTotal = "Total de gastos";
                TotalTexto = "−" + Dinero.Formatear(gastos);
                TotalEsPositivo = false;
                break;

            default:
                var neto = ingresos - gastos;
                ConteoTexto = cantidad == 1 ? "1 movimiento registrado" : $"{cantidad} movimientos registrados";
                TituloTotal = "Balance de ingresos y gastos";
                TotalTexto = (neto < 0m ? "−" : "+") + Dinero.Formatear(Math.Abs(neto));
                TotalEsPositivo = neto >= 0m;
                break;
        }

        if (cantidad == 0)
            ConteoTexto = "Lo que entra y lo que sale, día por día";
    }

    private static TipoTransaccion? TipoDelFiltro(FiltroMovimientos filtro) => filtro switch
    {
        FiltroMovimientos.Ingresos => TipoTransaccion.Ingreso,
        FiltroMovimientos.Gastos => TipoTransaccion.Gasto,
        _ => null
    };
}
