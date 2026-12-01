// Datos/InnovationHubContext.cs
// Entrada a DB InnovationHub
// hereda de DbContext y tiene un DbSet por tabla.
// Database First: las tablas las crea basedatos/01-crear-base.sql; EF Core solo las usa.
using Microsoft.EntityFrameworkCore;

public class InnovationHubContext : DbContext
{
    // Recibe las opciones (proveedor SQL Server y cadena de conexión) desde Program.cs
    public InnovationHubContext(DbContextOptions<InnovationHubContext> opciones)
        : base(opciones)
    {
    }

    // Una propiedad por tabla. Cada DbSet se llama igual que su tabla: así EF sabe a cuál ir
    public DbSet<Usuario> Users => Set<Usuario>();
    public DbSet<CompetenciaDeUsuario> UserSkills => Set<CompetenciaDeUsuario>();
    public DbSet<InteresDeUsuario> UserInterests => Set<InteresDeUsuario>();
    public DbSet<Competencia> Skills => Set<Competencia>();
    public DbSet<Iniciativa> Initiatives => Set<Iniciativa>();
    public DbSet<CompetenciaDeIniciativa> InitiativeSkills => Set<CompetenciaDeIniciativa>();
    public DbSet<EtiquetaDeIniciativa> InitiativeTags => Set<EtiquetaDeIniciativa>();
    public DbSet<MiembroDeIniciativa> InitiativeMembers => Set<MiembroDeIniciativa>();
    public DbSet<Solicitud> Requests => Set<Solicitud>();
    public DbSet<Proyecto> Projects => Set<Proyecto>();
    public DbSet<TecnologiaDeProyecto> ProjectTechnologies => Set<TecnologiaDeProyecto>();
    public DbSet<TokenRevocado> RevokedTokens => Set<TokenRevocado>();
}
