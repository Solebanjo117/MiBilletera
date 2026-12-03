using MiBilletera.Helpers;
using MiBilletera.Models;
using MiBilletera.Services;

namespace MiBilletera.Tests;

/// <summary>
/// Pruebas de las reglas de negocio contra una base SQLite real en un archivo temporal.
/// </summary>
public sealed class DatabaseServiceTests : IAsyncLifetime
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"mibilletera-test-{Guid.NewGuid():N}.db3");
    private DatabaseService _db = null!;

    private static readonly DateTime Hoy = new(2026, 12, 2);

    public Task InitializeAsync()
    {
        _db = new DatabaseService(_ruta);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _db.CerrarAsync();
        foreach (var archivo in new[] { _ruta, _ruta + "-wal", _ruta + "-shm" })
        {
            try { File.Delete(archivo); } catch (IOException) { /* el SO puede tardar en soltarlo */ }
        }
    }

    private Task<Transaccion> Ingreso(decimal monto, DateTime? fecha = null) =>
        _db.AgregarTransaccionAsync(TipoTransaccion.Ingreso, monto, "Salario", fecha ?? Hoy, null);

    private Task<Transaccion> Gasto(decimal monto, DateTime? fecha = null) =>
        _db.AgregarTransaccionAsync(TipoTransaccion.Gasto, monto, "Comida", fecha ?? Hoy, null);

    // ------------------------------------------------------------------ Saldo y resumen

    [Fact]
    public async Task Base_vacia_tiene_resumen_en_cero()
    {
        var resumen = await _db.ObtenerResumenAsync(Hoy);

        Assert.Equal(ResumenFinanciero.Vacio, resumen);
        Assert.Equal(0m, await _db.ObtenerSaldoDisponibleAsync());
    }

    [Fact]
    public async Task Saldo_disponible_es_ingresos_menos_gastos_menos_apartados()
    {
        await Ingreso(10_000m);
        await Gasto(2_500.50m);
        var apartado = await _db.CrearApartadoAsync("Emergencias", 5_000m);
        await _db.AbonarApartadoAsync(apartado.Id, 1_000m);

        var resumen = await _db.ObtenerResumenAsync(Hoy);

        Assert.Equal(10_000m, resumen.IngresosTotales);
        Assert.Equal(2_500.50m, resumen.GastosTotales);
        Assert.Equal(1_000m, resumen.TotalEnApartados);
        Assert.Equal(6_499.50m, resumen.SaldoDisponible);
        Assert.Equal(6_499.50m, await _db.ObtenerSaldoDisponibleAsync());
    }

    [Fact]
    public async Task Resumen_del_mes_solo_cuenta_el_mes_calendario()
    {
        await Ingreso(1_000m, new DateTime(2026, 11, 30));
        await Ingreso(200m, new DateTime(2026, 12, 1));
        await Gasto(50m, new DateTime(2026, 12, 31));
        await Gasto(70m, new DateTime(2027, 1, 1));

        var resumen = await _db.ObtenerResumenAsync(Hoy);

        Assert.Equal(200m, resumen.IngresosMes);
        Assert.Equal(50m, resumen.GastosMes);
        Assert.Equal(150m, resumen.BalanceMes);
        Assert.Equal(1_200m, resumen.IngresosTotales);
        Assert.Equal(120m, resumen.GastosTotales);
    }

    // ------------------------------------------------------------------ Transacciones

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(0.004)]
    public async Task No_permite_montos_no_positivos(double monto)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Gasto((decimal)monto));
    }

    [Fact]
    public async Task Valida_que_la_categoria_corresponda_al_tipo()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _db.AgregarTransaccionAsync(TipoTransaccion.Gasto, 10m, "Salario", Hoy, null));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _db.AgregarTransaccionAsync(TipoTransaccion.Gasto, 10m, Categorias.AbonoDeuda, Hoy, null));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _db.AgregarTransaccionAsync(TipoTransaccion.Ingreso, 10m, "  ", Hoy, null));
    }

    [Fact]
    public async Task Historial_filtra_por_tipo_y_ordena_del_mas_reciente()
    {
        await Ingreso(100m, Hoy.AddDays(-2));
        await Gasto(10m, Hoy);
        await Gasto(20m, Hoy.AddDays(-1));

        var todos = await _db.ObtenerTransaccionesAsync();
        var gastos = await _db.ObtenerTransaccionesAsync(TipoTransaccion.Gasto);
        var ingresos = await _db.ObtenerTransaccionesAsync(TipoTransaccion.Ingreso);
        var ultimo = await _db.ObtenerTransaccionesAsync(limite: 1);

        Assert.Equal([10m, 20m, 100m], todos.Select(t => t.Monto));
        Assert.Equal([10m, 20m], gastos.Select(t => t.Monto));
        Assert.Single(ingresos);
        Assert.Equal(10m, Assert.Single(ultimo).Monto);
    }

    [Fact]
    public async Task Guarda_nota_recortada_y_fecha_sin_hora()
    {
        var t = await _db.AgregarTransaccionAsync(TipoTransaccion.Gasto, 15.75m, "Transporte", Hoy.AddHours(15), "  metro  ");

        var guardada = Assert.Single(await _db.ObtenerTransaccionesAsync());
        Assert.Equal(t.Id, guardada.Id);
        Assert.Equal("metro", guardada.Nota);
        Assert.Equal(Hoy, guardada.Fecha);
        Assert.Equal(1575L, guardada.MontoCentavos);
    }

    // ------------------------------------------------------------------ Apartados

    [Fact]
    public async Task Apartado_nuevo_empieza_en_cero_y_valida_datos()
    {
        var apartado = await _db.CrearApartadoAsync("  Vacaciones ", 8_000m);

        Assert.Equal("Vacaciones", apartado.Nombre);
        Assert.Equal(0m, apartado.Saldo);
        Assert.Equal(8_000m, apartado.Meta);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearApartadoAsync("vacaciones", 100m));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearApartadoAsync("", 100m));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearApartadoAsync("Renta", 0m));
    }

    [Fact]
    public async Task No_se_puede_abonar_mas_que_el_saldo_disponible()
    {
        await Ingreso(500m);
        var apartado = await _db.CrearApartadoAsync("Renta", 3_000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.AbonarApartadoAsync(apartado.Id, 500.01m));

        var actualizado = await _db.AbonarApartadoAsync(apartado.Id, 500m);
        Assert.Equal(500m, actualizado.Saldo);
        Assert.Equal(0m, await _db.ObtenerSaldoDisponibleAsync());

        // Ya no queda nada disponible.
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.AbonarApartadoAsync(apartado.Id, 1m));
    }

    [Fact]
    public async Task Retirar_devuelve_dinero_al_saldo_disponible_y_no_excede_el_apartado()
    {
        await Ingreso(1_000m);
        var apartado = await _db.CrearApartadoAsync("Emergencias", 2_000m);
        await _db.AbonarApartadoAsync(apartado.Id, 800m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.RetirarApartadoAsync(apartado.Id, 800.01m));

        var actualizado = await _db.RetirarApartadoAsync(apartado.Id, 300m, "Imprevisto");
        Assert.Equal(500m, actualizado.Saldo);
        Assert.Equal(500m, await _db.ObtenerSaldoDisponibleAsync());

        var movimientos = await _db.ObtenerMovimientosApartadoAsync(apartado.Id);
        Assert.Equal(2, movimientos.Count);
        Assert.Equal(TipoMovimientoApartado.Retiro, movimientos[0].Tipo);
        Assert.Equal("Imprevisto", movimientos[0].Nota);
    }

    [Fact]
    public async Task Eliminar_apartado_libera_su_saldo()
    {
        await Ingreso(1_000m);
        var apartado = await _db.CrearApartadoAsync("Viaje", 5_000m);
        await _db.AbonarApartadoAsync(apartado.Id, 600m);
        Assert.Equal(400m, await _db.ObtenerSaldoDisponibleAsync());

        await _db.EliminarApartadoAsync(apartado.Id);

        Assert.Equal(1_000m, await _db.ObtenerSaldoDisponibleAsync());
        Assert.Empty(await _db.ObtenerApartadosAsync());
        Assert.Empty(await _db.ObtenerMovimientosApartadoAsync(apartado.Id));
    }

    [Fact]
    public async Task Progreso_del_apartado_se_limita_a_100_por_ciento()
    {
        await Ingreso(1_000m);
        var apartado = await _db.CrearApartadoAsync("Meta chica", 100m);
        apartado = await _db.AbonarApartadoAsync(apartado.Id, 250m);

        Assert.Equal(1d, apartado.Progreso);
        Assert.True(apartado.MetaAlcanzada);
        Assert.Equal(0m, apartado.Faltante);
    }

    [Fact]
    public async Task Actualizar_apartado_cambia_nombre_y_meta_pero_no_el_saldo()
    {
        await Ingreso(1_000m);
        var a = await _db.CrearApartadoAsync("Renta", 3_000m);
        await _db.CrearApartadoAsync("Gym", 500m);
        await _db.AbonarApartadoAsync(a.Id, 200m);

        var actualizado = await _db.ActualizarApartadoAsync(a.Id, "Renta enero", 3_500m);

        Assert.Equal("Renta enero", actualizado.Nombre);
        Assert.Equal(3_500m, actualizado.Meta);
        Assert.Equal(200m, actualizado.Saldo);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.ActualizarApartadoAsync(a.Id, "GYM", 100m));
    }

    // ------------------------------------------------------------------ Deudas

    [Fact]
    public async Task Pagado_inicial_no_genera_gasto()
    {
        var deuda = await _db.CrearDeudaAsync("Tarjeta", 10_000m, 2_000m, Hoy.AddDays(20), null);

        Assert.Equal(8_000m, deuda.Pendiente);
        Assert.False(deuda.EstaLiquidada);
        Assert.Empty(await _db.ObtenerTransaccionesAsync());

        var resumen = await _db.ObtenerResumenAsync(Hoy);
        Assert.Equal(8_000m, resumen.DeudaPendiente);
        Assert.Equal(1, resumen.DeudasActivas);
    }

    [Fact]
    public async Task Crear_deuda_valida_montos()
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearDeudaAsync("X", 0m, 0m, null, null));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearDeudaAsync("X", 100m, 100.01m, null, null));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearDeudaAsync("X", 100m, -1m, null, null));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.CrearDeudaAsync(" ", 100m, 0m, null, null));

        var pagada = await _db.CrearDeudaAsync("Ya pagada", 100m, 100m, null, null);
        Assert.True(pagada.EstaLiquidada);
        Assert.NotNull(pagada.LiquidadaEn);
    }

    [Fact]
    public async Task Abono_a_deuda_registra_gasto_ligado_y_reduce_pendiente()
    {
        await Ingreso(5_000m);
        var deuda = await _db.CrearDeudaAsync("Préstamo de Ana", 3_000m, 0m, null, null);

        var abono = await _db.AbonarDeudaAsync(deuda.Id, 1_000m, Hoy);

        Assert.Equal(TipoTransaccion.Gasto, abono.Tipo);
        Assert.Equal(Categorias.AbonoDeuda, abono.Categoria);
        Assert.Equal(deuda.Id, abono.DeudaId);
        Assert.Equal("Abono a Préstamo de Ana", abono.Nota);

        var actualizada = await _db.ObtenerDeudaAsync(deuda.Id);
        Assert.Equal(2_000m, actualizada!.Pendiente);

        var resumen = await _db.ObtenerResumenAsync(Hoy);
        Assert.Equal(1_000m, resumen.GastosMes);
        Assert.Equal(4_000m, resumen.SaldoDisponible);
        Assert.Equal(2_000m, resumen.DeudaPendiente);
        Assert.Single(await _db.ObtenerAbonosDeudaAsync(deuda.Id));
    }

    [Fact]
    public async Task Abono_no_puede_superar_el_pendiente_y_liquida_al_llegar_a_cero()
    {
        var deuda = await _db.CrearDeudaAsync("Tarjeta", 1_000m, 400m, null, null);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.AbonarDeudaAsync(deuda.Id, 600.01m, Hoy));

        await _db.AbonarDeudaAsync(deuda.Id, 600m, Hoy);
        var liquidada = await _db.ObtenerDeudaAsync(deuda.Id);

        Assert.True(liquidada!.EstaLiquidada);
        Assert.NotNull(liquidada.LiquidadaEn);
        Assert.Equal(0, (await _db.ObtenerResumenAsync(Hoy)).DeudasActivas);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.AbonarDeudaAsync(deuda.Id, 1m, Hoy));
    }

    [Fact]
    public async Task Eliminar_un_abono_del_historial_revierte_la_deuda()
    {
        var deuda = await _db.CrearDeudaAsync("Tarjeta", 1_000m, 200m, null, null);
        var abono = await _db.AbonarDeudaAsync(deuda.Id, 800m, Hoy);
        Assert.True((await _db.ObtenerDeudaAsync(deuda.Id))!.EstaLiquidada);

        await _db.EliminarTransaccionAsync(abono.Id);

        var revertida = await _db.ObtenerDeudaAsync(deuda.Id);
        Assert.Equal(800m, revertida!.Pendiente);
        Assert.Equal(200m, revertida.Pagado);
        Assert.False(revertida.EstaLiquidada);
        Assert.Null(revertida.LiquidadaEn);
        Assert.Empty(await _db.ObtenerTransaccionesAsync());
    }

    [Fact]
    public async Task Eliminar_deuda_conserva_los_abonos_como_gastos()
    {
        var deuda = await _db.CrearDeudaAsync("Tarjeta", 1_000m, 0m, null, null);
        await _db.AbonarDeudaAsync(deuda.Id, 300m, Hoy);

        await _db.EliminarDeudaAsync(deuda.Id);

        Assert.Null(await _db.ObtenerDeudaAsync(deuda.Id));
        var gasto = Assert.Single(await _db.ObtenerTransaccionesAsync());
        Assert.Null(gasto.DeudaId);
        Assert.Equal(300m, gasto.Monto);
        Assert.Equal(0m, (await _db.ObtenerResumenAsync(Hoy)).DeudaPendiente);
    }

    [Fact]
    public async Task Deudas_se_ordenan_pendientes_primero_por_fecha_limite()
    {
        var sinFecha = await _db.CrearDeudaAsync("Sin fecha", 100m, 0m, null, null);
        var lejana = await _db.CrearDeudaAsync("Lejana", 100m, 0m, Hoy.AddDays(30), null);
        var liquidada = await _db.CrearDeudaAsync("Liquidada", 100m, 100m, Hoy.AddDays(1), null);
        var urgente = await _db.CrearDeudaAsync("Urgente", 100m, 0m, Hoy.AddDays(2), null);

        var deudas = await _db.ObtenerDeudasAsync();

        Assert.Equal([urgente.Id, lejana.Id, sinFecha.Id, liquidada.Id], deudas.Select(d => d.Id));
    }

    [Fact]
    public async Task Operacion_fallida_no_deja_cambios_a_medias()
    {
        await Ingreso(100m);
        var apartado = await _db.CrearApartadoAsync("Renta", 1_000m);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => _db.AbonarApartadoAsync(apartado.Id, 150m));

        Assert.Equal(0m, (await _db.ObtenerApartadoAsync(apartado.Id))!.Saldo);
        Assert.Empty(await _db.ObtenerMovimientosApartadoAsync(apartado.Id));
        Assert.Equal(100m, await _db.ObtenerSaldoDisponibleAsync());
    }
}
