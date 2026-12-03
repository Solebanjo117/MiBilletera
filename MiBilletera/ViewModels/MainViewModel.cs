using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Converters;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Dashboard (pestaña Inicio): saldo disponible, resumen del mes, accesos rápidos y últimos movimientos.
/// </summary>
public partial class MainViewModel : BaseViewModel
{
    private const int CantidadUltimos = 5;

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public MainViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Inicio";
        Resumen = ResumenFinanciero.Vacio;
        UltimosMovimientos = [];
        Saludo = CrearSaludo(DateTime.Now);
        MesActual = FechasMovimientos.MesYAnio(DateTime.Today);
    }

    // ---------- Estado que muestra la página ----------

    /// <summary>Totales calculados por la base de datos. Al reemplazarlo se avisan también sus textos derivados.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaldoNegativo), nameof(TextoSaldoNegativo), nameof(TextoApartados), nameof(TextoDeudas))]
    public partial ResumenFinanciero Resumen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMovimientos), nameof(MostrarVacio))]
    public partial List<Transaccion> UltimosMovimientos { get; set; }

    /// <summary>Evita mostrar el estado vacío antes de la primera carga.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarVacio))]
    public partial bool YaCargo { get; set; }

    [ObservableProperty]
    public partial string Saludo { get; set; }

    /// <summary>Mes actual en español, por ejemplo "Diciembre 2026".</summary>
    [ObservableProperty]
    public partial string MesActual { get; set; }

    /// <summary>Enlazado a RefreshView.IsRefreshing (el control lo pone en true al jalar hacia abajo).</summary>
    [ObservableProperty]
    public partial bool EstaRefrescando { get; set; }

    public bool SaldoNegativo => Resumen.SaldoDisponible < 0m;

    /// <summary>
    /// Explica el saldo negativo. Saldo = ingresos − gastos − apartados, así que puede quedar en negativo
    /// por el dinero apartado aunque los gastos no superen a los ingresos.
    /// </summary>
    public string TextoSaldoNegativo => Resumen.TotalEnApartados > 0m
        ? "Tus gastos y lo que tienes en apartados superan tus ingresos registrados. " +
          "Registra los ingresos que falten o retira dinero de un apartado."
        : "Tus gastos superan tus ingresos registrados. " +
          "Registra los ingresos que falten, por ejemplo tu «Saldo inicial».";

    public string TextoApartados => $"En apartados: {Dinero.Formatear(Resumen.TotalEnApartados)}";

    public string TextoDeudas => Resumen.DeudasActivas switch
    {
        0 => "No tienes deudas activas",
        1 => "1 deuda activa",
        var n => $"{n} deudas activas"
    };

    public bool HayMovimientos => UltimosMovimientos.Count > 0;

    public bool MostrarVacio => YaCargo && !HayMovimientos;

    // ---------- Carga de datos ----------

    /// <summary>La página la llama en OnAppearing para reflejar cambios hechos en otras pantallas.</summary>
    public Task CargarAsync() => EjecutarAsync(async () =>
    {
        // Se recalculan por si la app quedó abierta de un día (o mes) para otro.
        Saludo = CrearSaludo(DateTime.Now);
        MesActual = FechasMovimientos.MesYAnio(DateTime.Today);

        Resumen = await _db.ObtenerResumenAsync();
        UltimosMovimientos = await _db.ObtenerTransaccionesAsync(limite: CantidadUltimos);
        YaCargo = true;
    }, "No se pudo cargar el resumen");

    /// <summary>
    /// Comando del RefreshView. AllowConcurrentExecutions evita que el comando se deshabilite mientras corre
    /// (un RefreshView deshabilitado también deshabilita su contenido); EjecutarAsync ya evita cargas dobles.
    /// </summary>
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

    // ---------- Navegación ----------

    [RelayCommand]
    private Task NuevoIngresoAsync() => AbrirFormularioAsync(TipoTransaccion.Ingreso);

    [RelayCommand]
    private Task NuevoGastoAsync() => AbrirFormularioAsync(TipoTransaccion.Gasto);

    /// <summary>Desde el estado vacío: abre un ingreso con la categoría "Saldo inicial" ya elegida.</summary>
    [RelayCommand]
    private Task RegistrarSaldoInicialAsync() =>
        AbrirFormularioAsync(TipoTransaccion.Ingreso, Categorias.SaldoInicial);

    [RelayCommand]
    private Task VerTodoAsync() => _navegacion.IrAPestanaAsync(Rutas.Movimientos);

    [RelayCommand]
    private Task VerDeudasAsync() => _navegacion.IrAPestanaAsync(Rutas.Deudas);

    private Task AbrirFormularioAsync(TipoTransaccion tipo, string? categoria = null)
    {
        var parametros = new Dictionary<string, object> { [Rutas.Parametros.Tipo] = tipo };
        if (categoria is not null)
            parametros[NuevoMovimientoViewModel.ParametroCategoria] = categoria;

        return _navegacion.IrAAsync(Rutas.NuevoMovimiento, parametros);
    }

    private static string CrearSaludo(DateTime ahora) => ahora.Hour switch
    {
        >= 5 and < 12 => "¡Buenos días! 👋",
        >= 12 and < 19 => "¡Buenas tardes! 👋",
        _ => "¡Buenas noches! 👋"
    };
}
