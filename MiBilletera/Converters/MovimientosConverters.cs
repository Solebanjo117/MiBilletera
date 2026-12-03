namespace MiBilletera.Converters;

/// <summary>
/// Fechas en español con un formato fijo ("02 dic 2026", "Lunes 30 de noviembre", "Diciembre 2026").
/// No dependemos de los datos de cultura del dispositivo porque cada plataforma
/// abrevia los meses distinto (por ejemplo "dic." con punto).
/// </summary>
public static class FechasMovimientos
{
    private static readonly string[] MesesLargos =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    ];

    private static readonly string[] MesesCortos =
    [
        "ene", "feb", "mar", "abr", "may", "jun",
        "jul", "ago", "sep", "oct", "nov", "dic"
    ];

    // DayOfWeek empieza en domingo (0).
    private static readonly string[] DiasSemana =
    [
        "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"
    ];

    /// <summary>Por ejemplo "02 dic 2026".</summary>
    public static string Corta(DateTime fecha) =>
        $"{fecha.Day:00} {MesesCortos[fecha.Month - 1]} {fecha.Year}";

    /// <summary>Por ejemplo "Diciembre 2026".</summary>
    public static string MesYAnio(DateTime fecha) =>
        Capitalizar($"{Mes(fecha)} {fecha.Year}");

    /// <summary>Nombre del mes en minúscula, por ejemplo "diciembre".</summary>
    public static string Mes(DateTime fecha) => MesesLargos[fecha.Month - 1];

    /// <summary>
    /// Encabezado de un día en el historial: "Hoy", "Ayer", "Lunes 30 de noviembre"
    /// (con el año si no es el año en curso).
    /// </summary>
    public static string Dia(DateTime fecha, DateTime hoy)
    {
        var dia = fecha.Date;
        if (dia == hoy.Date)
            return "Hoy";
        if (dia == hoy.Date.AddDays(-1))
            return "Ayer";

        var texto = $"{DiasSemana[(int)dia.DayOfWeek]} {dia.Day} de {Mes(dia)}";
        if (dia.Year != hoy.Year)
            texto += $" de {dia.Year}";

        return Capitalizar(texto);
    }

    /// <summary>Fecha breve para una fila: "Hoy", "Ayer", "30 nov" (o "30 nov 2025" si es de otro año).</summary>
    public static string Relativa(DateTime fecha, DateTime hoy)
    {
        var dia = fecha.Date;
        if (dia == hoy.Date)
            return "Hoy";
        if (dia == hoy.Date.AddDays(-1))
            return "Ayer";

        var texto = $"{dia.Day} {MesesCortos[dia.Month - 1]}";
        return dia.Year == hoy.Year ? texto : $"{texto} {dia.Year}";
    }

    private static string Capitalizar(string texto) =>
        texto.Length == 0 ? texto : char.ToUpperInvariant(texto[0]) + texto[1..];
}
