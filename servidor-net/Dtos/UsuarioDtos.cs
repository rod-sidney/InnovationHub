// Dtos/UsuarioDtos.cs
// Lo que sale cuando una respuesta incluye a un usuario
using System.Text.Json.Serialization;

// SALE: el perfil (sección 4.2 del contrato).
// Email es null cuando el perfil no es de quien hace la petición; [JsonIgnore(... WhenWritingNull)] hace que en ese caso el campo no aparezca en el JSON
public record UsuarioDto(
    string Id,
    string FirstName,
    string LastName,
    string SecondLastName,
    string FullName,
    string MemberType,
    string Role,
    string Career,
    string Description,
    List<CompetenciaDelUsuarioDto> Skills,
    List<string> Interests,
    string? Availability,
    string Portfolio,
    string? Photo,
    string Status,
    string CreatedAt,
    string UpdatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Email);

// SALE: la referencia corta a un usuario (sección 4.1)
public record UsuarioCortoDto(string Id, string FullName, string? Photo);
