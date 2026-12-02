// Controladores/IniciativasController.cs
// Capa HTTP de las iniciativas
// Es iniciativas.controlador.js y la parte de iniciativas de iniciativas.rutas.js del servidor deExpress.
// Las rutas del equipo (/api/initiatives/{id}/members) están en EquipoController
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/initiatives")]
public class IniciativasController : ControllerBase
{
    private IniciativaServicio servicio;

    public IniciativasController(IniciativaServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/initiatives ([SesionOpcional]: con o sin sesión; el usuario puede ser null)
    [HttpGet]
    [SesionOpcional]
    public async Task<IActionResult> Listar()
    {
        ConsultaIniciativasDto filtros = IniciativasValidacion.ValidarConsulta(CuerpoJson.DesdeConsulta(Request.Query));
        PaginaDto<ResumenIniciativaDto> pagina = await servicio.ListarAsync(filtros, Sesion.UsuarioOpcional(HttpContext));
        return Ok(pagina);
    }

    // GET /api/initiatives/{id}
    [HttpGet("{id}")]
    [SesionOpcional]
    public async Task<IActionResult> Obtener(string id)
    {
        // Puede ser un resumen o un detalle: object deja que se convierta a JSON con todos sus campos
        object iniciativa = await servicio.ObtenerAsync(id, Sesion.UsuarioOpcional(HttpContext));
        return Ok(iniciativa);
    }

    // POST /api/initiatives
    [HttpPost]
    [RequerirSesion]
    public async Task<IActionResult> Crear()
    {
        DatosIniciativaDto datos = IniciativasValidacion.ValidarIniciativa(CuerpoJson.Del(HttpContext));
        DetalleIniciativaDto iniciativa = await servicio.CrearAsync(datos, Sesion.UsuarioActual(HttpContext));
        return StatusCode(201, iniciativa);
    }

    // PUT /api/initiatives/{id}
    [HttpPut("{id}")]
    [RequerirSesion]
    public async Task<IActionResult> Actualizar(string id)
    {
        DatosIniciativaDto datos = IniciativasValidacion.ValidarIniciativa(CuerpoJson.Del(HttpContext));
        DetalleIniciativaDto iniciativa = await servicio.ActualizarAsync(id, datos, Sesion.UsuarioActual(HttpContext));
        return Ok(iniciativa);
    }

    // DELETE /api/initiatives/{id}: 204 si se eliminó, 200 con la iniciativa si se archivó
    [HttpDelete("{id}")]
    [RequerirSesion]
    public async Task<IActionResult> Eliminar(string id)
    {
        DetalleIniciativaDto? archivada = await servicio.EliminarAsync(id, Sesion.UsuarioActual(HttpContext));
        if (archivada == null)
        {
            return NoContent();
        }
        return Ok(new ResultadoArchivoDto("archived", archivada));
    }
}
