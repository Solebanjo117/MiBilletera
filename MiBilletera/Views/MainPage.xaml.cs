using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Shell conserva la página de cada pestaña; OnAppearing se ejecuta cada vez que vuelve a mostrarse,
    // así el dashboard refleja lo registrado en otras pantallas.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarAsync();
    }
}
