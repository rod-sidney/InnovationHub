// Servicios/Visibilidad.cs
// Reglas de visibilidad de las iniciativas (sección 3 del contrato)
// Es visibilidad.js del servidor de Express.
// Las consultas de iniciativas, equipos y proyectos pasan por estas funciones: la API decide qué puede ver cada usuario, sin importar qué botones muestre u oculte el cliente.
// Las funciones que reciben una iniciativa necesitan que traiga sus Members.
public static class Visibilidad
{
    public static bool EsPropietario(Iniciativa iniciativa, Usuario? usuario)
    {
        return usuario != null && iniciativa.OwnerId == usuario.Id;
    }

    // El propietario también está en el equipo. Solo cuentan los integrantes actuales (sin RemovedAt)
    public static bool EsMiembro(Iniciativa iniciativa, Usuario? usuario)
    {
        return usuario != null && iniciativa.Members.Any(m => m.RemovedAt == null && m.UserId == usuario.Id);
    }

    // Devuelve "full" (ve todo), "summary" (solo el resumen) o null (no la puede ver)
    public static string? NivelDeAcceso(Iniciativa iniciativa, Usuario? usuario)
    {
        // El equipo (propietario incluido) siempre ve su iniciativa completa
        if (EsMiembro(iniciativa, usuario))
        {
            return "full";
        }

        switch (iniciativa.Visibility)
        {
            case "public":
                return "full";
            case "institutional":
                return usuario != null ? "full" : null;
            case "restricted":
                return usuario != null ? "summary" : null;
            default:        // private: solo el equipo
                return null;
        }
    }

    // Si el usuario no puede ver la iniciativa, responde 401 (sin sesión) o 403 (con sesión).
    // Si la puede ver, devuelve el nivel de acceso
    public static string VerificarQuePuedeVer(Iniciativa iniciativa, Usuario? usuario)
    {
        string? acceso = NivelDeAcceso(iniciativa, usuario);
        if (acceso != null)
        {
            return acceso;
        }

        if (usuario == null)
        {
            throw new ErrorApi(401, "UNAUTHENTICATED", "Inicia sesión para ver esta iniciativa.");
        }
        throw new ErrorApi(403, "FORBIDDEN", "Esta iniciativa es privada: solo su equipo puede verla.");
    }

    // Exige acceso completo (por ejemplo, para ver el equipo). Con acceso de resumen, 403
    public static void VerificarAccesoCompleto(Iniciativa iniciativa, Usuario? usuario)
    {
        string acceso = VerificarQuePuedeVer(iniciativa, usuario);
        if (acceso != "full")
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el equipo de esta iniciativa puede ver esta información.");
        }
    }

    // Las iniciativas que el usuario puede ver en un listado (se agrega como un WHERE a la consulta).
    // Sin sesión: solo las públicas. Con sesión: todas menos las privadas ajenas
    public static IQueryable<Iniciativa> FiltrarVisibles(IQueryable<Iniciativa> consulta, Usuario? usuario)
    {
        if (usuario == null)
        {
            return consulta.Where(i => i.Visibility == "public");
        }

        int id = usuario.Id;
        return consulta.Where(i => i.Visibility == "public" || i.Visibility == "institutional"
            || i.Visibility == "restricted"
            || i.Members.Any(m => m.RemovedAt == null && m.UserId == id));
    }

    // Los proyectos que el usuario puede ver: un proyecto se ve solo si se ve completa su iniciativa
    // de origen. Sin sesión: los de iniciativas públicas. Con sesión: públicas, institucionales y
    // aquellas de cuyo equipo forma parte
    public static IQueryable<Proyecto> FiltrarProyectosVisibles(IQueryable<Proyecto> consulta, Usuario? usuario)
    {
        if (usuario == null)
        {
            return consulta.Where(p => p.Initiative.Visibility == "public");
        }

        int id = usuario.Id;
        return consulta.Where(p => p.Initiative.Visibility == "public" || p.Initiative.Visibility == "institutional"
            || p.Initiative.Members.Any(m => m.RemovedAt == null && m.UserId == id));
    }
}
