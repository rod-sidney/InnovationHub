// Dtos/IniciativaDtos.cs
// Lo que entra y lo que sale en las rutas de las iniciativas y del equipo
using System.Text.Json.Serialization;

// SALE: el resumen de una iniciativa (sección 4.5 del contrato): cada elemento del catálogo.
// Es un record con propiedades { get; set; } (no posicional) porque el detalle hereda de él:
// DetalleIniciativaDto tiene todos estos campos y otros más, sin escribirlos dos veces, y
// Representaciones llena los campos uno por uno
public record ResumenIniciativaDto
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Category { get; set; } = "";
    public string Summary { get; set; } = "";
    public List<string> Tags { get; set; } = new List<string>();
    public string Visibility { get; set; } = "";
    public string Status { get; set; } = "";
    public List<CompetenciaDto> Skills { get; set; } = new List<CompetenciaDto>();
    public UsuarioCortoDto Owner { get; set; } = null!;
    public int MemberCount { get; set; }
    public int MemberLimit { get; set; }
    public int AvailableSlots { get; set; }
    public string? Image { get; set; }
    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";
    public string Access { get; set; } = "summary";

    // Solo en GET /api/initiatives/{id} (sección 4.7). En las demás respuestas es null y no aparece.
    // JsonPropertyOrder(2): va al final del JSON, después de los campos del detalle
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyOrder(2)]
    public VistaDto? Viewer { get; set; }
}

// SALE: el detalle completo (sección 4.6): el resumen con "access": "full" y estos campos más.
// JsonPropertyOrder(1): en el JSON van después de los campos del resumen (como en el contrato)
public record DetalleIniciativaDto : ResumenIniciativaDto
{
    [JsonPropertyOrder(1)] public string Description { get; set; } = "";
    [JsonPropertyOrder(1)] public string Problem { get; set; } = "";
    [JsonPropertyOrder(1)] public string Beneficiaries { get; set; } = "";
    [JsonPropertyOrder(1)] public List<MiembroDto> Members { get; set; } = new List<MiembroDto>();
    [JsonPropertyOrder(1)] public string? ProjectId { get; set; }
}

// SALE: la relación de quien consulta con la iniciativa (sección 4.7)
public record VistaDto(bool IsOwner, bool IsMember, string? PendingRequestId);

// SALE: un integrante del equipo (sección 4.8), con su carrera y sus competencias
public record UsuarioDelEquipoDto(string Id, string FullName, string? Photo, string Career,
    List<CompetenciaDelUsuarioDto> Skills);
public record MiembroDto(UsuarioDelEquipoDto User, string Role, string JoinedAt, bool IsOwner);

// SALE: la respuesta de DELETE /api/initiatives/{id} cuando la iniciativa se archiva
public record ResultadoArchivoDto(string Result, DetalleIniciativaDto Initiative);

// ENTRA: los filtros de GET /api/initiatives, ya validados (null o "" = sin ese filtro)
public record ConsultaIniciativasDto(string Q, string? Type, string? Category, int? Skill, string? Status,
    string? Visibility, int? Owner, int? Member, bool Available, Paginacion Paginacion);

// ENTRA: los filtros de GET /api/initiatives/{id}/members (null o "" = sin ese filtro)
public record ConsultaEquipoDto(int? Skill, string Role);

// ENTRA: el cuerpo de POST /api/initiatives y de PUT /api/initiatives/{id}, ya validado.
// Solo los campos editables: el propietario, el estado y el equipo no vienen del cliente
public record DatosIniciativaDto(string Title, string Type, string Category, string Summary, string Description,
    string Problem, string Beneficiaries, List<string> Tags, string Visibility, List<int> Skills, int MemberLimit,
    string? Image);
