// Dtos/CompetenciaDtos.cs
// Lo que entra y lo que sale en las rutas del catálogo de competencias

// SALE: una competencia del catálogo (sección 4.3 del contrato)
public record CompetenciaDto(string Id, string Name, string Category);

// SALE: una competencia del perfil, con su nivel: { "skill": { ... }, "level": "advanced" }
public record CompetenciaDelUsuarioDto(CompetenciaDto Skill, string Level);

// ENTRA: los filtros de GET /api/skills
public record ConsultaCompetenciasDto(string Q, string Category);

// ENTRA: el cuerpo de POST /api/skills
public record CrearCompetenciaDto(string Name, string Category);
