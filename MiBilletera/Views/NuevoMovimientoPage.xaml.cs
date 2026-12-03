using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class NuevoMovimientoPage : ContentPage
{
    private readonly NuevoMovimientoViewModel _vm;

    // Shell crea esta página con inyección de dependencias al navegar a Rutas.NuevoMovimiento;
    // después llama a ApplyQueryAttributes del ViewModel con el tipo elegido.
    public NuevoMovimientoPage(NuevoMovimientoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;

#if WINDOWS
        // En Windows los controles nativos dibujan su propio marco dentro del nuestro (o, en el monto,
        // sobre el papel). Se quita antes de que el control cargue su plantilla.
        CampoMonto.HandlerChanged += (_, _) => MarcoNativo.Quitar(CampoMonto);
        CampoNota.HandlerChanged += (_, _) => MarcoNativo.Quitar(CampoNota);
        CampoFecha.HandlerChanged += (_, _) => MarcoNativo.Quitar(CampoFecha);
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarAsync();

        // Ponemos el cursor en el monto para escribir de inmediato (con una pequeña espera,
        // porque en algunas plataformas el control aún no está listo en OnAppearing).
        if (string.IsNullOrEmpty(CampoMonto.Text))
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), () => CampoMonto.Focus());
    }

#if WINDOWS
    /// <summary>Quita el borde y el fondo de TextBox y CalendarDatePicker de WinUI en todos sus estados.</summary>
    private static class MarcoNativo
    {
        private static readonly string[] EstadosCaja =
        [
            "TextControlBorderBrush", "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused",
            "TextControlElevationBorderBrush", "TextControlElevationBorderFocusedBrush",
            "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused"
        ];

        private static readonly string[] EstadosFecha =
        [
            "CalendarDatePickerBorderBrush", "CalendarDatePickerBorderBrushPointerOver", "CalendarDatePickerBorderBrushPressed",
            "CalendarDatePickerBackground", "CalendarDatePickerBackgroundPointerOver", "CalendarDatePickerBackgroundPressed"
            // Ojo: NO incluir "CalendarDatePickerBackgroundFocused". WinUI rechaza escribir esa clave
            // (COMException 0x800F0902) y la página se cierra al abrirse. El fondo enfocado ya es
            // transparente porque el estilo global de DatePicker usa BackgroundColor="Transparent".
        ];

        public static void Quitar(View vista)
        {
            var transparente = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            var sinGrosor = new Microsoft.UI.Xaml.Thickness(0);

            switch (vista.Handler?.PlatformView)
            {
                case Microsoft.UI.Xaml.Controls.TextBox caja:
                    foreach (var clave in EstadosCaja)
                        caja.Resources[clave] = transparente;
                    caja.Resources["TextControlBorderThemeThickness"] = sinGrosor;
                    caja.Resources["TextControlBorderThemeThicknessFocused"] = sinGrosor;
                    caja.BorderThickness = sinGrosor;
                    break;

                case Microsoft.UI.Xaml.Controls.CalendarDatePicker fecha:
                    foreach (var clave in EstadosFecha)
                        fecha.Resources[clave] = transparente;
                    fecha.Resources["CalendarDatePickerBorderThemeThickness"] = sinGrosor;
                    fecha.BorderThickness = sinGrosor;
                    fecha.Background = transparente;
                    break;
            }
        }
    }
#endif
}
