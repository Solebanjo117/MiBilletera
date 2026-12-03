using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Formulario para registrar una deuda nueva. Lo "pagado hasta ahora" es histórico:
/// no se registra como gasto.
/// </summary>
public partial class NuevaDeudaViewModel : BaseViewModel
{
    /// <summary>Largo máximo del acreedor (igual que la columna de la tabla Deudas).</summary>
    public const int LargoMaximoAcreedor = 80;

    /// <summary>Largo máximo de la nota.</summary>
    public const int LargoMaximoNota = 250;

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public NuevaDeudaViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        Titulo = "Nueva deuda";
        Acreedor = string.Empty;
        MontoTotal = string.Empty;
        PagadoHastaAhora = string.Empty;
        Nota = string.Empty;
        VistaPreviaTexto = string.Empty;
        VistaPreviaMonto = string.Empty;
        TieneFechaLimite = false;
        FechaLimite = DateTime.Today.AddMonths(1); // por defecto: dentro de un mes
    }

    [ObservableProperty]
    public partial string Acreedor { get; set; }

    /// <summary>Texto que escribe el usuario; se convierte con Dinero.TryParse al guardar.</summary>
    [ObservableProperty]
    public partial string MontoTotal { get; set; }

    /// <summary>Opcional: vacío equivale a $0.</summary>
    [ObservableProperty]
    public partial string PagadoHastaAhora { get; set; }

    [ObservableProperty]
    public partial bool TieneFechaLimite { get; set; }

    // En .NET 10 DatePicker.Date es DateTime?, por eso la propiedad es anulable.
    [ObservableProperty]
    public partial DateTime? FechaLimite { get; set; }

    [ObservableProperty]
    public partial string Nota { get; set; }

    // ---------- Vista previa en vivo ("Quedarán pendientes $X") ----------
    // El texto y el monto van por separado para mostrar el monto en Young Serif.

    [ObservableProperty]
    public partial bool HayVistaPrevia { get; set; }

    [ObservableProperty]
    public partial string VistaPreviaTexto { get; set; }

    /// <summary>Monto formateado; vacío cuando el aviso no lleva monto.</summary>
    [ObservableProperty]
    public partial string VistaPreviaMonto { get; set; }

    /// <summary>Lo pagado supera el total: el aviso se pinta en rojo.</summary>
    [ObservableProperty]
    public partial bool VistaPreviaEsAlerta { get; set; }

    /// <summary>Lo pagado es igual al total: se guardará liquidada (aviso en verde).</summary>
    [ObservableProperty]
    public partial bool VistaPreviaEsLiquidada { get; set; }

    // Métodos parciales generados por el toolkit: se llaman cuando cambia cada monto.
    partial void OnMontoTotalChanged(string value) => ActualizarVistaPrevia();

    partial void OnPagadoHastaAhoraChanged(string value) => ActualizarVistaPrevia();

    [RelayCommand]
    private async Task GuardarAsync()
    {
        await EjecutarAsync(async () =>
        {
            var acreedor = Acreedor.Trim();
            if (acreedor.Length == 0)
                throw new ReglaNegocioException("Escribe a quién le debes o el concepto de la deuda.");

            if (acreedor.Length > LargoMaximoAcreedor)
                throw new ReglaNegocioException($"El acreedor o concepto no puede tener más de {LargoMaximoAcreedor} caracteres.");

            if (!Dinero.TryParse(MontoTotal, out var total) || total <= 0m)
                throw new ReglaNegocioException("Escribe un monto total válido, mayor que cero.");

            var pagado = 0m;
            if (!string.IsNullOrWhiteSpace(PagadoHastaAhora) && !Dinero.TryParse(PagadoHastaAhora, out pagado))
                throw new ReglaNegocioException("Lo pagado hasta ahora debe ser un monto entre $0 y el monto total. Si no has pagado nada, déjalo vacío.");

            if (pagado > total)
                throw new ReglaNegocioException(
                    $"Lo pagado hasta ahora ({Dinero.Formatear(pagado)}) no puede ser mayor que el monto total ({Dinero.Formatear(total)}).");

            if (pagado == total)
            {
                var continuar = await Dialogos.ConfirmarAsync(
                    "Deuda ya pagada",
                    "Lo pagado es igual al monto total, así que la deuda se guardará como liquidada. ¿Quieres continuar?",
                    "Guardar",
                    "Revisar");

                if (!continuar)
                    return;
            }

            DateTime? fechaLimite = TieneFechaLimite ? (FechaLimite ?? DateTime.Today).Date : null;

            await _db.CrearDeudaAsync(acreedor, total, pagado, fechaLimite, Nota);
            await _navegacion.VolverAsync();
        }, "Revisa los datos");
    }

    [RelayCommand]
    private Task CancelarAsync() => _navegacion.VolverAsync();

    private void ActualizarVistaPrevia()
    {
        if (!Dinero.TryParse(MontoTotal, out var total) || total <= 0m)
        {
            MostrarVistaPrevia(null);
            return;
        }

        var pagado = 0m;
        if (!string.IsNullOrWhiteSpace(PagadoHastaAhora) && !Dinero.TryParse(PagadoHastaAhora, out pagado))
        {
            MostrarVistaPrevia(null);
            return;
        }

        if (pagado > total)
            MostrarVistaPrevia("Lo pagado no puede ser mayor que el monto total.", alerta: true);
        else if (pagado == total)
            MostrarVistaPrevia("Ya está pagada por completo: se guardará como liquidada.", liquidada: true);
        else
            MostrarVistaPrevia("Quedarán pendientes ", Dinero.Formatear(total - pagado));
    }

    /// <summary>Muestra (o con texto null, oculta) la vista previa.</summary>
    private void MostrarVistaPrevia(string? texto, string monto = "", bool alerta = false, bool liquidada = false)
    {
        VistaPreviaTexto = texto ?? string.Empty;
        VistaPreviaMonto = monto;
        VistaPreviaEsAlerta = alerta;
        VistaPreviaEsLiquidada = liquidada;
        HayVistaPrevia = texto is not null;
    }
}
