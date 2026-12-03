using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class ApartadosPage : ContentPage
{
    // A partir de este ancho caben dos sobres por fila sin apretarse.
    private const double AnchoDosColumnas = 720;

    // Debajo de este ancho los montos del resumen bajan de 30 a 22 para no cortarse.
    private const double AnchoResumenAngosto = 520;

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

    // Ajusta la rejilla y el resumen al ancho disponible (ventana de escritorio o teléfono).
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0)
            return;

        if (ListaSobres.ItemsLayout is GridItemsLayout rejilla)
        {
            var columnas = width >= AnchoDosColumnas ? 2 : 1;
            if (rejilla.Span != columnas)
                rejilla.Span = columnas;
        }

        var tamano = width >= AnchoResumenAngosto ? 30d : 22d;
        if (MontoDisponible.FontSize != tamano)
        {
            MontoDisponible.FontSize = tamano;
            MontoGuardado.FontSize = tamano;
        }
    }
}
