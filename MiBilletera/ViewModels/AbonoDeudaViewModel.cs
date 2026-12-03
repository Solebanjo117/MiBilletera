using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Converters;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Formulario para abonar a una deuda. Recibe el Id de la deuda como parámetro de navegación
/// (<see cref="Rutas.Parametros.Id"/>) gracias a <see cref="IQueryAttributable"/>.
/// Cada abono se registra como un gasto en el historial.
/// </summary>
public partial class AbonoDeudaViewModel : BaseViewModel, IQueryAttributable
{
    /// <summary>Largo máximo de la nota.</summary>
    public const int LargoMaximoNota = 250;

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public AbonoDeudaViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Abonar a deuda";
        Acreedor = string.Empty;
        Monto = string.Empty;
        Nota = string.Empty;
        PlaceholderNota = "Nota (opcional)";
        TextoPorcentajePagado = string.Empty;
        TextoPagarTodo = "Pagar todo";
        DiaLimite = string.Empty;
        MesLimite = string.Empty;
        VistaPreviaTexto = string.Empty;
        VistaPreviaMonto = string.Empty;
        Fecha = DateTime.Today;           // por defecto: hoy
        FechaMaxima = DateTime.Today;     // no se permiten abonos con fecha futura
    }

    /// <summary>Id de la deuda que se va a abonar.</summary>
    public int DeudaId { get; private set; }

    /// <summary>Fecha máxima del DatePicker (hoy).</summary>
    public DateTime? FechaMaxima { get; }

    // ---------- Datos de la deuda (solo lectura en pantalla) ----------

    /// <summary>true cuando la deuda ya se cargó; mientras tanto el formulario está oculto.</summary>
    [ObservableProperty]
    public partial bool HayDeuda { get; set; }

    [ObservableProperty]
    public partial string Acreedor { get; set; }

    [ObservableProperty]
    public partial decimal MontoTotal { get; set; }

    [ObservableProperty]
    public partial decimal Pagado { get; set; }

    [ObservableProperty]
    public partial decimal Pendiente { get; set; }

    [ObservableProperty]
    public partial double Progreso { get; set; }

    /// <summary>
    /// Progreso que tendría la deuda con el monto escrito. En el pagaré de arriba se dibuja detrás
    /// de la barra actual, en carmín translúcido, y se desliza mientras el usuario escribe.
    /// </summary>
    [ObservableProperty]
    public partial double ProgresoProyectado { get; set; }

    /// <summary>"87% pagado". Se trunca (no redondea) para que solo una deuda liquidada diga 100 %.</summary>
    [ObservableProperty]
    public partial string TextoPorcentajePagado { get; set; }

    // Talón del pagaré: día y mes de la fecha límite.

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinFechaLimite))]
    public partial bool TieneFechaLimite { get; set; }

    public bool SinFechaLimite => !TieneFechaLimite;

    [ObservableProperty]
    public partial string DiaLimite { get; set; }

    [ObservableProperty]
    public partial string MesLimite { get; set; }

    [ObservableProperty]
    public partial bool EsVencida { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaldoNegativo))]
    public partial decimal SaldoDisponible { get; set; }

    /// <summary>El saldo disponible ya es negativo: se pinta en rojo.</summary>
    public bool SaldoNegativo => SaldoDisponible < 0m;

    /// <summary>"Pagar todo ($1,234.50)".</summary>
    [ObservableProperty]
    public partial string TextoPagarTodo { get; set; }

    // ---------- Campos del formulario ----------

    [ObservableProperty]
    public partial string Monto { get; set; }

    // En .NET 10 DatePicker.Date es DateTime?, por eso la propiedad es anulable.
    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    [ObservableProperty]
    public partial string Nota { get; set; }

    /// <summary>"Abono a {acreedor}": es la nota que se guarda si el usuario no escribe otra.</summary>
    [ObservableProperty]
    public partial string PlaceholderNota { get; set; }

    // ---------- Vista previa: cómo queda la deuda con el monto escrito ----------
    // El texto y el monto van por separado para mostrar el monto en Young Serif.

    [ObservableProperty]
    public partial bool HayVistaPrevia { get; set; }

    [ObservableProperty]
    public partial string VistaPreviaTexto { get; set; }

    /// <summary>Monto formateado; vacío cuando el aviso no lleva monto.</summary>
    [ObservableProperty]
    public partial string VistaPreviaMonto { get; set; }

    /// <summary>El abono supera lo pendiente: el aviso se pinta en rojo.</summary>
    [ObservableProperty]
    public partial bool VistaPreviaEsAlerta { get; set; }

    /// <summary>El abono liquida la deuda: el aviso se pinta en verde.</summary>
    [ObservableProperty]
    public partial bool VistaPreviaLiquida { get; set; }

    partial void OnMontoChanged(string value) => ActualizarVistaPrevia();

    /// <summary>Shell llama a este método con los parámetros de navegación antes de mostrar la página.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Rutas.Parametros.Id, out var valor))
        {
            DeudaId = valor switch
            {
                int id => id,
                string texto when int.TryParse(texto, out var id) => id,
                _ => 0
            };
        }
    }

    // ---------- Comandos ----------

    /// <summary>Lee la deuda y el saldo disponible. La página lo llama en OnAppearing.</summary>
    [RelayCommand]
    private async Task CargarAsync()
    {
        if (EstaOcupado)
            return;

        Deuda? deuda = null;
        var cargo = await EjecutarAsync(async () =>
        {
            deuda = await _db.ObtenerDeudaAsync(DeudaId);
            SaldoDisponible = await _db.ObtenerSaldoDisponibleAsync();
        }, "No se pudo cargar la deuda");

        if (!cargo)
        {
            await _navegacion.VolverAsync();
            return;
        }

        if (deuda is null)
        {
            await Dialogos.MostrarAlertaAsync("Deuda no encontrada", "Esta deuda ya no existe. Es posible que la hayas eliminado.");
            await _navegacion.VolverAsync();
            return;
        }

        if (deuda.EstaLiquidada)
        {
            await Dialogos.MostrarAlertaAsync("Deuda liquidada", $"La deuda \"{deuda.Acreedor}\" ya está pagada por completo. ¡Bien hecho!");
            await _navegacion.VolverAsync();
            return;
        }

        MostrarDeuda(deuda);
    }

    /// <summary>Llena el monto con todo lo pendiente.</summary>
    [RelayCommand]
    private void PagarTodo() =>
        Monto = Pendiente.ToString("0.00", CultureInfo.InvariantCulture);

    [RelayCommand]
    private async Task GuardarAsync()
    {
        await EjecutarAsync(async () =>
        {
            if (!Dinero.TryParse(Monto, out var monto) || monto <= 0m)
                throw new ReglaNegocioException("Escribe cuánto vas a abonar (un monto mayor que cero).");

            var fecha = (Fecha ?? DateTime.Today).Date;
            if (fecha > DateTime.Today)
                throw new ReglaNegocioException("La fecha del abono no puede ser posterior a hoy.");

            // Volvemos a leer la deuda por si cambió desde que se abrió la pantalla.
            var deuda = await _db.ObtenerDeudaAsync(DeudaId)
                ?? throw new ReglaNegocioException("Esta deuda ya no existe.");
            if (deuda.EstaLiquidada)
                throw new ReglaNegocioException($"La deuda \"{deuda.Acreedor}\" ya está liquidada.");
            MostrarDeuda(deuda);

            // Aviso temprano para no pedir confirmación de saldo por un abono que de todos modos sería rechazado.
            // (El servicio vuelve a validar que el abono no supere lo pendiente.)
            if (Dinero.ACentavos(monto) > deuda.PendienteCentavos)
                throw new ReglaNegocioException(
                    $"El abono no puede ser mayor que lo pendiente ({Dinero.Formatear(deuda.Pendiente)}). Usa «Pagar todo» para liquidarla.");

            var saldo = await _db.ObtenerSaldoDisponibleAsync();
            SaldoDisponible = saldo;
            if (monto > saldo)
            {
                var continuar = await Dialogos.ConfirmarAsync(
                    "Saldo insuficiente",
                    $"Tu saldo disponible es {Dinero.Formatear(saldo)}. Si abonas {Dinero.Formatear(monto)}, " +
                    $"tu saldo quedará en {Dinero.Formatear(saldo - monto)}.\n\n¿Quieres abonar de todos modos?",
                    "Abonar",
                    "Cancelar");

                if (!continuar)
                    return;
            }

            await _db.AbonarDeudaAsync(DeudaId, monto, fecha, Nota);

            var actualizada = await _db.ObtenerDeudaAsync(DeudaId);
            if (actualizada?.EstaLiquidada == true)
            {
                await Dialogos.MostrarAlertaAsync(
                    "¡Deuda liquidada!",
                    $"Terminaste de pagar \"{actualizada.Acreedor}\". Ya tiene su sello de pagado: una deuda menos.",
                    "Listo");
            }

            await _navegacion.VolverAsync();
        }, "No se pudo registrar el abono");
    }

    [RelayCommand]
    private Task CancelarAsync() => _navegacion.VolverAsync();

    // ---------- Lógica interna ----------

    private void MostrarDeuda(Deuda deuda)
    {
        Acreedor = deuda.Acreedor;
        MontoTotal = deuda.MontoTotal;
        Pagado = deuda.Pagado;
        Pendiente = deuda.Pendiente;
        Progreso = deuda.Progreso;
        // Mismo cálculo que la lista de deudas (con centavos y truncado).
        TextoPorcentajePagado = DeudaPorcentajePagadoConverter.Texto(deuda);
        PlaceholderNota = $"Abono a {deuda.Acreedor}";
        TextoPagarTodo = $"Pagar todo ({Dinero.Formatear(deuda.Pendiente)})";

        // Talón del pagaré
        TieneFechaLimite = deuda.FechaLimite is not null;
        DiaLimite = deuda.FechaLimite?.Day.ToString(Dinero.Cultura) ?? string.Empty;
        MesLimite = deuda.FechaLimite is { } limite ? PagareFormato.MesDelTalon(limite) : string.Empty;
        EsVencida = deuda.EstaVencida;

        HayDeuda = true;
        ActualizarVistaPrevia();
    }

    private void ActualizarVistaPrevia()
    {
        if (!HayDeuda || !Dinero.TryParse(Monto, out var monto) || monto <= 0m)
        {
            ProgresoProyectado = Progreso;
            MostrarVistaPrevia(null);
            return;
        }

        // Con centavos para que la proyección coincida con lo que guardará el servicio.
        var totalCentavos = Dinero.ACentavos(MontoTotal);
        var proyectado = totalCentavos <= 0
            ? 0d
            : Math.Clamp((double)(Dinero.ACentavos(Pagado) + Dinero.ACentavos(monto)) / totalCentavos, 0d, 1d);
        ProgresoProyectado = proyectado;

        if (monto > Pendiente)
            MostrarVistaPrevia("El abono supera lo pendiente. Usa «Pagar todo» para liquidarla.", alerta: true);
        else if (monto == Pendiente)
            MostrarVistaPrevia("Con este abono liquidas la deuda.", liquida: true);
        else
            MostrarVistaPrevia("Quedarán pendientes ", Dinero.Formatear(Pendiente - monto));
    }

    /// <summary>Muestra (o con texto null, oculta) la vista previa.</summary>
    private void MostrarVistaPrevia(string? texto, string monto = "", bool alerta = false, bool liquida = false)
    {
        VistaPreviaTexto = texto ?? string.Empty;
        VistaPreviaMonto = monto;
        VistaPreviaEsAlerta = alerta;
        VistaPreviaLiquida = liquida;
        HayVistaPrevia = texto is not null;
    }
}
