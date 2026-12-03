namespace MiBilletera.Services;

/// <summary>
/// Diálogos nativos (alertas, confirmaciones, prompts). Los ViewModels lo usan en lugar de
/// llamar a Page.DisplayAlert directamente, para no depender de la vista.
/// </summary>
public interface IDialogService
{
    Task MostrarAlertaAsync(string titulo, string mensaje, string aceptar = "Aceptar");

    /// <summary>Devuelve true si el usuario elige <paramref name="aceptar"/>.</summary>
    Task<bool> ConfirmarAsync(string titulo, string mensaje, string aceptar = "Sí", string cancelar = "Cancelar");

    /// <summary>Pide un texto. Devuelve null si el usuario cancela.</summary>
    Task<string?> PedirTextoAsync(
        string titulo,
        string mensaje,
        string aceptar = "Aceptar",
        string cancelar = "Cancelar",
        string? placeholder = null,
        string? valorInicial = null,
        bool numerico = false);
}
