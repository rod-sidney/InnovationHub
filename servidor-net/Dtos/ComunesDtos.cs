// Dtos/ComunesDtos.cs
// Los DTO que comparten todas las rutas
// Un record posicional crea las propiedades a partir de los parámetros.
// Al convertirlo a JSON, ASP.NET Core escribe los nombres en camelCase

// Un campo inválido: { "field": "title", "message": "Falta el título." }
public record DetalleError(string Field, string Message);

// El error uniforme del contrato: { "error": { "status", "code", "message", "details" } }
public record ErrorDto(int Status, string Code, string Message, List<DetalleError> Details);
public record RespuestaErrorDto(ErrorDto Error);

// GET /api/health
public record SaludDto(string Status);

// El sobre de los listados paginados: { data, page, size, total, totalPages }
// La T es el tipo de cada elemento de la lista (como en List<T>): PaginaDto<UsuarioDto>, etc.
public record PaginaDto<T>(List<T> Data, int Page, int Size, int Total, int TotalPages);