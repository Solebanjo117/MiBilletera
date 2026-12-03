using MiBilletera.Helpers;
using MiBilletera.Models;
using SQLite;

namespace MiBilletera.Services;

/// <summary>
/// Implementación de <see cref="IDatabaseService"/> sobre SQLite (sqlite-net-pcl).
///
/// Reglas que mantiene:
/// - El saldo disponible nunca se guarda: siempre se calcula con una consulta.
/// - Los montos se guardan en centavos (long) para no perder precisión.
/// - Toda operación que toca más de una tabla o depende de un saldo se hace dentro de
///   RunInTransactionAsync: si algo falla, no se guarda nada.
/// </summary>
public sealed class DatabaseService : IDatabaseService
{
    private const int LargoNombreApartado = 60;
    private const int LargoAcreedor = 80;
    private const int LargoNota = 250;

    /// <summary>ΣIngresos − ΣGastos − ΣApartados, en centavos.</summary>
    private const string SqlSaldoDisponible = """
        SELECT
            COALESCE((SELECT SUM(MontoCentavos) FROM Transacciones WHERE Tipo = 0), 0)
          - COALESCE((SELECT SUM(MontoCentavos) FROM Transacciones WHERE Tipo = 1), 0)
          - COALESCE((SELECT SUM(SaldoCentavos) FROM Apartados), 0)
        """;

    private readonly string _rutaBaseDatos;
    private readonly SemaphoreSlim _candadoInicio = new(1, 1);
    private SQLiteAsyncConnection? _conexion;

    public DatabaseService(string rutaBaseDatos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaBaseDatos);
        _rutaBaseDatos = rutaBaseDatos;
    }

    // =====================================================================
    // Conexión
    // =====================================================================

    /// <summary>Abre la base de datos y crea las tablas la primera vez que se usa (inicialización perezosa).</summary>
    private async Task<SQLiteAsyncConnection> ConexionAsync()
    {
        if (_conexion is not null)
            return _conexion;

        await _candadoInicio.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_conexion is not null)
                return _conexion;

            var conexion = new SQLiteAsyncConnection(
                _rutaBaseDatos,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            await conexion.EnableWriteAheadLoggingAsync().ConfigureAwait(false);
            await conexion.CreateTablesAsync(
                CreateFlags.None,
                typeof(Transaccion),
                typeof(Apartado),
                typeof(MovimientoApartado),
                typeof(Deuda)).ConfigureAwait(false);

            _conexion = conexion;
            return conexion;
        }
        finally
        {
            _candadoInicio.Release();
        }
    }

    /// <summary>Cierra la conexión (útil en pruebas para liberar el archivo).</summary>
    public async Task CerrarAsync()
    {
        if (_conexion is null)
            return;

        await _conexion.CloseAsync().ConfigureAwait(false);
        _conexion = null;
    }

    // =====================================================================
    // Resumen
    // =====================================================================

    public async Task<ResumenFinanciero> ObtenerResumenAsync(DateTime? referencia = null)
    {
        var db = await ConexionAsync().ConfigureAwait(false);

        var dia = (referencia ?? DateTime.Today).Date;
        var inicioMes = new DateTime(dia.Year, dia.Month, 1);
        var inicioMesSiguiente = inicioMes.AddMonths(1);

        const string sqlTotalPorTipo =
            "SELECT COALESCE(SUM(MontoCentavos), 0) FROM Transacciones WHERE Tipo = ?";
        const string sqlTotalPorTipoEnRango =
            "SELECT COALESCE(SUM(MontoCentavos), 0) FROM Transacciones WHERE Tipo = ? AND Fecha >= ? AND Fecha < ?";

        var ingresos = await db.ExecuteScalarAsync<long>(sqlTotalPorTipo, (int)TipoTransaccion.Ingreso).ConfigureAwait(false);
        var gastos = await db.ExecuteScalarAsync<long>(sqlTotalPorTipo, (int)TipoTransaccion.Gasto).ConfigureAwait(false);
        var apartados = await db.ExecuteScalarAsync<long>(
            "SELECT COALESCE(SUM(SaldoCentavos), 0) FROM Apartados").ConfigureAwait(false);

        // Las fechas se guardan como ticks (opción por defecto de sqlite-net), así que comparamos ticks.
        var ingresosMes = await db.ExecuteScalarAsync<long>(
            sqlTotalPorTipoEnRango, (int)TipoTransaccion.Ingreso, inicioMes.Ticks, inicioMesSiguiente.Ticks).ConfigureAwait(false);
        var gastosMes = await db.ExecuteScalarAsync<long>(
            sqlTotalPorTipoEnRango, (int)TipoTransaccion.Gasto, inicioMes.Ticks, inicioMesSiguiente.Ticks).ConfigureAwait(false);

        var deudaPendiente = await db.ExecuteScalarAsync<long>(
            "SELECT COALESCE(SUM(MontoTotalCentavos - PagadoCentavos), 0) FROM Deudas WHERE PagadoCentavos < MontoTotalCentavos").ConfigureAwait(false);
        var deudasActivas = await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Deudas WHERE PagadoCentavos < MontoTotalCentavos").ConfigureAwait(false);

        return new ResumenFinanciero(
            IngresosTotales: Dinero.DeCentavos(ingresos),
            GastosTotales: Dinero.DeCentavos(gastos),
            TotalEnApartados: Dinero.DeCentavos(apartados),
            IngresosMes: Dinero.DeCentavos(ingresosMes),
            GastosMes: Dinero.DeCentavos(gastosMes),
            DeudaPendiente: Dinero.DeCentavos(deudaPendiente),
            DeudasActivas: deudasActivas);
    }

    public async Task<decimal> ObtenerSaldoDisponibleAsync()
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        var centavos = await db.ExecuteScalarAsync<long>(SqlSaldoDisponible).ConfigureAwait(false);
        return Dinero.DeCentavos(centavos);
    }

    private static long SaldoDisponibleCentavos(SQLiteConnection conn) =>
        conn.ExecuteScalar<long>(SqlSaldoDisponible);

    // =====================================================================
    // Transacciones
    // =====================================================================

    public async Task<List<Transaccion>> ObtenerTransaccionesAsync(TipoTransaccion? tipo = null, int? limite = null)
    {
        var db = await ConexionAsync().ConfigureAwait(false);

        var sql = "SELECT * FROM Transacciones";
        var parametros = new List<object>();

        if (tipo is { } t)
        {
            sql += " WHERE Tipo = ?";
            parametros.Add((int)t);
        }

        sql += " ORDER BY Fecha DESC, Id DESC";

        if (limite is { } n and > 0)
        {
            sql += " LIMIT ?";
            parametros.Add(n);
        }

        return await db.QueryAsync<Transaccion>(sql, parametros.ToArray()).ConfigureAwait(false);
    }

    public async Task<Transaccion> AgregarTransaccionAsync(
        TipoTransaccion tipo, decimal monto, string categoria, DateTime fecha, string? nota)
    {
        var centavos = ValidarMonto(monto);

        if (!Enum.IsDefined(tipo))
            throw new ReglaNegocioException("Elige si el movimiento es un ingreso o un gasto.");

        if (string.IsNullOrWhiteSpace(categoria))
            throw new ReglaNegocioException("Elige una categoría.");

        categoria = categoria.Trim();
        if (categoria == Categorias.AbonoDeuda)
            throw new ReglaNegocioException("Los abonos a deuda se registran desde la sección Deudas.");

        if (!Categorias.EsValida(tipo, categoria))
            throw new ReglaNegocioException(
                $"La categoría \"{categoria}\" no corresponde a un {(tipo == TipoTransaccion.Ingreso ? "ingreso" : "gasto")}.");

        var transaccion = new Transaccion
        {
            Tipo = tipo,
            MontoCentavos = centavos,
            Categoria = categoria,
            Fecha = fecha.Date,
            Nota = LimpiarNota(nota),
            DeudaId = null,
            CreadoEn = DateTime.Now
        };

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.InsertAsync(transaccion).ConfigureAwait(false);
        return transaccion;
    }

    public async Task EliminarTransaccionAsync(int id)
    {
        var db = await ConexionAsync().ConfigureAwait(false);

        await db.RunInTransactionAsync(conn =>
        {
            var transaccion = conn.Find<Transaccion>(id)
                ?? throw new ReglaNegocioException("Este movimiento ya no existe.");

            if (transaccion.DeudaId is { } deudaId && conn.Find<Deuda>(deudaId) is { } deuda)
            {
                // Revertimos el abono. Nunca bajamos de lo que ya estaba pagado al registrar la deuda.
                deuda.PagadoCentavos = Math.Max(deuda.PagadoInicialCentavos, deuda.PagadoCentavos - transaccion.MontoCentavos);
                if (deuda.PagadoCentavos < deuda.MontoTotalCentavos)
                    deuda.LiquidadaEn = null;
                conn.Update(deuda);
            }

            conn.Delete<Transaccion>(id);
        }).ConfigureAwait(false);
    }

    // =====================================================================
    // Apartados
    // =====================================================================

    public async Task<List<Apartado>> ObtenerApartadosAsync()
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        return await db.QueryAsync<Apartado>("SELECT * FROM Apartados ORDER BY CreadoEn, Id").ConfigureAwait(false);
    }

    public async Task<Apartado?> ObtenerApartadoAsync(int id)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        return await db.FindAsync<Apartado>(id).ConfigureAwait(false);
    }

    public async Task<Apartado> CrearApartadoAsync(string nombre, decimal meta)
    {
        nombre = ValidarTexto(nombre, LargoNombreApartado, "El nombre del apartado");
        var metaCentavos = ValidarMonto(meta, "La meta");

        var apartado = new Apartado
        {
            Nombre = nombre,
            MetaCentavos = metaCentavos,
            SaldoCentavos = 0,
            CreadoEn = DateTime.Now
        };

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            ValidarNombreApartadoUnico(conn, nombre, idExcluido: null);
            conn.Insert(apartado);
        }).ConfigureAwait(false);

        return apartado;
    }

    public async Task<Apartado> ActualizarApartadoAsync(int id, string nombre, decimal meta)
    {
        nombre = ValidarTexto(nombre, LargoNombreApartado, "El nombre del apartado");
        var metaCentavos = ValidarMonto(meta, "La meta");
        Apartado? resultado = null;

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            var apartado = conn.Find<Apartado>(id)
                ?? throw new ReglaNegocioException("Este apartado ya no existe.");

            ValidarNombreApartadoUnico(conn, nombre, idExcluido: id);

            apartado.Nombre = nombre;
            apartado.MetaCentavos = metaCentavos;
            conn.Update(apartado);
            resultado = apartado;
        }).ConfigureAwait(false);

        return resultado!;
    }

    public async Task EliminarApartadoAsync(int id)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            if (conn.Find<Apartado>(id) is null)
                throw new ReglaNegocioException("Este apartado ya no existe.");

            conn.Execute("DELETE FROM MovimientosApartado WHERE ApartadoId = ?", id);
            conn.Delete<Apartado>(id);
        }).ConfigureAwait(false);
    }

    public async Task<Apartado> AbonarApartadoAsync(int id, decimal monto, string? nota = null)
    {
        var centavos = ValidarMonto(monto);
        var notaLimpia = LimpiarNota(nota);
        Apartado? resultado = null;

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            var apartado = conn.Find<Apartado>(id)
                ?? throw new ReglaNegocioException("Este apartado ya no existe.");

            // El saldo se lee dentro de la transacción para que nadie lo cambie entre la validación y la escritura.
            var disponible = SaldoDisponibleCentavos(conn);
            if (centavos > disponible)
            {
                throw new ReglaNegocioException(disponible <= 0
                    ? "No tienes saldo disponible para abonar a este apartado."
                    : $"No tienes saldo disponible suficiente. Disponible: {Dinero.Formatear(disponible)}.");
            }

            apartado.SaldoCentavos += centavos;
            conn.Update(apartado);
            conn.Insert(new MovimientoApartado
            {
                ApartadoId = id,
                Tipo = TipoMovimientoApartado.Abono,
                MontoCentavos = centavos,
                Fecha = DateTime.Now,
                Nota = notaLimpia
            });
            resultado = apartado;
        }).ConfigureAwait(false);

        return resultado!;
    }

    public async Task<Apartado> RetirarApartadoAsync(int id, decimal monto, string? nota = null)
    {
        var centavos = ValidarMonto(monto);
        var notaLimpia = LimpiarNota(nota);
        Apartado? resultado = null;

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            var apartado = conn.Find<Apartado>(id)
                ?? throw new ReglaNegocioException("Este apartado ya no existe.");

            if (centavos > apartado.SaldoCentavos)
            {
                throw new ReglaNegocioException(apartado.SaldoCentavos <= 0
                    ? $"El apartado \"{apartado.Nombre}\" está vacío."
                    : $"Solo puedes retirar hasta {Dinero.Formatear(apartado.SaldoCentavos)} de \"{apartado.Nombre}\".");
            }

            apartado.SaldoCentavos -= centavos;
            conn.Update(apartado);
            conn.Insert(new MovimientoApartado
            {
                ApartadoId = id,
                Tipo = TipoMovimientoApartado.Retiro,
                MontoCentavos = centavos,
                Fecha = DateTime.Now,
                Nota = notaLimpia
            });
            resultado = apartado;
        }).ConfigureAwait(false);

        return resultado!;
    }

    public async Task<List<MovimientoApartado>> ObtenerMovimientosApartadoAsync(int apartadoId)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        return await db.QueryAsync<MovimientoApartado>(
            "SELECT * FROM MovimientosApartado WHERE ApartadoId = ? ORDER BY Fecha DESC, Id DESC", apartadoId).ConfigureAwait(false);
    }

    private static void ValidarNombreApartadoUnico(SQLiteConnection conn, string nombre, int? idExcluido)
    {
        var existe = conn.Table<Apartado>()
            .ToList()
            .Any(a => a.Id != idExcluido && string.Equals(a.Nombre, nombre, StringComparison.CurrentCultureIgnoreCase));

        if (existe)
            throw new ReglaNegocioException($"Ya tienes un apartado llamado \"{nombre}\".");
    }

    // =====================================================================
    // Deudas
    // =====================================================================

    public async Task<List<Deuda>> ObtenerDeudasAsync()
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        var deudas = await db.Table<Deuda>().ToListAsync().ConfigureAwait(false);

        return deudas
            .OrderBy(d => d.EstaLiquidada)                                                  // pendientes primero
            .ThenBy(d => d.EstaLiquidada ? DateTime.MaxValue : d.FechaLimite ?? DateTime.MaxValue) // la más urgente arriba
            .ThenByDescending(d => d.LiquidadaEn ?? DateTime.MinValue)                       // liquidadas: la más reciente arriba
            .ThenBy(d => d.Acreedor, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<Deuda?> ObtenerDeudaAsync(int id)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        return await db.FindAsync<Deuda>(id).ConfigureAwait(false);
    }

    public async Task<Deuda> CrearDeudaAsync(
        string acreedor, decimal montoTotal, decimal pagadoInicial, DateTime? fechaLimite, string? nota)
    {
        acreedor = ValidarTexto(acreedor, LargoAcreedor, "El acreedor o concepto");
        var totalCentavos = ValidarMonto(montoTotal, "El monto total");

        if (pagadoInicial < 0m)
            throw new ReglaNegocioException("Lo pagado hasta ahora no puede ser negativo.");

        var pagadoCentavos = Dinero.ACentavos(pagadoInicial);
        if (pagadoCentavos > totalCentavos)
            throw new ReglaNegocioException("Lo pagado hasta ahora no puede ser mayor que el monto total.");

        var ahora = DateTime.Now;
        var deuda = new Deuda
        {
            Acreedor = acreedor,
            MontoTotalCentavos = totalCentavos,
            PagadoInicialCentavos = pagadoCentavos,
            PagadoCentavos = pagadoCentavos,
            FechaLimite = fechaLimite?.Date,
            Nota = LimpiarNota(nota),
            CreadoEn = ahora,
            LiquidadaEn = pagadoCentavos >= totalCentavos ? ahora : null
        };

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.InsertAsync(deuda).ConfigureAwait(false);
        return deuda;
    }

    public async Task EliminarDeudaAsync(int id)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            if (conn.Find<Deuda>(id) is null)
                throw new ReglaNegocioException("Esta deuda ya no existe.");

            // Los abonos se quedan en el historial como gastos (el dinero sí salió de tu bolsillo).
            conn.Execute("UPDATE Transacciones SET DeudaId = NULL WHERE DeudaId = ?", id);
            conn.Delete<Deuda>(id);
        }).ConfigureAwait(false);
    }

    public async Task<Transaccion> AbonarDeudaAsync(int deudaId, decimal monto, DateTime fecha, string? nota = null)
    {
        var centavos = ValidarMonto(monto, "El abono");
        var notaLimpia = LimpiarNota(nota);
        Transaccion? resultado = null;

        var db = await ConexionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(conn =>
        {
            var deuda = conn.Find<Deuda>(deudaId)
                ?? throw new ReglaNegocioException("Esta deuda ya no existe.");

            var pendiente = deuda.PendienteCentavos;
            if (pendiente <= 0)
                throw new ReglaNegocioException($"La deuda \"{deuda.Acreedor}\" ya está liquidada.");

            if (centavos > pendiente)
                throw new ReglaNegocioException(
                    $"El abono ({Dinero.Formatear(centavos)}) supera el saldo pendiente ({Dinero.Formatear(pendiente)}).");

            var ahora = DateTime.Now;
            var transaccion = new Transaccion
            {
                Tipo = TipoTransaccion.Gasto,
                MontoCentavos = centavos,
                Categoria = Categorias.AbonoDeuda,
                Fecha = fecha.Date,
                Nota = notaLimpia ?? LimpiarNota($"Abono a {deuda.Acreedor}"),
                DeudaId = deuda.Id,
                CreadoEn = ahora
            };
            conn.Insert(transaccion);

            deuda.PagadoCentavos += centavos;
            if (deuda.PagadoCentavos >= deuda.MontoTotalCentavos)
                deuda.LiquidadaEn = ahora;
            conn.Update(deuda);

            resultado = transaccion;
        }).ConfigureAwait(false);

        return resultado!;
    }

    public async Task<List<Transaccion>> ObtenerAbonosDeudaAsync(int deudaId)
    {
        var db = await ConexionAsync().ConfigureAwait(false);
        return await db.QueryAsync<Transaccion>(
            "SELECT * FROM Transacciones WHERE DeudaId = ? ORDER BY Fecha DESC, Id DESC", deudaId).ConfigureAwait(false);
    }

    // =====================================================================
    // Validaciones
    // =====================================================================

    private static long ValidarMonto(decimal monto, string campo = "El monto")
    {
        if (monto <= 0m)
            throw new ReglaNegocioException($"{campo} debe ser mayor que cero.");

        if (monto > Dinero.MontoMaximo)
            throw new ReglaNegocioException($"{campo} no puede ser mayor que {Dinero.Formatear(Dinero.MontoMaximo)}.");

        var centavos = Dinero.ACentavos(monto);
        if (centavos <= 0)
            throw new ReglaNegocioException($"{campo} debe ser de al menos $0.01.");

        return centavos;
    }

    private static string ValidarTexto(string? texto, int largoMaximo, string campo)
    {
        var limpio = texto?.Trim() ?? string.Empty;

        if (limpio.Length == 0)
            throw new ReglaNegocioException($"{campo} es obligatorio.");

        if (limpio.Length > largoMaximo)
            throw new ReglaNegocioException($"{campo} no puede tener más de {largoMaximo} caracteres.");

        return limpio;
    }

    private static string? LimpiarNota(string? nota)
    {
        if (string.IsNullOrWhiteSpace(nota))
            return null;

        var limpia = nota.Trim();
        return limpia.Length > LargoNota ? limpia[..LargoNota] : limpia;
    }
}
