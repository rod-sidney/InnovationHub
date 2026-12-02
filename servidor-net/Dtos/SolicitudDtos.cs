// Dtos/SolicitudDtos.cs
// Lo que entra y lo que sale en las rutas de las solicitudes de participación

// SALE: la iniciativa de una solicitud: { "id", "title", "ownerId" }
public record IniciativaDeSolicitudDto(string Id, string Title, string OwnerId);

// SALE: una solicitud de participación (sección 4.9 del contrato)
public record SolicitudDto(string Id, string Status, string Role, string Message, string Availability,
    CompetenciaDto Skill, IniciativaDeSolicitudDto Initiative, UsuarioDelEquipoDto Requester,
    string? ResponseComment, string? DecidedAt, string CreatedAt, string UpdatedAt);

// ENTRA: el cuerpo de POST /api/requests y de PUT /api/requests/{id}, ya validado.
// InitiativeId es null al modificar: la iniciativa de una solicitud no cambia
public record DatosSolicitudDto(int? InitiativeId, string Role, int SkillId, string Availability, string Message);

// ENTRA: los filtros de GET /api/requests/sent (null = sin ese filtro)
public record ConsultaEnviadasDto(string? Status, int? Initiative, Paginacion Paginacion);

// ENTRA: los filtros de GET /api/requests/received (null o "" = sin ese filtro)
public record ConsultaRecibidasDto(int? Initiative, string? Status, int? Skill, string Role, Paginacion Paginacion);

// ENTRA: el cuerpo de PATCH /api/requests/{id}/status
public record CambioDeEstadoDto(string Status, string Comment);
