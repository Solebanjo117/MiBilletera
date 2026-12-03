namespace MiBilletera.Models;

/// <summary>
/// Tipo de un movimiento del historial general.
/// Se guarda en SQLite como entero (0 = Ingreso, 1 = Gasto); no cambies los valores.
/// </summary>
public enum TipoTransaccion
{
    Ingreso = 0,
    Gasto = 1
}

/// <summary>
/// Tipo de un movimiento de dinero entre el saldo disponible y un apartado.
/// </summary>
public enum TipoMovimientoApartado
{
    /// <summary>Dinero que sale del saldo disponible y entra al apartado.</summary>
    Abono = 0,

    /// <summary>Dinero que sale del apartado y vuelve al saldo disponible.</summary>
    Retiro = 1
}
