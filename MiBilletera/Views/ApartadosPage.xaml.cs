using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class ApartadosPage : ContentPage
{
    private readonly ApartadosViewModel _viewModel;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public ApartadosPage(ApartadosViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Se recarga cada vez que se muestra la pestaña, para reflejar ingresos, gastos
    // o apartados creados/editados en otras pantallas.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarCommand.ExecuteAsync(null);
    }
}
