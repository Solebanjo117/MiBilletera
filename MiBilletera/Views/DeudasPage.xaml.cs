using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class DeudasPage : ContentPage
{
    private readonly DeudasViewModel _vm;

    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    public DeudasPage(DeudasViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    // Se recarga cada vez que la pestaña aparece, para reflejar abonos o deudas nuevas
    // hechos en otras pantallas (o gastos de abono eliminados desde el historial).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarCommand.ExecuteAsync(null);
    }
}
