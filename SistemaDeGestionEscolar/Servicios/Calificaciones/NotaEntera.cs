using System.Globalization;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Calificaciones;

public static class NotaEntera
{
    public static int Validar(string? texto)
    {
        if (!int.TryParse(texto?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var nota)
            || nota is < 1 or > 100)
            throw new ErrorNegocio("La nota debe ser un número entero entre 1 y 100.");
        return nota;
    }
}
