// Controladores/EquipoController.cs
// Capa HTTP del equipo de una iniciativa
// Es equipo.controlador.js y la parte del equipo de iniciativas.rutas.js del servidor de Express.
// {id} es la iniciativa y {userId} el integrante: ASP.NET Core los pasa como parámetros del método
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/initiatives/{id}/members")]
public class EquipoController : ControllerBase
{
    private EquipoServicio servicio;

    public EquipoController(EquipoServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/initiatives/{id}/members
    [HttpGet]
    [SesionOpcional]
    public async Task<IActionResult> Listar(string id)
    {
        ConsultaEquipoDto filtros = EquipoValidacion.ValidarConsulta(CuerpoJson.DesdeConsulta(Request.Query));
        List<MiembroDto> equipo = await servicio.ListarAsync(id, filtros, Sesion.UsuarioOpcional(HttpContext));
        return Ok(equipo);
    }

    // DELETE /api/initiatives/{id}/members/{userId}
    [HttpDelete("{userId}")]
    [RequerirSesion]
    public async Task<IActionResult> Retirar(string id, string userId)
    {
        string motivo = EquipoValidacion.ValidarRetiro(CuerpoJson.Del(HttpContext));
        await servicio.RetirarAsync(id, userId, motivo, Sesion.UsuarioActual(HttpContext));
        return NoContent();
    }

    // PATCH /api/initiatives/{id}/members/{userId} (ruta reservada: cambiar el rol de un integrante)
    [HttpPatch("{userId}")]
    [RequerirSesion]
    public async Task<IActionResult> CambiarRol(string id, string userId)
    {
        string rol = EquipoValidacion.ValidarCambioDeRol(CuerpoJson.Del(HttpContext));
        MiembroDto miembro = await servicio.CambiarRolAsync(id, userId, rol, Sesion.UsuarioActual(HttpContext));
        return Ok(miembro);
    }
}
