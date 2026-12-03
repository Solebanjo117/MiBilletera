namespace MiBilletera.Helpers;

public static class Constantes
{
    public const string NombreBaseDatos = "mibilletera.db3";

    /// <summary>Ruta del archivo SQLite dentro de la carpeta privada de la app en cada plataforma.</summary>
    public static string RutaBaseDatos => Path.Combine(FileSystem.AppDataDirectory, NombreBaseDatos);
}
