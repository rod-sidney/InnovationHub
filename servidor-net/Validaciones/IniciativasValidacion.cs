// Validaciones/IniciativasValidacion.cs
// Validación del catálogo y del cuerpo de las iniciativas
// Es iniciativas.validacion.js del servidor de Express
using System.Text.Json;

public static class IniciativasValidacion
{
    // Parámetros de GET /api/initiatives
    public static ConsultaIniciativasDto ValidarConsulta(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string q = Reglas.Texto(errores, "q", CuerpoJson.Campo(consulta, "q"), "el texto de búsqueda", maximo: 100);
        string? type = Reglas.Opcion(errores, "type", CuerpoJson.Campo(consulta, "type"), "el tipo",
            Valores.TiposIniciativa, obligatorio: false);
        string? category = Reglas.Opcion(errores, "category", CuerpoJson.Campo(consulta, "category"), "la categoría",
            Valores.Categorias, obligatorio: false);
        int? skill = Reglas.Id(errores, "skill", CuerpoJson.Campo(consulta, "skill"), "la competencia", obligatorio: false);
        string? status = Reglas.Opcion(errores, "status", CuerpoJson.Campo(consulta, "status"), "el estado",
            Valores.EstadosIniciativa, obligatorio: false);
        string? visibility = Reglas.Opcion(errores, "visibility", CuerpoJson.Campo(consulta, "visibility"),
            "la visibilidad", Valores.Visibilidades, obligatorio: false);
        int? owner = Reglas.Id(errores, "owner", CuerpoJson.Campo(consulta, "owner"), "el propietario", obligatorio: false);
        int? member = Reglas.Id(errores, "member", CuerpoJson.Campo(consulta, "member"), "el miembro", obligatorio: false);
        string? available = Reglas.Opcion(errores, "available", CuerpoJson.Campo(consulta, "available"),
            "el filtro de espacios disponibles", new[] { "true", "false" }, obligatorio: false);
        Paginacion paginacion = Paginacion.Leer(errores, consulta, new[] { "recent", "oldest", "title" });

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaIniciativasDto(q, type, category, skill, status, visibility, owner, member,
            available == "true", paginacion);
    }

    // Cuerpo de POST /api/initiatives y de PUT /api/initiatives/{id}
    public static DatosIniciativaDto ValidarIniciativa(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string title = Reglas.Texto(errores, "title", CuerpoJson.Campo(cuerpo, "title"), "el título",
            obligatorio: true, maximo: 100);
        string? type = Reglas.Opcion(errores, "type", CuerpoJson.Campo(cuerpo, "type"), "el tipo", Valores.TiposIniciativa);
        string? category = Reglas.Opcion(errores, "category", CuerpoJson.Campo(cuerpo, "category"), "la categoría",
            Valores.Categorias);
        string summary = Reglas.Texto(errores, "summary", CuerpoJson.Campo(cuerpo, "summary"), "el resumen",
            obligatorio: true, maximo: 300);
        string description = Reglas.Texto(errores, "description", CuerpoJson.Campo(cuerpo, "description"),
            "la descripción", obligatorio: true, maximo: 3000);
        string problem = Reglas.Texto(errores, "problem", CuerpoJson.Campo(cuerpo, "problem"), "el problema", maximo: 1000);
        string beneficiaries = Reglas.Texto(errores, "beneficiaries", CuerpoJson.Campo(cuerpo, "beneficiaries"),
            "el campo de beneficiarios", maximo: 150);
        List<string> tags = Reglas.ListaDeTextos(errores, "tags", CuerpoJson.Campo(cuerpo, "tags"), "las etiquetas",
            maximo: 8, largoMaximo: 30);
        string? visibility = Reglas.Opcion(errores, "visibility", CuerpoJson.Campo(cuerpo, "visibility"),
            "la visibilidad", Valores.Visibilidades);
        List<int> skills = Reglas.ListaDeIds(errores, "skills", CuerpoJson.Campo(cuerpo, "skills"), "las competencias",
            maximo: 10, minimo: 1);
        int? memberLimit = Reglas.Entero(errores, "memberLimit", CuerpoJson.Campo(cuerpo, "memberLimit"),
            "la cantidad de integrantes", 1, 20);
        string? image = Reglas.Imagen(errores, "image", CuerpoJson.Campo(cuerpo, "image"), "la imagen", 700000);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        // Sin errores, los campos obligatorios ya tienen valor: el ! se lo dice al compilador
        return new DatosIniciativaDto(title, type!, category!, summary, description, problem, beneficiaries, tags,
            visibility!, skills, memberLimit!.Value, image);
    }
}