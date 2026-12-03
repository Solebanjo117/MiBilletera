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
    }

    // En modo edición, Shell ya entregó el Id (ApplyQueryAttributes); aquí se cargan los datos.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InicializarAsync();
    }

    // Al presionar Enter en el nombre, el cursor pasa al campo de la meta.
    private void AlCompletarNombre(object? sender, EventArgs e) => EntradaMeta.Focus();
}
