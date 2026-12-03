namespace MiBilletera.Helpers;

/// <summary>
/// Lee los colores definidos en Resources/Styles/Colors.xaml respetando el tema claro/oscuro.
/// Cada color tiene una versión clara ("Ingreso") y una oscura ("IngresoDark").
/// </summary>
public static class ColoresApp
{
    public const string Ingreso = "Ingreso";
    public const string Gasto = "Gasto";
    public const string TextoPrincipal = "TextoPrincipal";

    public static Color Obtener(string clave)
    {
        var app = Application.Current;
        var oscuro = app?.RequestedTheme == AppTheme.Dark;
        var claveTema = oscuro ? clave + "Dark" : clave;

        if (app?.Resources.TryGetValue(claveTema, out var valor) == true && valor is Color color)
            return color;

        if (app?.Resources.TryGetValue(clave, out valor) == true && valor is Color colorBase)
            return colorBase;

        return oscuro ? Colors.White : Colors.Black;
    }
}
