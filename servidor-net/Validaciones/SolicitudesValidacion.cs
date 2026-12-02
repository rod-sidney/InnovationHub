// Validaciones/SolicitudesValidacion.cs
// Validación de los datos y de los parámetros de las solicitudes de participación.
// Es solicitudes.validacion.js del servidor de Express
using System.Text.Json;

public static class SolicitudesValidacion
{
    // Cuerpo de POST /api/requests (esNueva = true) y de PUT /api/requests/{id} (esNueva = false).
    // Al modificar no se recibe la iniciativa
    public static DatosSolicitudDto ValidarSolicitud(JsonElement cuerpo, bool esNueva)
    {
        List<DetalleError> errores = new List<DetalleError>();

        int? initiativeId = esNueva
            ? Reglas.Id(errores, "initiativeId", CuerpoJson.Campo(cuerpo, "initiativeId"), "la iniciativa")
            : null;
        string role = Reglas.Texto(errores, "role", CuerpoJson.Campo(cuerpo, "role"), "el rol", obligatorio: true, maximo: 60);
        int? skillId = Reglas.Id(errores, "skillId", CuerpoJson.Campo(cuerpo, "skillId"), "la competencia");
        string? availability = Reglas.Opcion(errores, "availability", CuerpoJson.Campo(cuerpo, "availability"),
            "la disponibilidad", Valores.Disponibilidades);
        string message = Reglas.Texto(errores, "message", CuerpoJson.Campo(cuerpo, "message"), "el mensaje", maximo: 500);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new DatosSolicitudDto(initiativeId, role, skillId!.Value, availability!, message);
    }

    // Parámetros de GET /api/requests/sent
    public static ConsultaEnviadasDto ValidarConsultaEnviadas(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string? status = Reglas.Opcion(errores, "status", CuerpoJson.Campo(consulta, "status"), "el estado",
            Valores.EstadosSolicitud, obligatorio: false);
        int? initiative = Reglas.Id(errores, "initiative", CuerpoJson.Campo(consulta, "initiative"), "la iniciativa",
            obligatorio: false);
        Paginacion paginacion = Paginacion.Leer(errores, consulta, new[] { "recent", "oldest" });

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaEnviadasDto(status, initiative, paginacion);
    }

    // Parámetros de GET /api/requests/received
    public static ConsultaRecibidasDto ValidarConsultaRecibidas(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        int? initiative = Reglas.Id(errores, "initiative", CuerpoJson.Campo(consulta, "initiative"), "la iniciativa",
            obligatorio: false);
        string? status = Reglas.Opcion(errores, "status", CuerpoJson.Campo(consulta, "status"), "el estado",
            Valores.EstadosSolicitud, obligatorio: false);
        int? skill = Reglas.Id(errores, "skill", CuerpoJson.Campo(consulta, "skill"), "la competencia", obligatorio: false);
        string role = Reglas.Texto(errores, "role", CuerpoJson.Campo(consulta, "role"), "el rol", maximo: 60);
        Paginacion paginacion = Paginacion.Leer(errores, consulta, new[] { "recent", "oldest" });

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaRecibidasDto(initiative, status, skill, role, paginacion);
    }

    // Cuerpo de PATCH /api/requests/{id}/status. "pending" no se permite: una solicitud no vuelve atrás
    public static CambioDeEstadoDto ValidarCambioDeEstado(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string? status = Reglas.Opcion(errores, "status", CuerpoJson.Campo(cuerpo, "status"), "el nuevo estado",
            new[] { "cancelled", "accepted", "rejected" });
        string comment = Reglas.Texto(errores, "comment", CuerpoJson.Campo(cuerpo, "comment"), "el comentario",
            maximo: 300);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new CambioDeEstadoDto(status!, comment);
    }
}
