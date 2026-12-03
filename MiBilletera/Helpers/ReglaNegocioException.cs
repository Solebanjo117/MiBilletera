namespace MiBilletera.Helpers;

/// <summary>
/// Error esperado que viola una regla de negocio (por ejemplo, abonar más de lo disponible).
/// Su mensaje está escrito para mostrarse directamente al usuario.
/// </summary>
public sealed class ReglaNegocioException(string mensaje) : Exception(mensaje);
