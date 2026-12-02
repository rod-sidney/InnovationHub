// Controladores/ProyectosController.cs
// Capa HTTP de los proyectos
// Es proyectos.controlador.js y proyectos.rutas.js del servidor de Express, más las rutas PUT y DELETE /api/projects/{id}
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/projects")]
public class ProyectosController : ControllerBase
{
    private ProyectoServicio servicio;

    public ProyectosController(ProyectoServicio servicio)
    {
        this.servicio = servicio;
    }

    // POST /api/projects
    [HttpPost]
    [RequerirSesion]
    public async Task<IActionResult> Crear()
    {
        DatosProyectoDto datos = ProyectosValidacion.ValidarProyecto(CuerpoJson.Del(HttpContext), true);
        ProyectoDto proyecto = await servicio.CrearAsync(datos, Sesion.UsuarioActual(HttpContext));
        return StatusCode(201, proyecto);
    }

    // GET /api/projects
    [HttpGet]
    [SesionOpcional]
    public async Task<IActionResult> Listar()
    {
        ConsultaProyectosDto filtros = ProyectosValidacion.ValidarConsulta(CuerpoJson.DesdeConsulta(Request.Query));
        PaginaDto<ResumenProyectoDto> pagina = await servicio.ListarAsync(filtros, Sesion.UsuarioOpcional(HttpContext));
        return Ok(pagina);
    }

    // GET /api/projects/{id}
    [HttpGet("{id}")]
    [SesionOpcional]
    public async Task<IActionResult> Obtener(string id)
    {
        ProyectoDto proyecto = await servicio.ObtenerAsync(id, Sesion.UsuarioOpcional(HttpContext));
        return Ok(proyecto);
    }

    // PUT /api/projects/{id} (ruta reservada: modificar el proyecto)
    [HttpPut("{id}")]
    [RequerirSesion]
    public async Task<IActionResult> Actualizar(string id)
    {
        DatosProyectoDto datos = ProyectosValidacion.ValidarProyecto(CuerpoJson.Del(HttpContext), false);
        ProyectoDto proyecto = await servicio.ActualizarAsync(id, datos, Sesion.UsuarioActual(HttpContext));
        return Ok(proyecto);
    }

    // DELETE /api/projects/{id} (ruta reservada: archivar el proyecto)
    [HttpDelete("{id}")]
    [RequerirSesion]
    public async Task<IActionResult> Archivar(string id)
    {
        ProyectoDto proyecto = await servicio.ArchivarAsync(id, Sesion.UsuarioActual(HttpContext));
        return Ok(proyecto);
    }
}
