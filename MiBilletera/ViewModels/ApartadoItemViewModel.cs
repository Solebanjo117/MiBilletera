using MiBilletera.Helpers;
using MiBilletera.Models;

namespace MiBilletera.ViewModels;

/// <summary>
/// Un apartado con sus textos ya preparados para la tarjeta de la lista.
/// Es inmutable: cuando el apartado cambia, <see cref="ApartadosViewModel"/> crea uno nuevo.
/// </summary>
public sealed class ApartadoItemViewModel
{
    public ApartadoItemViewModel(Apartado apartado)
    {
        Apartado = apartado;
        Icono = ElegirIcono(apartado.Nombre);
    }

    /// <summary>El modelo original, por si se necesita algún dato extra.</summary>
    public Apartado Apartado { get; }

    public int Id => Apartado.Id;

    public string Nombre => Apartado.Nombre;

    public decimal Saldo => Apartado.Saldo;

    public decimal Meta => Apartado.Meta;

    public decimal Faltante => Apartado.Faltante;

    /// <summary>Entre 0 y 1, listo para el ProgressBar.</summary>
    public double Progreso => Apartado.Progreso;

    public string ProgresoTexto => Apartado.ProgresoTexto;

    public bool MetaAlcanzada => Apartado.MetaAlcanzada;

    public bool TieneSaldo => Apartado.SaldoCentavos > 0;

    /// <summary>Emoji según el nombre (🏖️ para "Vacaciones", 🏠 para "Renta"...).</summary>
    public string Icono { get; }

    /// <summary>Por ejemplo "$1,200.00 de $5,000.00".</summary>
    public string SaldoDeMeta => $"{Dinero.Formatear(Saldo)} de {Dinero.Formatear(Meta)}";

    /// <summary>Por ejemplo "Faltan $3,800.00".</summary>
    public string FaltanteTexto => $"Faltan {Dinero.Formatear(Faltante)}";

    /// <summary>true si el apartado guardado tiene los mismos datos que se muestran ahora.</summary>
    public bool TieneLosMismosDatos(Apartado otro) =>
        otro.Id == Apartado.Id
        && otro.Nombre == Apartado.Nombre
        && otro.MetaCentavos == Apartado.MetaCentavos
        && otro.SaldoCentavos == Apartado.SaldoCentavos;

    private static string ElegirIcono(string nombre)
    {
        var texto = nombre.ToLowerInvariant();

        if (Contiene(texto, "emergencia", "imprevisto", "urgencia")) return "🚨";
        if (Contiene(texto, "vacaci", "viaje", "playa")) return "🏖️";
        if (Contiene(texto, "renta", "casa", "hogar", "depa", "hipoteca")) return "🏠";
        if (Contiene(texto, "auto", "carro", "coche", "moto")) return "🚗";
        if (Contiene(texto, "escuela", "colegiatura", "estudio", "curso", "universidad")) return "🎓";
        if (Contiene(texto, "regalo", "navidad", "cumple")) return "🎁";
        if (Contiene(texto, "salud", "médico", "medico", "doctor", "dentista")) return "🩺";
        if (Contiene(texto, "celular", "computadora", "laptop", "tecnolog")) return "💻";
        if (Contiene(texto, "boda", "fiesta")) return "💍";
        if (Contiene(texto, "mascota", "perro", "gato")) return "🐾";

        return "🎯";
    }

    private static bool Contiene(string texto, params string[] palabras) =>
        palabras.Any(p => texto.Contains(p, StringComparison.Ordinal));
}
