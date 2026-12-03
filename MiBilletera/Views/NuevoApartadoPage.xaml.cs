using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class NuevoApartadoPage : ContentPage
{
    private readonly NuevoApartadoViewModel _viewModel;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public NuevoApartadoPage(NuevoApartadoViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        PrepararCampo(EntradaNombre, CampoNombre);
        PrepararCampo(EntradaMeta, CampoMeta);
    }

    // En modo edición, Shell ya entregó el Id (ApplyQueryAttributes); aquí se cargan los datos.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InicializarAsync();
    }

    // Al presionar Enter en el nombre, el cursor pasa al campo de la meta.
    private void AlCompletarNombre(object? sender, EventArgs e) => EntradaMeta.Focus();

    /// <summary>
    /// El campo (Border) es el que se ve: en Windows se quita el marco propio de la caja de texto
    /// y el campo activo se marca con un borde de tinta.
    /// </summary>
    private static void PrepararCampo(Entry entrada, Border campo)
    {
        entrada.Focused += (_, _) => Resaltar(campo, true);
        entrada.Unfocused += (_, _) => Resaltar(campo, false);
#if WINDOWS
        entrada.HandlerChanged += (_, _) => QuitarMarcoNativo(entrada);
#endif
    }

    private static void Resaltar(Border campo, bool activo)
    {
        if (!activo)
        {
            // Regresa al borde fino del estilo CampoFormulario.
            campo.ClearValue(Border.StrokeProperty);
            campo.ClearValue(Border.StrokeThicknessProperty);
            return;
        }

        var clave = Application.Current?.RequestedTheme == AppTheme.Dark ? "PrimaryDark" : "Primary";
        if (Application.Current?.Resources.TryGetValue(clave, out var valor) == true && valor is Color tinta)
        {
            campo.Stroke = tinta;
            campo.StrokeThickness = 1.5;
        }
    }

#if WINDOWS
    // El TextBox de WinUI dibuja su propio fondo, borde y subrayado dentro del campo; se vuelven transparentes.
    private static void QuitarMarcoNativo(Entry entrada)
    {
        if (entrada.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.TextBox caja)
            return;

        var transparente = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
        string[] pinceles =
        [
            "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused",
            "TextControlBorderBrush", "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused"
        ];
        foreach (var clave in pinceles)
            caja.Resources[clave] = transparente;

        caja.Resources["TextControlBorderThemeThicknessFocused"] = new Microsoft.UI.Xaml.Thickness(0);
        caja.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
    }
#endif
}
