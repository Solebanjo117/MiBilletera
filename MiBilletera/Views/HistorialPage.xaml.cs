using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class HistorialPage : ContentPage
{
    private readonly HistorialViewModel _vm;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public HistorialPage(HistorialViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Se recarga cada vez que la pestaña se muestra (por ejemplo, al volver del formulario
    // o después de abonar a una deuda en otra pestaña).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarAsync();
    }
}
