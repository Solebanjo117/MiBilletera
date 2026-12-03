using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class AbonoDeudaPage : ContentPage
{
    private readonly AbonoDeudaViewModel _vm;

    // El ViewModel llega por inyección de dependencias y recibe el Id de la deuda
    // con IQueryAttributable (Shell lo aplica antes de mostrar la página).
    public AbonoDeudaPage(AbonoDeudaViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Lee la deuda y el saldo disponible al aparecer (no borra lo que el usuario ya escribió).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
