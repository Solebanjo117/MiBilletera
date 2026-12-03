namespace MiBilletera.Services;

public sealed class DialogService : IDialogService
{
    private static Page PaginaActual =>
        Shell.Current?.CurrentPage
        ?? Application.Current?.Windows.FirstOrDefault()?.Page
        ?? throw new InvalidOperationException("No hay una página activa para mostrar el diálogo.");

    public Task MostrarAlertaAsync(string titulo, string mensaje, string aceptar = "Aceptar") =>
        MainThread.InvokeOnMainThreadAsync(() => PaginaActual.DisplayAlertAsync(titulo, mensaje, aceptar));

    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar = "Sí", string cancelar = "Cancelar") =>
        MainThread.InvokeOnMainThreadAsync(() => PaginaActual.DisplayAlertAsync(titulo, mensaje, aceptar, cancelar));

    public Task<string?> PedirTextoAsync(
        string titulo,
        string mensaje,
        string aceptar = "Aceptar",
        string cancelar = "Cancelar",
        string? placeholder = null,
        string? valorInicial = null,
        bool numerico = false) =>
        MainThread.InvokeOnMainThreadAsync<string?>(async () =>
            await PaginaActual.DisplayPromptAsync(
                titulo,
                mensaje,
                aceptar,
                cancelar,
                placeholder,
                maxLength: -1,
                keyboard: numerico ? Keyboard.Numeric : Keyboard.Default,
                initialValue: valorInicial ?? string.Empty));

    public Task<string?> ElegirOpcionAsync(string titulo, string? destructiva, params string[] opciones) =>
        MainThread.InvokeOnMainThreadAsync<string?>(async () =>
        {
            var eleccion = await PaginaActual.DisplayActionSheetAsync(titulo, "Cancelar", destructiva, opciones);
            return eleccion is null or "Cancelar" ? null : eleccion;
        });
}
