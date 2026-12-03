using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using MiBilletera.Helpers;
using MiBilletera.Services;

namespace MiBilletera.ViewModels;

/// <summary>
/// Base de todos los ViewModels: estado "ocupado", título y manejo uniforme de errores.
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    protected BaseViewModel(IDialogService dialogos)
    {
        Dialogos = dialogos;
        Titulo = string.Empty;
    }

    protected IDialogService Dialogos { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoEstaOcupado))]
    public partial bool EstaOcupado { get; set; }

    [ObservableProperty]
    public partial string Titulo { get; set; }

    public bool NoEstaOcupado => !EstaOcupado;

    /// <summary>
    /// Ejecuta una acción marcando el ViewModel como ocupado y mostrando los errores al usuario.
    /// <see cref="ReglaNegocioException"/> se muestra como aviso; cualquier otro error, como error inesperado.
    /// Devuelve true si la acción terminó sin errores. Si ya hay una acción en curso, no hace nada y devuelve false.
    /// </summary>
    protected async Task<bool> EjecutarAsync(Func<Task> accion, string tituloError = "No se pudo completar")
    {
        if (EstaOcupado)
            return false;

        try
        {
            EstaOcupado = true;
            await accion();
            return true;
        }
        catch (ReglaNegocioException ex)
        {
            await Dialogos.MostrarAlertaAsync(tituloError, ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[MiBilletera] Error inesperado: {ex}");
            await Dialogos.MostrarAlertaAsync("Error inesperado", "Ocurrió un problema. Intenta de nuevo.");
            return false;
        }
        finally
        {
            EstaOcupado = false;
        }
    }
}
