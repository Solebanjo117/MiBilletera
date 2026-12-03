using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Formulario para registrar un ingreso o un gasto.
/// Recibe el tipo inicial como parámetro de navegación (<see cref="Rutas.Parametros.Tipo"/>).
/// </summary>
public partial class NuevoMovimientoViewModel : BaseViewModel, IQueryAttributable
{
    /// <summary>Largo máximo de la nota (igual que en el modelo <see cref="Transaccion"/>).</summary>
    public const int LargoMaximoNota = 250;

    /// <summary>
    /// Parámetro de navegación opcional (string) para preseleccionar una categoría,
    /// por ejemplo <see cref="Categorias.SaldoInicial"/> desde el dashboard vacío.
    /// </summary>
    public const string ParametroCategoria = "categoria";

    private readonly IDatabaseService _db;
    private readonly INavigationService _navegacion;

    public NuevoMovimientoViewModel(IDatabaseService db, IDialogService dialogos, INavigationService navegacion)
        : base(dialogos)
    {
        _db = db;
        _navegacion = navegacion;

        MontoTexto = string.Empty;
        Nota = string.Empty;
        Fecha = DateTime.Today;
        SaldoDisponibleTexto = string.Empty;
        Fichas = [];

        // Por defecto, un gasto (es lo que más se registra). Llenamos las categorías explícitamente
        // porque OnTipoChanged solo se ejecuta cuando el valor cambia.
        Tipo = TipoTransaccion.Gasto;
        ActualizarSegunTipo();
    }

    // ---------- Campos del formulario ----------

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsIngreso), nameof(EsGasto), nameof(MostrarSaldo))]
    public partial TipoTransaccion Tipo { get; set; }

    /// <summary>Texto tal como lo escribe el usuario; se interpreta con Dinero.TryParse al guardar.</summary>
    [ObservableProperty]
    public partial string MontoTexto { get; set; }

    /// <summary>Fichas de las categorías del tipo actual (se reemplaza la lista completa al cambiar de tipo).</summary>
    [ObservableProperty]
    public partial List<FichaCategoria> Fichas { get; set; }

    [ObservableProperty]
    public partial string? CategoriaSeleccionada { get; set; }

    /// <summary>En .NET 10 DatePicker.Date es DateTime? (nullable), por eso la propiedad también lo es.</summary>
    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContadorNota))]
    public partial string? Nota { get; set; }

    /// <summary>Ayuda visual para los gastos: el saldo disponible ya formateado, por ejemplo "$1,200.00".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarSaldo))]
    public partial string SaldoDisponibleTexto { get; set; }

    /// <summary>Saldo disponible numérico (para pintarlo en rojo si es negativo).</summary>
    [ObservableProperty]
    public partial decimal SaldoDisponible { get; set; }

    public bool EsIngreso => Tipo == TipoTransaccion.Ingreso;

    public bool EsGasto => Tipo == TipoTransaccion.Gasto;

    /// <summary>El saldo de referencia solo se muestra al registrar un gasto (y si se pudo leer).</summary>
    public bool MostrarSaldo => EsGasto && SaldoDisponibleTexto.Length > 0;

    /// <summary>No se permiten movimientos con fecha futura.</summary>
    public DateTime? FechaMaxima => DateTime.Today;

    public string ContadorNota => $"{Nota?.Length ?? 0}/{LargoMaximoNota}";

    // ---------- Parámetros de navegación ----------

    /// <summary>Shell llama a este método con los parámetros de GoToAsync antes de mostrar la página.</summary>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(Rutas.Parametros.Tipo, out var valorTipo))
        {
            Tipo = valorTipo switch
            {
                TipoTransaccion tipo => tipo,
                // Si llegó en la URL ("nuevo-movimiento?tipo=Gasto") viene como texto.
                string texto when Enum.TryParse<TipoTransaccion>(texto, true, out var tipoTexto)
                                  && Enum.IsDefined(tipoTexto) => tipoTexto,
                _ => Tipo
            };
        }

        if (query.TryGetValue(ParametroCategoria, out var valorCategoria) && valorCategoria is string categoria)
            ActualizarSegunTipo(categoria);
    }

    partial void OnTipoChanged(TipoTransaccion value) => ActualizarSegunTipo();

    partial void OnCategoriaSeleccionadaChanged(string? value) => MarcarFichaElegida();

    /// <summary>Ajusta título y categorías al tipo actual y selecciona la primera (o la preferida si es válida).</summary>
    private void ActualizarSegunTipo(string? categoriaPreferida = null)
    {
        Titulo = EsIngreso ? "Nuevo ingreso" : "Nuevo gasto";

        var lista = Categorias.Para(Tipo);
        Fichas = lista.Select(nombre => new FichaCategoria(nombre, EsIngreso)).ToList();
        CategoriaSeleccionada = categoriaPreferida is not null && lista.Contains(categoriaPreferida)
            ? categoriaPreferida
            : lista.FirstOrDefault();

        // Las fichas son nuevas: se marcan aunque la categoría no haya cambiado.
        MarcarFichaElegida();
    }

    private void MarcarFichaElegida()
    {
        foreach (var ficha in Fichas)
            ficha.Elegida = ficha.Nombre == CategoriaSeleccionada;
    }

    // ---------- Carga ----------

    /// <summary>Muestra el saldo disponible como referencia. Si falla no es grave: solo es una ayuda.</summary>
    public async Task CargarAsync()
    {
        try
        {
            var saldo = await _db.ObtenerSaldoDisponibleAsync();
            SaldoDisponible = saldo;
            SaldoDisponibleTexto = saldo < 0m ? "−" + Dinero.Formatear(-saldo) : Dinero.Formatear(saldo);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[MiBilletera] No se pudo leer el saldo disponible: {ex}");
            SaldoDisponibleTexto = string.Empty;
        }
    }

    // ---------- Comandos ----------

    [RelayCommand]
    private void ElegirIngreso() => Tipo = TipoTransaccion.Ingreso;

    [RelayCommand]
    private void ElegirGasto() => Tipo = TipoTransaccion.Gasto;

    /// <summary>Al tocar una ficha de categoría.</summary>
    [RelayCommand]
    private void ElegirCategoria(FichaCategoria? ficha)
    {
        if (ficha is not null)
            CategoriaSeleccionada = ficha.Nombre;
    }

    /// <summary>
    /// Valida, pide confirmación si el gasto deja el saldo en negativo y guarda.
    /// Todo corre dentro de EjecutarAsync, así un segundo clic mientras se guarda no hace nada.
    /// </summary>
    [RelayCommand]
    private async Task GuardarAsync()
    {
        var guardado = false;

        await EjecutarAsync(async () =>
        {
            if (!Dinero.TryParse(MontoTexto, out var monto) || monto <= 0m)
            {
                await Dialogos.MostrarAlertaAsync(
                    "Revisa el monto",
                    $"Escribe un monto mayor que cero, por ejemplo 150.50 (máximo {Dinero.Formatear(Dinero.MontoMaximo)}).");
                return;
            }

            var categoria = CategoriaSeleccionada;
            if (string.IsNullOrWhiteSpace(categoria))
            {
                await Dialogos.MostrarAlertaAsync("Falta la categoría", "Elige una categoría para el movimiento.");
                return;
            }

            var fecha = (Fecha ?? DateTime.Today).Date;
            if (fecha > DateTime.Today)
            {
                await Dialogos.MostrarAlertaAsync("Revisa la fecha", "La fecha no puede ser posterior a hoy.");
                return;
            }

            if (EsGasto && !await ConfirmarSaldoNegativoAsync(monto))
                return;

            await _db.AgregarTransaccionAsync(Tipo, monto, categoria, fecha, Nota);
            guardado = true;
        }, "No se pudo guardar");

        // Navegamos fuera de EjecutarAsync: si la navegación fallara, el movimiento ya quedó guardado.
        if (guardado)
            await _navegacion.VolverAsync();
    }

    [RelayCommand]
    private Task CancelarAsync() => _navegacion.VolverAsync();

    /// <summary>Si el gasto supera el saldo disponible, explica en cuánto quedará y pide confirmación.</summary>
    private async Task<bool> ConfirmarSaldoNegativoAsync(decimal monto)
    {
        var saldo = await _db.ObtenerSaldoDisponibleAsync();
        if (monto <= saldo)
            return true;

        var quedaria = saldo - monto;
        var mensaje = saldo < 0m
            ? $"Tu saldo disponible ya está en negativo ({Dinero.Formatear(saldo)}). " +
              $"Con este gasto quedará en {Dinero.Formatear(quedaria)}."
            : $"Tu saldo disponible es de {Dinero.Formatear(saldo)}. " +
              $"Con este gasto de {Dinero.Formatear(monto)} quedará en {Dinero.Formatear(quedaria)}.";

        return await Dialogos.ConfirmarAsync(
            "Tu saldo quedará en negativo",
            mensaje + "\n\n¿Quieres registrarlo de todos modos?",
            "Registrar gasto",
            "Revisar");
    }
}
