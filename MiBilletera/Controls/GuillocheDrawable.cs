namespace MiBilletera.Controls;

/// <summary>
/// Dibuja un patrón guilloché: las líneas finas y entrelazadas que se imprimen en los billetes.
/// Se compone de una roseta (curvas hipotrocoides superpuestas) y unas bandas onduladas.
/// Se usa como fondo de <see cref="BilleteView"/>.
/// </summary>
public sealed class GuillocheDrawable : IDrawable
{
    /// <summary>Color de las líneas.</summary>
    public Color ColorLinea { get; set; } = Color.FromArgb("#7FBFB0");

    /// <summary>Opacidad de las líneas (0 a 1). Debe ser baja para que el texto se lea bien.</summary>
    public float Opacidad { get; set; } = 0.28f;

    public void Draw(ICanvas canvas, RectF area)
    {
        if (area.Width < 10 || area.Height < 10)
            return;

        canvas.SaveState();
        canvas.Antialias = true;
        canvas.StrokeColor = ColorLinea.WithAlpha(Opacidad);
        canvas.StrokeSize = 0.8f;
        canvas.StrokeLineJoin = LineJoin.Round;

        DibujarRoseta(canvas, area);
        DibujarBandas(canvas, area);

        canvas.RestoreState();
    }

    /// <summary>
    /// Roseta en el lado derecho: varias hipotrocoides con distinto radio de trazo.
    /// x = (R − r)·cos t + d·cos((R − r)/r · t),  y = (R − r)·sin t − d·sin((R − r)/r · t)
    /// Con R = 13 y r = 8 la curva se cierra en t = 16π y forma 13 pétalos.
    /// </summary>
    private static void DibujarRoseta(ICanvas canvas, RectF area)
    {
        const float R = 13f;
        const float r = 8f;
        const int muestras = 1600;

        var radioMaximo = Math.Min(area.Height * 0.62f, area.Width * 0.30f);
        var centroX = area.Right - radioMaximo * 0.55f;
        var centroY = area.Top + area.Height * 0.40f;

        foreach (var d in new[] { 3.4f, 4.6f, 5.8f, 7.0f })
        {
            var escala = radioMaximo / (R - r + d);
            var ruta = new PathF();

            for (var i = 0; i <= muestras; i++)
            {
                var t = i / (float)muestras * 2f * MathF.PI * r;
                var x = (R - r) * MathF.Cos(t) + d * MathF.Cos((R - r) / r * t);
                var y = (R - r) * MathF.Sin(t) - d * MathF.Sin((R - r) / r * t);
                var px = centroX + x * escala;
                var py = centroY + y * escala;

                if (i == 0)
                    ruta.MoveTo(px, py);
                else
                    ruta.LineTo(px, py);
            }

            ruta.Close();
            canvas.DrawPath(ruta);
        }
    }

    /// <summary>Bandas onduladas en la parte inferior, desfasadas entre sí para que se entrelacen.</summary>
    private static void DibujarBandas(ICanvas canvas, RectF area)
    {
        const int lineas = 7;
        var baseY = area.Top + area.Height * 0.86f;
        var amplitud = area.Height * 0.06f;
        var longitudOnda = Math.Max(60f, area.Width / 5f);

        for (var k = 0; k < lineas; k++)
        {
            var fase = k * MathF.PI / lineas;
            var ruta = new PathF();
            var primero = true;

            for (var x = area.Left; x <= area.Right + 4; x += 4)
            {
                var progreso = (x - area.Left) / area.Width;
                // La amplitud "respira" a lo largo de la banda para dar el efecto de grabado.
                var y = baseY + amplitud * MathF.Sin(2f * MathF.PI * (x - area.Left) / longitudOnda + fase)
                                         * (0.55f + 0.45f * MathF.Cos(2f * MathF.PI * progreso + fase));
                if (primero)
                {
                    ruta.MoveTo(x, y);
                    primero = false;
                }
                else
                {
                    ruta.LineTo(x, y);
                }
            }

            canvas.DrawPath(ruta);
        }
    }
}
