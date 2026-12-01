// Utilidades/Representaciones.cs
// Convierte las entidades en los objetos que define el contrato (sección 4).
// Es representaciones.js del servidor de Express.
// Cada objeto se arma campo por campo: así nunca sale un dato interno por accidente, como el hash
// de la contraseña. Los identificadores salen como texto ("7") y las fechas, con el formato ISO.
public static class Representaciones
{
    // Competencia del catálogo (sección 4.3)
    public static CompetenciaDto ACompetencia(Competencia competencia)
    {
        return new CompetenciaDto(competencia.Id.ToString(), competencia.Name, competencia.Category);
    }

    // "Carla Montero Ruiz": nombre y apellidos, sin espacios de más si falta el segundo apellido
    public static string NombreCompleto(Usuario usuario)
    {
        List<string> partes = new List<string> { usuario.FirstName, usuario.LastName, usuario.SecondLastName ?? "" };
        return string.Join(" ", partes.Where(parte => parte != ""));
    }

    // Competencias del perfil con el nombre del catálogo (la consulta debe incluir Skills y Skill)
    private static List<CompetenciaDelUsuarioDto> ACompetenciasDelUsuario(List<CompetenciaDeUsuario> competencias)
    {
        return competencias
            .Select(competencia => new CompetenciaDelUsuarioDto(ACompetencia(competencia.Skill), competencia.Level))
            .ToList();
    }

    // Perfil de un usuario (sección 4.2). El correo solo se incluye cuando el perfil es de quien hace
    // la petición; el hash de la contraseña no se incluye nunca. Los textos opcionales vacíos salen
    // como "" (igual que en Express) y no como null
    public static UsuarioDto AUsuario(Usuario usuario, bool incluirCorreo = false)
    {
        return new UsuarioDto(
            usuario.Id.ToString(),
            usuario.FirstName,
            usuario.LastName,
            usuario.SecondLastName ?? "",
            NombreCompleto(usuario),
            usuario.MemberType,
            usuario.Role,
            usuario.Career,
            usuario.Description ?? "",
            ACompetenciasDelUsuario(usuario.Skills),
            usuario.Interests.Select(interes => interes.Interest).ToList(),
            usuario.Availability,
            usuario.Portfolio ?? "",
            usuario.Photo,
            usuario.Status,
            Fechas.Iso(usuario.CreatedAt),
            Fechas.Iso(usuario.UpdatedAt),
            incluirCorreo ? usuario.Email : null);
    }

    // Referencia corta a un usuario (sección 4.1), por ejemplo el propietario de una iniciativa
    public static UsuarioCortoDto AUsuarioCorto(Usuario usuario)
    {
        string? foto = string.IsNullOrEmpty(usuario.Photo) ? null : usuario.Photo;
        return new UsuarioCortoDto(usuario.Id.ToString(), NombreCompleto(usuario), foto);
    }
}
