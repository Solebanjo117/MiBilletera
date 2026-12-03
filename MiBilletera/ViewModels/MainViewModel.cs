using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Converters;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Pestaña Inicio: el billete con el saldo disponible, el resumen del mes, la deuda pendiente,
/// los accesos rápidos y los últimos movimientos.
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
        ContextoEncabezado = CrearContexto(DateTime.Today);
    }

    // ---------- Estado que muestra la página ----------

    /// <summary>Totales calculados por la base de datos. Al reemplazarlo se avisan también sus textos derivados.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaldoTexto), nameof(TamanoSaldo), nameof(SaldoNegativo), nameof(TextoSaldoNegativo), nameof(ApartadosTexto))]
    [NotifyPropertyChangedFor(nameof(ProporcionGastada), nameof(GastoSuperaIngresos), nameof(MostrarExceso), nameof(TextoProporcion), nameof(ExcesoGastoTexto))]
    [NotifyPropertyChangedFor(nameof(TieneDeudas), nameof(TextoDeudas), nameof(DescripcionDeudas))]
    public partial ResumenFinanciero Resumen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayMovimientos), nameof(MostrarVacio))]
    public partial List<FilaMovimiento> UltimosMovimientos { get; set; }

    /// <summary>Evita mostrar el estado vacío antes de la primera carga.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarVacio))]
    public partial bool YaCargo { get; set; }

    /// <summary>"Buenos días", "Buenas tardes" o "Buenas noches".</summary>
    [ObservableProperty]
    public partial string Saludo { get; set; }

    /// <summary>Mes actual, por ejemplo "Diciembre 2026" (esquina del billete).</summary>
    [ObservableProperty]
    public partial string MesActual { get; set; }

    /// <summary>Línea bajo el saludo, por ejemplo "Así va tu dinero en diciembre".</summary>
    [ObservableProperty]
    public partial string ContextoEncabezado { get; set; }

    /// <summary>Enlazado a RefreshView.IsRefreshing (el control lo pone en true al jalar hacia abajo).</summary>
    [ObservableProperty]
    public partial bool EstaRefrescando { get; set; }

    // ---------- El billete ----------

    /// <summary>Saldo con signo tipográfico, por ejemplo "$5,206.50" o "−$350.00".</summary>
    public string SaldoTexto => FormatearConSigno(Resumen.SaldoDisponible);

    /// <summary>
    /// Los saldos largos bajan de tamaño (escala 46, 34, 30) para no cortarse en un teléfono de ~400 px:
    /// "−$123,456.78" ya no cabe a 46 dentro del billete.
    /// </summary>
    public double TamanoSaldo => SaldoTexto.Length switch
    {
        <= 11 => 46,
        <= 14 => 34,
        _ => 30
    };

    public bool SaldoNegativo => Resumen.SaldoDisponible < 0m;

    /// <summary>
    /// Una línea que explica el saldo negativo. Saldo = ingresos − gastos − apartados, así que puede quedar
    /// en negativo por el dinero apartado aunque los gastos no superen a los ingresos.
    /// </summary>
    public string TextoSaldoNegativo => Resumen.TotalEnApartados > 0m
        ? "Tus gastos y apartados superan tus ingresos registrados."
        : "Tus gastos superan tus ingresos registrados.";

    public string ApartadosTexto => Dinero.Formatear(Resumen.TotalEnApartados);

    // ---------- Este mes ----------

    /// <summary>Qué parte de los ingresos del mes ya se gastó (0 a 1) para la barra delgada.</summary>
    public double ProporcionGastada
    {
        get
        {
            var (ingresos, gastos) = (Resumen.IngresosMes, Resumen.GastosMes);
            if (ingresos <= 0m)
                return gastos > 0m ? 1d : 0d;

            return (double)Math.Clamp(gastos / ingresos, 0m, 1m);
        }
    }

    public bool GastoSuperaIngresos => Resumen.GastosMes > Resumen.IngresosMes;

    /// <summary>Con ingresos en el mes, el exceso se dice con su monto ("Gastaste $X más…").</summary>
    public bool MostrarExceso => GastoSuperaIngresos && Resumen.IngresosMes > 0m;

    /// <summary>Por ejemplo "Has gastado el 70 % de lo que entró este mes".</summary>
    public string TextoProporcion
    {
        get
        {
            var (ingresos, gastos) = (Resumen.IngresosMes, Resumen.GastosMes);
            if (ingresos <= 0m && gastos <= 0m)
                return "Aún no registras movimientos este mes.";
            if (ingresos <= 0m)
                return "Este mes llevas gastos, pero ningún ingreso registrado.";

            // Se trunca: solo al gastar todo lo que entró se llega a 100 %.
            var porcentaje = (int)(gastos * 100m / ingresos);
            return $"Has gastado el {porcentaje} % de lo que entró este mes.";
        }
    }

    /// <summary>Cuánto superan los gastos a los ingresos del mes (solo se muestra si GastoSuperaIngresos).</summary>
    public string ExcesoGastoTexto => Dinero.Formatear(Math.Max(0m, Resumen.GastosMes - Resumen.IngresosMes));

    // ---------- Deuda pendiente ----------

    public bool TieneDeudas => Resumen.DeudasActivas > 0;

    /// <summary>Talón de la franja: "1 activa" o "3 activas".</summary>
    public string TextoDeudas => Resumen.DeudasActivas == 1
        ? "1 activa"
        : $"{Resumen.DeudasActivas.ToString(Dinero.Cultura)} activas";

    /// <summary>Lo que anuncia el lector de pantalla, por ejemplo "Deuda pendiente: $3,000.00 en 2 deudas activas".</summary>
    public string DescripcionDeudas
    {
        get
        {
            var deudas = Resumen.DeudasActivas == 1 ? "1 deuda activa" : $"{Resumen.DeudasActivas} deudas activas";
            return $"Deuda pendiente: {Dinero.Formatear(Resumen.DeudaPendiente)} en {deudas}";
        }
    }

    // ---------- Últimos movimientos ----------

    public bool HayMovimientos => UltimosMovimientos.Count > 0;

    public bool MostrarVacio => YaCargo && !HayMovimientos;

    // ---------- Carga de datos ----------

    /// <summary>La página la llama en OnAppearing para reflejar cambios hechos en otras pantallas.</summary>
    public Task CargarAsync() => EjecutarAsync(async () =>
    {
        // Se recalculan por si la app quedó abierta de un día (o mes) para otro.
        var ahora = DateTime.Now;
        Saludo = CrearSaludo(ahora);
        MesActual = FechasMovimientos.MesYAnio(ahora);
        ContextoEncabezado = CrearContexto(ahora);

        Resumen = await _db.ObtenerResumenAsync();

        var ultimos = await _db.ObtenerTransaccionesAsync(limite: CantidadUltimos);
        UltimosMovimientos = ultimos
            .Select((t, i) => new FilaMovimiento(
                t,
                // La nota si la hay; si no, cuándo fue ("Hoy", "Ayer", "30 nov").
                t.TieneNota ? t.Nota : FechasMovimientos.Relativa(t.Fecha, ahora),
                mostrarSeparador: i > 0))
            .ToList();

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

    // ---------- Textos ----------

    private static string CrearSaludo(DateTime ahora) => ahora.Hour switch
    {
        >= 5 and < 12 => "Buenos días",
        >= 12 and < 19 => "Buenas tardes",
        _ => "Buenas noches"
    };

    private static string CrearContexto(DateTime hoy) => $"Así va tu dinero en {FechasMovimientos.Mes(hoy)}";

    /// <summary>Usa el signo menos tipográfico (−), igual que las filas de movimientos.</summary>
    private static string FormatearConSigno(decimal monto) =>
        monto < 0m ? "−" + Dinero.Formatear(-monto) : Dinero.Formatear(monto);
}
