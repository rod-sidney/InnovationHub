// Validaciones/ProyectosValidacion.cs
// Validación de la conversión de una iniciativa en proyecto, de la modificación y del listado de proyectos.
// Es proyectos.validacion.js del servidor de Express + PUT y los filtros del listado.
using System.Text.Json;
using System.Text.RegularExpressions;

public static class ProyectosValidacion
{
    // https://github.com/propietario/repositorio (los paréntesis capturan cada parte)
    private static readonly Regex PatronGithub = new Regex(@"^https://github\.com/([A-Za-z0-9-]+)/([A-Za-z0-9._-]+)/?$");

    // Los estados que se pueden elegir al modificar: "archived" solo se pone con DELETE
    private static readonly string[] EstadosEditables = { "planning", "in_progress", "paused", "finished" };

    // Se guarda solo lo necesario para identificar el repositorio: el propietario y el nombre
    private static RepositorioDatosDto? LeerRepositorio(List<DetalleError> errores, JsonElement? valor)
    {
        if (Reglas.EstaVacio(valor))
        {
            return null;
        }

        Match? partes = null;
        if (valor!.Value.ValueKind == JsonValueKind.String)
        {
            partes = PatronGithub.Match(valor.Value.GetString()!.Trim());
        }

        // Groups[1] es el propietario y Groups[2] el nombre (sin la terminación .git, si la trae)
        string nombre = "";
        if (partes != null && partes.Success)
        {
            nombre = Regex.Replace(partes.Groups[2].Value, @"\.git$", "");
        }

        // Sin nombre (por ejemplo, "https://github.com/usuario/.git") tampoco es un repositorio
        if (nombre == "")
        {
            errores.Add(new DetalleError("repositoryUrl", "El repositorio debe tener la forma https://github.com/propietario/repositorio."));
            return null;
        }

        return new RepositorioDatosDto(partes!.Groups[1].Value, nombre);
    }

    // Cuerpo de POST /api/projects (esNuevo = true) y de PUT /api/projects/{id}
    // (esNuevo = false: no trae la iniciativa, pero sí el estado)
    public static DatosProyectoDto ValidarProyecto(JsonElement cuerpo, bool esNuevo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        int? initiativeId = esNuevo
            ? Reglas.Id(errores, "initiativeId", CuerpoJson.Campo(cuerpo, "initiativeId"), "la iniciativa")
            : null;
        string name = Reglas.Texto(errores, "name", CuerpoJson.Campo(cuerpo, "name"), "el nombre", obligatorio: true, maximo: 100);
        string objective = Reglas.Texto(errores, "objective", CuerpoJson.Campo(cuerpo, "objective"), "el objetivo",
            obligatorio: true, maximo: 500);
        string description = Reglas.Texto(errores, "description", CuerpoJson.Campo(cuerpo, "description"),
            "la descripción", obligatorio: true, maximo: 2000);
        List<string> technologies = Reglas.ListaDeTextos(errores, "technologies", CuerpoJson.Campo(cuerpo, "technologies"),
            "las tecnologías", maximo: 10, largoMaximo: 40, minimo: 1);
        DateOnly? startDate = Reglas.Fecha(errores, "startDate", CuerpoJson.Campo(cuerpo, "startDate"), "la fecha de inicio");
        DateOnly? estimatedEndDate = Reglas.Fecha(errores, "estimatedEndDate", CuerpoJson.Campo(cuerpo, "estimatedEndDate"),
            "la fecha estimada de finalización", obligatorio: false);

        // Relación entre campos: el final estimado no puede ser antes del inicio
        if (startDate != null && estimatedEndDate != null && estimatedEndDate < startDate)
        {
            errores.Add(new DetalleError("estimatedEndDate", "La fecha estimada de finalización no puede ser anterior a la fecha de inicio."));
        }

        RepositorioDatosDto? repository = LeerRepositorio(errores, CuerpoJson.Campo(cuerpo, "repositoryUrl"));

        string? status = esNuevo
            ? null
            : Reglas.Opcion(errores, "status", CuerpoJson.Campo(cuerpo, "status"), "el estado", EstadosEditables);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new DatosProyectoDto(initiativeId, name, objective, description, technologies, startDate!.Value,
            estimatedEndDate, repository, status);
    }

    // Parámetros de GET /api/projects: búsqueda, filtros (sección 5.9 del contrato) y paginación
    public static ConsultaProyectosDto ValidarConsulta(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string? status = Reglas.Opcion(errores, "status", CuerpoJson.Campo(consulta, "status"), "el estado",
            Valores.EstadosProyecto, obligatorio: false);
        string? category = Reglas.Opcion(errores, "category", CuerpoJson.Campo(consulta, "category"), "la categoría",
            Valores.Categorias, obligatorio: false);
        int? skill = Reglas.Id(errores, "skill", CuerpoJson.Campo(consulta, "skill"), "la competencia", obligatorio: false);
        string technology = Reglas.Texto(errores, "technology", CuerpoJson.Campo(consulta, "technology"), "la tecnología",
            maximo: 40);
        int? owner = Reglas.Id(errores, "owner", CuerpoJson.Campo(consulta, "owner"), "el propietario", obligatorio: false);
        string q = Reglas.Texto(errores, "q", CuerpoJson.Campo(consulta, "q"), "el texto de búsqueda", maximo: 100);
        Paginacion paginacion = Paginacion.Leer(errores, consulta, new[] { "recent", "oldest" });

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaProyectosDto(status, category, skill, technology, owner, q, paginacion);
    }
}
