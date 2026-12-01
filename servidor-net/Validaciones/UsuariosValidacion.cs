// Validaciones/UsuariosValidacion.cs
// Validación de la búsqueda de usuarios y del perfil
// Es usuarios.validacion.js del servidor de Express
using System.Text.Json;
using System.Text.RegularExpressions;

public static class UsuariosValidacion
{
    private static readonly Regex PatronPortafolio = new Regex(@"^https?://\S+$");

    // Parámetros de GET /api/users
    public static ConsultaUsuariosDto ValidarConsulta(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string q = Reglas.Texto(errores, "q", CuerpoJson.Campo(consulta, "q"), "el texto de búsqueda", maximo: 60);
        int? skill = Reglas.Id(errores, "skill", CuerpoJson.Campo(consulta, "skill"), "la competencia", obligatorio: false);
        string career = Reglas.Texto(errores, "career", CuerpoJson.Campo(consulta, "career"), "la carrera", maximo: 80);
        string? availability = Reglas.Opcion(errores, "availability", CuerpoJson.Campo(consulta, "availability"),
            "la disponibilidad", Valores.Disponibilidades, obligatorio: false);
        string? memberType = Reglas.Opcion(errores, "memberType", CuerpoJson.Campo(consulta, "memberType"),
            "el tipo de miembro", Valores.TiposMiembro, obligatorio: false);
        Paginacion paginacion = Paginacion.Leer(errores, consulta, new[] { "name", "recent" });

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaUsuariosDto(q, skill, career, availability, memberType, paginacion);
    }

    // Competencias del perfil: lista de { skillId, level } sin competencias repetidas
    private static List<CompetenciaDelPerfilDto> ValidarCompetenciasDelPerfil(List<DetalleError> errores,
        JsonElement? valor)
    {
        List<CompetenciaDelPerfilDto> lista = new List<CompetenciaDelPerfilDto>();

        if (valor == null || valor.Value.ValueKind == JsonValueKind.Null)
        {
            return lista;
        }

        if (valor.Value.ValueKind != JsonValueKind.Array)
        {
            errores.Add(new DetalleError("skills", "Las competencias: se esperaba una lista."));
            return lista;
        }

        if (valor.Value.GetArrayLength() > 15)
        {
            errores.Add(new DetalleError("skills", "Se permiten como máximo 15 competencias en el perfil."));
            return lista;
        }

        foreach (JsonElement elemento in valor.Value.EnumerateArray())
        {
            JsonElement? skillId = CuerpoJson.Campo(elemento, "skillId");
            JsonElement? level = CuerpoJson.Campo(elemento, "level");
            string? textoId = skillId != null && skillId.Value.ValueKind == JsonValueKind.String ? skillId.Value.GetString() : null;
            string? nivel = level != null && level.Value.ValueKind == JsonValueKind.String ? level.Value.GetString() : null;

            if (!Reglas.EsIdValido(textoId) || nivel == null || !Valores.Niveles.Contains(nivel))
            {
                errores.Add(new DetalleError("skills", "Cada competencia necesita una competencia del catálogo y un nivel válido."));
                return new List<CompetenciaDelPerfilDto>();
            }

            int id = int.Parse(textoId!);
            if (lista.Any(competencia => competencia.SkillId == id))
            {
                errores.Add(new DetalleError("skills", "Hay competencias repetidas en el perfil."));
                return new List<CompetenciaDelPerfilDto>();
            }

            lista.Add(new CompetenciaDelPerfilDto(id, nivel));
        }

        return lista;
    }

    // Cuerpo de PUT /api/users/{id}
    public static PerfilDto ValidarPerfil(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        NombresDto nombres = AutenticacionValidacion.ValidarNombres(errores, cuerpo);
        string career = AutenticacionValidacion.ValidarCarrera(errores, CuerpoJson.Campo(cuerpo, "career"));
        string description = Reglas.Texto(errores, "description", CuerpoJson.Campo(cuerpo, "description"),
            "la descripción", maximo: 500);
        List<string> interests = Reglas.ListaDeTextos(errores, "interests", CuerpoJson.Campo(cuerpo, "interests"),
            "los intereses", maximo: 10, largoMaximo: 40);
        string? availability = Reglas.Opcion(errores, "availability", CuerpoJson.Campo(cuerpo, "availability"),
            "la disponibilidad", Valores.Disponibilidades, obligatorio: false);
        string portfolio = Reglas.Texto(errores, "portfolio", CuerpoJson.Campo(cuerpo, "portfolio"), "el portafolio",
            maximo: 200, patron: PatronPortafolio,
            mensajePatron: "El portafolio debe ser un enlace que empiece con http:// o https://.");
        List<CompetenciaDelPerfilDto> skills = ValidarCompetenciasDelPerfil(errores, CuerpoJson.Campo(cuerpo, "skills"));
        string? photo = Reglas.Imagen(errores, "photo", CuerpoJson.Campo(cuerpo, "photo"), "la foto", 300000);

        // El correo no se modifica desde el perfil: se devuelve para que el servicio lo compare
        JsonElement? valorCorreo = CuerpoJson.Campo(cuerpo, "email");
        string email = valorCorreo != null && valorCorreo.Value.ValueKind == JsonValueKind.String
            ? valorCorreo.Value.GetString()!.Trim().ToLowerInvariant()
            : "";

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new PerfilDto(nombres, career, description, interests, availability, portfolio, skills, photo, email);
    }
}
