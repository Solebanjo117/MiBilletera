namespace MiBilletera.Services;

/// <summary>Envoltura de la navegación de Shell para usarla desde los ViewModels.</summary>
public interface INavigationService
{
    /// <summary>Navega a una ruta de <see cref="Helpers.Rutas"/>, opcionalmente con parámetros.</summary>
    Task IrAAsync(string ruta, IDictionary<string, object>? parametros = null);

    /// <summary>Cambia a una pestaña (por ejemplo <see cref="Helpers.Rutas.Movimientos"/>).</summary>
    Task IrAPestanaAsync(string ruta);

    /// <summary>Regresa a la página anterior.</summary>
    Task VolverAsync();
}
