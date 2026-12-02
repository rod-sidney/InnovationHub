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

    // Los campos del resumen de una iniciativa (sección 4.5). La consulta debe incluir Owner,
    // Skills con su Skill, Tags y Members. memberCount cuenta al propietario
    private static void LlenarResumen(ResumenIniciativaDto resumen, Iniciativa iniciativa)
    {
        int memberCount = iniciativa.Members.Count(m => m.RemovedAt == null);

        resumen.Id = iniciativa.Id.ToString();
        resumen.Title = iniciativa.Title;
        resumen.Type = iniciativa.Type;
        resumen.Category = iniciativa.Category;
        resumen.Summary = iniciativa.Summary;
        resumen.Tags = iniciativa.Tags.Select(etiqueta => etiqueta.Tag).ToList();
        resumen.Visibility = iniciativa.Visibility;
        resumen.Status = iniciativa.Status;
        resumen.Skills = iniciativa.Skills.Select(competencia => ACompetencia(competencia.Skill)).ToList();
        resumen.Owner = AUsuarioCorto(iniciativa.Owner);
        resumen.MemberCount = memberCount;
        resumen.MemberLimit = iniciativa.MemberLimit;
        resumen.AvailableSlots = Math.Max(0, iniciativa.MemberLimit - memberCount);   // nunca negativo
        resumen.Image = iniciativa.Image;
        resumen.CreatedAt = Fechas.Iso(iniciativa.CreatedAt);
        resumen.UpdatedAt = Fechas.Iso(iniciativa.UpdatedAt);
    }

    // Resumen de una iniciativa (sección 4.5)
    public static ResumenIniciativaDto AResumenIniciativa(Iniciativa iniciativa)
    {
        ResumenIniciativaDto resumen = new ResumenIniciativaDto();
        LlenarResumen(resumen, iniciativa);
        resumen.Access = "summary";
        return resumen;
    }

    // Integrante con los datos que muestra el equipo: referencia corta, carrera y competencias
    public static UsuarioDelEquipoDto AUsuarioDelEquipo(Usuario usuario)
    {
        UsuarioCortoDto corto = AUsuarioCorto(usuario);
        return new UsuarioDelEquipoDto(corto.Id, corto.FullName, corto.Photo, usuario.Career,
            ACompetenciasDelUsuario(usuario.Skills));
    }

    // Miembro del equipo (sección 4.8). La consulta debe incluir User, sus Skills y cada Skill
    public static MiembroDto AMiembro(MiembroDeIniciativa miembro, int idPropietario)
    {
        return new MiembroDto(AUsuarioDelEquipo(miembro.User), miembro.Role, Fechas.Iso(miembro.JoinedAt),
            miembro.UserId == idPropietario);
    }

    // El equipo actual (sin los que se retiraron), empezando por el propietario y después los demás
    // en el orden en que entraron
    public static List<MiembroDto> AEquipo(List<MiembroDeIniciativa> miembros, int idPropietario)
    {
        List<MiembroDto> equipo = miembros
            .Where(m => m.RemovedAt == null)
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.Id)
            .Select(m => AMiembro(m, idPropietario))
            .ToList();

        return equipo.Where(m => m.IsOwner).Concat(equipo.Where(m => !m.IsOwner)).ToList();
    }

    // Detalle completo de una iniciativa (sección 4.6): el resumen más los textos y el equipo
    public static DetalleIniciativaDto ADetalleIniciativa(Iniciativa iniciativa, int? idProyecto)
    {
        DetalleIniciativaDto detalle = new DetalleIniciativaDto();
        LlenarResumen(detalle, iniciativa);       // un DetalleIniciativaDto también es un ResumenIniciativaDto
        detalle.Access = "full";
        detalle.Description = iniciativa.Description;
        detalle.Problem = iniciativa.Problem ?? "";
        detalle.Beneficiaries = iniciativa.Beneficiaries ?? "";
        detalle.Members = AEquipo(iniciativa.Members, iniciativa.OwnerId);
        detalle.ProjectId = idProyecto?.ToString();
        return detalle;
    }

    // Solicitud de participación (sección 4.9). La consulta debe incluir Initiative, Skill y
    // Requester con sus Skills y cada Skill
    public static SolicitudDto ASolicitud(Solicitud solicitud)
    {
        IniciativaDeSolicitudDto iniciativa = new IniciativaDeSolicitudDto(solicitud.Initiative.Id.ToString(),
            solicitud.Initiative.Title, solicitud.Initiative.OwnerId.ToString());

        return new SolicitudDto(
            solicitud.Id.ToString(),
            solicitud.Status,
            solicitud.Role,
            solicitud.Message ?? "",
            solicitud.Availability,
            ACompetencia(solicitud.Skill),
            iniciativa,
            AUsuarioDelEquipo(solicitud.Requester),
            solicitud.ResponseComment,
            Fechas.Iso(solicitud.DecidedAt),
            Fechas.Iso(solicitud.CreatedAt),
            Fechas.Iso(solicitud.UpdatedAt));
    }

    // El repositorio de GitHub: la base solo guarda el propietario y el nombre; el enlace se arma aquí
    private static RepositorioDto? ARepositorio(Proyecto proyecto)
    {
        if (proyecto.RepositoryOwner == null || proyecto.RepositoryName == null)
        {
            return null;
        }
        string url = $"https://github.com/{proyecto.RepositoryOwner}/{proyecto.RepositoryName}";
        return new RepositorioDto(proyecto.RepositoryOwner, proyecto.RepositoryName, url);
    }

    // Los campos del resumen de un proyecto (sección 4.10). La consulta debe incluir Initiative con
    // sus Members, Owner y Technologies
    private static void LlenarResumenProyecto(ResumenProyectoDto resumen, Proyecto proyecto)
    {
        Iniciativa iniciativa = proyecto.Initiative;

        resumen.Id = proyecto.Id.ToString();
        resumen.Name = proyecto.Name;
        resumen.Objective = proyecto.Objective;
        resumen.Status = proyecto.Status;
        resumen.Technologies = proyecto.Technologies.Select(t => t.Technology).ToList();
        resumen.StartDate = Fechas.SinHora(proyecto.StartDate)!;
        resumen.Repository = ARepositorio(proyecto);
        resumen.Initiative = new IniciativaDeProyectoDto(iniciativa.Id.ToString(), iniciativa.Title,
            iniciativa.Category, iniciativa.Visibility);
        resumen.Owner = AUsuarioCorto(proyecto.Owner);
        resumen.MemberCount = iniciativa.Members.Count(m => m.RemovedAt == null);
        resumen.CreatedAt = Fechas.Iso(proyecto.CreatedAt);
    }

    // Resumen de un proyecto (elementos del listado)
    public static ResumenProyectoDto AResumenProyecto(Proyecto proyecto)
    {
        ResumenProyectoDto resumen = new ResumenProyectoDto();
        LlenarResumenProyecto(resumen, proyecto);
        return resumen;
    }

    // Detalle de un proyecto. Los integrantes salen del equipo de la iniciativa: no se copian
    public static ProyectoDto AProyecto(Proyecto proyecto)
    {
        ProyectoDto detalle = new ProyectoDto();
        LlenarResumenProyecto(detalle, proyecto);
        detalle.Description = proyecto.Description;
        detalle.EstimatedEndDate = Fechas.SinHora(proyecto.EstimatedEndDate);
        detalle.Members = AEquipo(proyecto.Initiative.Members, proyecto.OwnerId);
        detalle.UpdatedAt = Fechas.Iso(proyecto.UpdatedAt);
        return detalle;
    }
}