// Utilidades/Fechas.cs
// Las fechas con el formato del contrato
// BD guarda las fechas en UTC, igual que MongoDB.
// Al responder se escriben como texto, con el mismo formato que usaba Express: "2026-11-30T15:04:05.123Z"
using System.Globalization;

public static class Fechas
{
    // La hora actual en UTC: la que se guarda en CreatedAt, UpdatedAt, JoinedAt...
    public static DateTime Ahora()
    {
        return DateTime.UtcNow;
    }

    // Fecha y hora: "2026-11-30T15:04:05.123Z" (la Z indica que es UTC)
    public static string Iso(DateTime fecha)
    {
        return fecha.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }

    // Igual, pero la fecha puede faltar (por ejemplo, decidedAt de una solicitud pendiente)
    public static string? Iso(DateTime? fecha)
    {
        if (fecha == null)
        {
            return null;
        }
        return Iso(fecha.Value);
    }

    // Fecha sin hora: "2026-11-30" (las fechas de los proyectos)
    public static string? SinHora(DateOnly? fecha)
    {
        if (fecha == null)
        {
            return null;
        }
        return fecha.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
