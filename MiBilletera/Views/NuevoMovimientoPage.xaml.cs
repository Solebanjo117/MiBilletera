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
}
