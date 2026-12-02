// Validaciones/EquipoValidacion.cs
// Validación de la consulta del equipo, del retiro de un miembro y del cambio de rol
// Es equipo.validacion.js del servidor de Express (+ el cambio de rol)
using System.Text.Json;

public static class EquipoValidacion
{
    // Parámetros de GET /api/initiatives/{id}/members
    public static ConsultaEquipoDto ValidarConsulta(JsonElement consulta)
    {
        List<DetalleError> errores = new List<DetalleError>();

        int? skill = Reglas.Id(errores, "skill", CuerpoJson.Campo(consulta, "skill"), "la competencia", obligatorio: false);
        string role = Reglas.Texto(errores, "role", CuerpoJson.Campo(consulta, "role"), "el rol", maximo: 60);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return new ConsultaEquipoDto(skill, role);
    }

    // Cuerpo opcional de DELETE /api/initiatives/{id}/members/{userId}: el motivo del retiro
    public static string ValidarRetiro(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string reason = Reglas.Texto(errores, "reason", CuerpoJson.Campo(cuerpo, "reason"), "el motivo", maximo: 300);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return reason;
    }

    // Cuerpo de PATCH /api/initiatives/{id}/members/{userId}: { "role": "..." }
    public static string ValidarCambioDeRol(JsonElement cuerpo)
    {
        List<DetalleError> errores = new List<DetalleError>();

        string role = Reglas.Texto(errores, "role", CuerpoJson.Campo(cuerpo, "role"), "el rol", obligatorio: true, maximo: 60);

        if (errores.Count > 0)
        {
            throw ErrorApi.DeValidacion(errores);
        }

        return role;
    }
}
