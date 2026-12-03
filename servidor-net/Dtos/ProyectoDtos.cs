// Dtos/ProyectoDtos.cs
// Lo que entra y lo que sale en las rutas de los proyectos
using System.Text.Json.Serialization;

// SALE: el repositorio de GitHub; el enlace se arma al responder (la base solo guarda dueño y nombre)
public record RepositorioDto(string Owner, string Name, string Url);

// SALE: la iniciativa de origen de un proyecto: { "id", "title", "category", "visibility" }
public record IniciativaDeProyectoDto(string Id, string Title, string Category, string Visibility);

// SALE: el resumen de un proyecto (sección 4.10): cada elemento del listado.
// Es un record con propiedades { get; set; } porque el detalle (ProyectoDto) hereda de él, igual
// que en las iniciativas
public record ResumenProyectoDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Objective { get; set; } = "";
    public string Status { get; set; } = "";
    public List<string> Technologies { get; set; } = new List<string>();
    public string StartDate { get; set; } = "";
    public RepositorioDto? Repository { get; set; }
    public IniciativaDeProyectoDto Initiative { get; set; } = null!;
    public UsuarioCortoDto Owner { get; set; } = null!;
    public int MemberCount { get; set; }
    public string CreatedAt { get; set; } = "";
}

// SALE: el detalle de un proyecto (sección 4.10): el resumen y estos campos más
public record ProyectoDto : ResumenProyectoDto
{
    [JsonPropertyOrder(1)] public string Description { get; set; } = "";
    [JsonPropertyOrder(1)] public string? EstimatedEndDate { get; set; }
    [JsonPropertyOrder(1)] public List<MiembroDto> Members { get; set; } = new List<MiembroDto>();
    [JsonPropertyOrder(1)] public string UpdatedAt { get; set; } = "";
}

// ENTRA: el repositorio que se sacó del enlace https://github.com/propietario/repositorio
public record RepositorioDatosDto(string Owner, string Name);

// ENTRA: el cuerpo de POST /api/projects (con InitiativeId, sin Status) y de PUT /api/projects/{id}
// (sin InitiativeId, con Status), ya validado
public record DatosProyectoDto(int? InitiativeId, string Name, string Objective, string Description,
    List<string> Technologies, DateOnly StartDate, DateOnly? EstimatedEndDate, RepositorioDatosDto? Repository,
    string? Status);

// ENTRA: los filtros de GET /api/projects (null o "" = sin ese filtro)
public record ConsultaProyectosDto(string? Status, string? Category, int? Skill, string Technology, int? Owner,
    string Q, Paginacion Paginacion);
