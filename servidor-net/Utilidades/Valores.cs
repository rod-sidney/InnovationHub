// Utilidades/Valores.cs
// Valores controlados del contrato (sección 2)
// Es valores.js del servidor de Express: cada lista existe en un solo lugar y la usan las validaciones
// La base de datos tiene las mismas listas en sus restricciones CHECK.
public static class Valores
{
    public static readonly string[] TiposIniciativa = { "idea", "need", "challenge" };

    public static readonly string[] Categorias =
    {
        "technology", "education", "sustainability", "social_impact",
        "business", "health", "culture", "other"
    };

    public static readonly string[] Visibilidades = { "public", "institutional", "restricted", "private" };

    public static readonly string[] EstadosIniciativa = { "draft", "published", "team_building", "converted", "archived" };

    public static readonly string[] EstadosSolicitud = { "pending", "accepted", "rejected", "cancelled" };

    public static readonly string[] EstadosProyecto = { "planning", "in_progress", "paused", "finished", "archived" };

    public static readonly string[] TiposMiembro = { "student", "teacher", "staff" };

    public static readonly string[] Disponibilidades = { "low", "medium", "high" };

    public static readonly string[] Niveles = { "basic", "intermediate", "advanced" };
}
