using System.Globalization;
using MiBilletera.Helpers;
using MiBilletera.Services;
using MiBilletera.Views;
using Microsoft.Extensions.Logging;

namespace MiBilletera;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Pesos mexicanos y fechas en español en toda la app.
        CultureInfo.DefaultThreadCurrentCulture = Dinero.Cultura;
        CultureInfo.DefaultThreadCurrentUICulture = Dinero.Cultura;
        CultureInfo.CurrentCulture = Dinero.Cultura;
        CultureInfo.CurrentUICulture = Dinero.Cultura;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // ---------- Servicios (una sola instancia para toda la app) ----------
        builder.Services.AddSingleton<IDatabaseService>(_ => new DatabaseService(Constantes.RutaBaseDatos));
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<INavigationService, NavigationService>();

        // ---------- Páginas y ViewModels (una instancia nueva cada vez) ----------

        // --- Fase 2: Movimientos ---
        // (Nombres calificados con "ViewModels." para no tocar los using compartidos de este archivo.)
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<ViewModels.MainViewModel>();
        builder.Services.AddTransient<HistorialPage>();
        builder.Services.AddTransient<ViewModels.HistorialViewModel>();
        builder.Services.AddTransient<NuevoMovimientoPage>();
        builder.Services.AddTransient<ViewModels.NuevoMovimientoViewModel>();

        // --- Fase 3: Apartados ---
        builder.Services.AddTransient<ApartadosPage>();
        builder.Services.AddTransient<ViewModels.ApartadosViewModel>();
        builder.Services.AddTransient<NuevoApartadoPage>();
        builder.Services.AddTransient<ViewModels.NuevoApartadoViewModel>();

        // --- Fase 4: Deudas ---
        builder.Services.AddTransient<DeudasPage>();
        builder.Services.AddTransient<ViewModels.DeudasViewModel>();
        builder.Services.AddTransient<NuevaDeudaPage>();
        builder.Services.AddTransient<ViewModels.NuevaDeudaViewModel>();
        builder.Services.AddTransient<AbonoDeudaPage>();
        builder.Services.AddTransient<ViewModels.AbonoDeudaViewModel>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
