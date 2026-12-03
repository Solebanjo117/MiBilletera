namespace MiBilletera;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

#if DEBUG
        // Solo en Debug: permite forzar el tema para revisar el diseño
        // (variable de entorno MIBILLETERA_TEMA = "Light" o "Dark").
        if (Enum.TryParse<AppTheme>(Environment.GetEnvironmentVariable("MIBILLETERA_TEMA"), true, out var tema))
            UserAppTheme = tema;
#endif
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var ventana = new Window(new AppShell())
        {
            Title = "MiBilletera"
        };

#if WINDOWS || MACCATALYST
        // Tamaño inicial cómodo en escritorio; el contenido se adapta si cambias el tamaño.
        ventana.Width = 1100;
        ventana.Height = 800;
        ventana.MinimumWidth = 380;
        ventana.MinimumHeight = 600;
#endif

        return ventana;
    }
}
