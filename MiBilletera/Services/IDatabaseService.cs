using MiBilletera.Models;

namespace MiBilletera.Services;

/// <summary>
/// Acceso a datos y reglas de negocio de MiBilletera.
/// Los métodos lanzan <see cref="Helpers.ReglaNegocioException"/> cuando una operación viola una regla;
/// su mensaje está pensado para mostrarse tal cual al usuario.
/// </summary>
public interface IDatabaseService
{
    // ---------- Resumen ----------

    /// <summary>Totales del dashboard. "El mes" es el mes calendario de <paramref name="referencia"/> (hoy por defecto).</summary>
    Task<ResumenFinanciero> ObtenerResumenAsync(DateTime? referencia = null);

    /// <summary>SaldoDisponible = ΣIngresos − ΣGastos − ΣApartados.Saldo (calculado, nunca guardado).</summary>
    Task<decimal> ObtenerSaldoDisponibleAsync();

    // ---------- Transacciones (ingresos y gastos) ----------

    /// <summary>Movimientos ordenados del más reciente al más antiguo. <paramref name="tipo"/> null = todos.</summary>
    Task<List<Transaccion>> ObtenerTransaccionesAsync(TipoTransaccion? tipo = null, int? limite = null);

    /// <summary>
    /// Registra un ingreso o gasto manual. Valida monto &gt; 0 y que la categoría corresponda al tipo.
    /// No permite crear abonos a deuda (usa <see cref="AbonarDeudaAsync"/>).
    /// </summary>
    Task<Transaccion> AgregarTransaccionAsync(TipoTransaccion tipo, decimal monto, string categoria, DateTime fecha, string? nota);

    /// <summary>Elimina un movimiento. Si era un abono a deuda, revierte ese abono en la deuda.</summary>
    Task EliminarTransaccionAsync(int id);

    // ---------- Apartados ----------

    Task<List<Apartado>> ObtenerApartadosAsync();

    Task<Apartado?> ObtenerApartadoAsync(int id);

    /// <summary>Crea un apartado con saldo 0. Nombre obligatorio y único; meta &gt; 0.</summary>
    Task<Apartado> CrearApartadoAsync(string nombre, decimal meta);

    /// <summary>Cambia nombre y meta. El saldo no cambia.</summary>
    Task<Apartado> ActualizarApartadoAsync(int id, string nombre, decimal meta);

    /// <summary>Elimina el apartado y su historial. Su saldo vuelve automáticamente al saldo disponible.</summary>
    Task EliminarApartadoAsync(int id);

    /// <summary>Mueve dinero del saldo disponible al apartado. Requiere monto ≤ saldo disponible.</summary>
    Task<Apartado> AbonarApartadoAsync(int id, decimal monto, string? nota = null);

    /// <summary>Devuelve dinero del apartado al saldo disponible. Requiere monto ≤ saldo del apartado.</summary>
    Task<Apartado> RetirarApartadoAsync(int id, decimal monto, string? nota = null);

    Task<List<MovimientoApartado>> ObtenerMovimientosApartadoAsync(int apartadoId);

    // ---------- Deudas ----------

    /// <summary>Todas las deudas: primero las pendientes (por fecha límite), luego las liquidadas.</summary>
    Task<List<Deuda>> ObtenerDeudasAsync();

    Task<Deuda?> ObtenerDeudaAsync(int id);

    /// <summary>
    /// Registra una deuda. Total &gt; 0 y 0 ≤ pagado inicial ≤ total.
    /// El pagado inicial es histórico y NO genera un gasto.
    /// </summary>
    Task<Deuda> CrearDeudaAsync(string acreedor, decimal montoTotal, decimal pagadoInicial, DateTime? fechaLimite, string? nota);

    /// <summary>
    /// Elimina la deuda. Los abonos ya registrados se conservan como gastos normales
    /// (el dinero sí salió), pero dejan de estar ligados a la deuda.
    /// </summary>
    Task EliminarDeudaAsync(int id);

    /// <summary>
    /// Registra un abono: crea un Gasto con categoría "Abono a deuda" ligado a la deuda y aumenta lo pagado,
    /// todo en una sola transacción de base de datos. Requiere 0 &lt; monto ≤ saldo pendiente.
    /// </summary>
    Task<Transaccion> AbonarDeudaAsync(int deudaId, decimal monto, DateTime fecha, string? nota = null);

    /// <summary>Abonos registrados en la app para una deuda, del más reciente al más antiguo.</summary>
    Task<List<Transaccion>> ObtenerAbonosDeudaAsync(int deudaId);
}
