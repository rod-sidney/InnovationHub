// Validaciones/CompetenciasValidacion.cs
// Validación de las rutas del catálogo de competencias
// Es competencias.validacion.js del servidor de Express
using System.Text.Json;

public static class CompetenciasValidacion
{
    // Parámetros de GET /api/skills
    public static ConsultaCompetenciasDto ValidarConsulta(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string q = Reglas.Texto(errores, "q", CuerpoJson.Campo(consulta, "q"), "el texto de búsqueda", maximo: 60);
        string category = Reglas.Texto(errores, "category", CuerpoJson.Campo(consulta, "category"), "la categoría",
            maximo: 60);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaCompetenciasDto(q, category);
    }

    // Cuerpo de POST /api/skills
    public static CrearCompetenciaDto ValidarCompetencia(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string name = Reglas.Texto(errores, "name", CuerpoJson.Campo(cuerpo, "name"), "el nombre",
            obligatorio: true, maximo: 60);
        string category = Reglas.Texto(errores, "category", CuerpoJson.Campo(cuerpo, "category"), "la categoría",
            obligatorio: true, maximo: 60);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new CrearCompetenciaDto(name, category);
    }
}
