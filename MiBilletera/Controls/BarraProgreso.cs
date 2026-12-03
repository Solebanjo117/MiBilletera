namespace MiBilletera.Controls;

/// <summary>
/// Barra de progreso redondeada y animada (el ProgressBar nativo no permite cambiar su grosor ni sus esquinas).
/// Cuando cambia <see cref="Progreso"/>, la barra se desliza hasta el nuevo valor: así el usuario ve
/// el efecto de un abono o un retiro.
/// <code>&lt;controls:BarraProgreso Progreso="{Binding Progreso}" ColorRelleno="{StaticResource Apartado}" /&gt;</code>
/// </summary>
public sealed class BarraProgreso : GraphicsView, IDrawable
{
    private const string NombreAnimacion = "BarraProgresoAnimacion";
    private double _valorMostrado;

    public static readonly BindableProperty ProgresoProperty = BindableProperty.Create(
        nameof(Progreso), typeof(double), typeof(BarraProgreso), 0d,
        propertyChanged: (b, _, nuevo) => ((BarraProgreso)b).AnimarHasta((double)nuevo));

    public static readonly BindableProperty ColorRellenoProperty = BindableProperty.Create(
        nameof(ColorRelleno), typeof(Color), typeof(BarraProgreso), Color.FromArgb("#12443F"),
        propertyChanged: (b, _, _) => ((BarraProgreso)b).Invalidate());

    public static readonly BindableProperty ColorPistaProperty = BindableProperty.Create(
        nameof(ColorPista), typeof(Color), typeof(BarraProgreso), Color.FromArgb("#1F000000"),
        propertyChanged: (b, _, _) => ((BarraProgreso)b).Invalidate());

    public BarraProgreso()
    {
        Drawable = this;
        HeightRequest = 8;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
    }

    /// <summary>Valor entre 0 y 1.</summary>
    public double Progreso
    {
        get => (double)GetValue(ProgresoProperty);
        set => SetValue(ProgresoProperty, value);
    }

    public Color ColorRelleno
    {
        get => (Color)GetValue(ColorRellenoProperty);
        set => SetValue(ColorRellenoProperty, value);
    }

    public Color ColorPista
    {
        get => (Color)GetValue(ColorPistaProperty);
        set => SetValue(ColorPistaProperty, value);
    }

    private void AnimarHasta(double destino)
    {
        destino = Math.Clamp(double.IsNaN(destino) ? 0d : destino, 0d, 1d);
        this.AbortAnimation(NombreAnimacion);

        // Sin ventana todavía (por ejemplo al crear la página) no hay nada que animar.
        if (Handler is null || Window is null)
        {
            _valorMostrado = destino;
            Invalidate();
            return;
        }

        var animacion = new Animation(v =>
        {
            _valorMostrado = v;
            Invalidate();
        }, _valorMostrado, destino, Easing.CubicOut);

        animacion.Commit(this, NombreAnimacion, length: 450);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        _valorMostrado = Math.Clamp(Progreso, 0d, 1d);
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        var radio = area.Height / 2f;

        canvas.FillColor = ColorPista;
        canvas.FillRoundedRectangle(area, radio);

        var ancho = (float)(area.Width * _valorMostrado);
        if (ancho <= 0f)
            return;

        canvas.FillColor = ColorRelleno;
        canvas.FillRoundedRectangle(new RectF(area.X, area.Y, Math.Max(ancho, area.Height), area.Height), radio);
    }
}
