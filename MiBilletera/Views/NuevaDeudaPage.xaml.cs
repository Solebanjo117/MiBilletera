using MiBilletera.ViewModels;

namespace MiBilletera.Views;

public partial class NuevaDeudaPage : ContentPage
{
    // El ViewModel llega por inyección de dependencias (registrado en MauiProgram.cs).
    // Es un formulario nuevo, así que no hay datos que recargar en OnAppearing.
    public NuevaDeudaPage(NuevaDeudaViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
