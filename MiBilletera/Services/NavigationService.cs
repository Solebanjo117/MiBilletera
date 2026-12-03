namespace MiBilletera.Services;

public sealed class NavigationService : INavigationService
{
    public Task IrAAsync(string ruta, IDictionary<string, object>? parametros = null) =>
        parametros is null
            ? Shell.Current.GoToAsync(ruta)
            : Shell.Current.GoToAsync(ruta, parametros);

    public Task IrAPestanaAsync(string ruta) => Shell.Current.GoToAsync($"//{ruta}");

    public Task VolverAsync() => Shell.Current.GoToAsync("..");
}
