// Dtos/AutenticacionDtos.cs
// Lo que entra y lo que sale en el registro y el inicio de sesión

// ENTRA: nombre y apellidos ya validados (los usan el registro y el perfil)
public record NombresDto(string FirstName, string LastName, string SecondLastName);

// ENTRA: el cuerpo de POST /api/auth/register, ya validado
public record RegistroDto(NombresDto Nombres, string Email, string Password, string MemberType, string Career,
    string? Photo);

// ENTRA: el cuerpo de POST /api/auth/login, ya validado
public record InicioSesionDto(string Email, string Password);

// SALE: la respuesta del registro y del inicio de sesión: { "token": "...", "user": { ... } }
public record SesionDto(string Token, UsuarioDto User);
