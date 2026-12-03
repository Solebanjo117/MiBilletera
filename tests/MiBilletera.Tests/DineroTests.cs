using MiBilletera.Helpers;

namespace MiBilletera.Tests;

public class DineroTests
{
    [Theory]
    [InlineData("1234.5", 1234.50)]
    [InlineData("$1,234.50", 1234.50)]
    [InlineData("1,234", 1234)]
    [InlineData("1,000,000", 1000000)]
    [InlineData("12,5", 12.5)]
    [InlineData("12,50", 12.50)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1.000.000", 1000000)]
    [InlineData(" 99 ", 99)]
    [InlineData("0.005", 0.01)]
    [InlineData("MXN 15", 15)]
    public void TryParse_acepta_formatos_comunes(string texto, double esperado)
    {
        Assert.True(Dinero.TryParse(texto, out var monto));
        Assert.Equal((decimal)esperado, monto);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-50")]
    [InlineData("1000000000")]
    public void TryParse_rechaza_textos_invalidos(string? texto)
    {
        Assert.False(Dinero.TryParse(texto, out _));
    }

    [Fact]
    public void Centavos_ida_y_vuelta_sin_perdida()
    {
        Assert.Equal(1999L, Dinero.ACentavos(19.99m));
        Assert.Equal(19.99m, Dinero.DeCentavos(1999L));
        Assert.Equal(1L, Dinero.ACentavos(0.005m));
    }

    [Fact]
    public void Formatear_usa_pesos()
    {
        Assert.Equal("$1,234.50", Dinero.Formatear(1234.5m));
    }
}
