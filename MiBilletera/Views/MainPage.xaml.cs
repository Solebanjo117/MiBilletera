using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;
    private bool _billeteMostrado;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Shell conserva la página de cada pestaña; OnAppearing se ejecuta cada vez que vuelve a mostrarse,
    // así Inicio refleja lo registrado en otras pantallas.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarAsync();

        if (!_billeteMostrado)
        {
            _billeteMostrado = true;
            await MostrarBilleteAsync();
        }
    }

    /// <summary>
    /// El único momento orquestado de la app: la primera vez, el billete aparece con un fundido
    /// y un desplazamiento corto hacia arriba (ya con el saldo cargado).
    /// </summary>
    private async Task MostrarBilleteAsync()
    {
        try
        {
            await Task.WhenAll(
                Billete.FadeToAsync(1, 420, Easing.CubicOut),
                Billete.TranslateToAsync(0, 0, 480, Easing.CubicOut));
        }
        finally
        {
            // Si la animación se interrumpe, el billete queda visible y en su lugar.
            Billete.Opacity = 1;
            Billete.TranslationY = 0;
        }
    }
}
