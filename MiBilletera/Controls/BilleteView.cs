using Microsoft.Maui.Controls.Shapes;

namespace MiBilletera.Controls;

/// <summary>
/// Tarjeta con aspecto de billete: fondo de tinta verde con patrón guilloché.
/// Lo que pongas dentro se muestra encima del patrón:
/// <code>
/// &lt;controls:BilleteView&gt;
///     &lt;VerticalStackLayout Padding="22"&gt; ... &lt;/VerticalStackLayout&gt;
/// &lt;/controls:BilleteView&gt;
/// </code>
/// Usa los estilos TextoBillete, TextoBilleteSuave y MontoHeroe para el texto.
/// </summary>
public sealed class BilleteView : ContentView
{
    public BilleteView()
    {
        ControlTemplate = new ControlTemplate(CrearPlantilla);
    }

    private static object CrearPlantilla()
    {
        // El patrón se dibuja detrás y no recibe toques.
        var guilloche = new GraphicsView
        {
            Drawable = new GuillocheDrawable(),
            InputTransparent = true,
            BackgroundColor = Colors.Transparent
        };

        var contenido = new ContentPresenter();

        var capas = new Grid();
        capas.Add(guilloche);
        capas.Add(contenido);

        var borde = new Border
        {
            Content = capas,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = 0
        };

        // El estilo "Billete" (Styles.xaml) define el color de tinta y el borde.
        borde.SetDynamicResource(StyleProperty, "Billete");
        return borde;
    }
}
