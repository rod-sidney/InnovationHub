// Controladores/SolicitudesController.cs
// Capa HTTP de las solicitudes de participación
// Es solicitudes.controlador.js y solicitudes.rutas.js del servidor de Express.
// [RequerirSesion] sobre la clase: todas las rutas de solicitudes exigen sesión.
// En Express, '/sent' y '/received' tenían que ir antes de '/:id'; ASP.NET Core prefiere solo las
// rutas fijas sobre las que tienen parámetros, así que el orden no importa
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/requests")]
[RequerirSesion]
public class SolicitudesController : ControllerBase
{
    private SolicitudServicio servicio;

    public SolicitudesController(SolicitudServicio servicio)
    {
        this.servicio = servicio;
    }

    // POST /api/requests
    [HttpPost]
    public async Task<IActionResult> Crear()
    {
        DatosSolicitudDto datos = SolicitudesValidacion.ValidarSolicitud(CuerpoJson.Del(HttpContext), true);
        SolicitudDto solicitud = await servicio.CrearAsync(datos, Sesion.UsuarioActual(HttpContext));
        return StatusCode(201, solicitud);
    }

    // GET /api/requests/sent
    [HttpGet("sent")]
    public async Task<IActionResult> Enviadas()
    {
        ConsultaEnviadasDto filtros = SolicitudesValidacion.ValidarConsultaEnviadas(CuerpoJson.DesdeConsulta(Request.Query));
        PaginaDto<SolicitudDto> pagina = await servicio.ListarEnviadasAsync(filtros, Sesion.UsuarioActual(HttpContext));
        return Ok(pagina);
    }

    // GET /api/requests/received
    [HttpGet("received")]
    public async Task<IActionResult> Recibidas()
    {
        ConsultaRecibidasDto filtros = SolicitudesValidacion.ValidarConsultaRecibidas(CuerpoJson.DesdeConsulta(Request.Query));
        PaginaDto<SolicitudDto> pagina = await servicio.ListarRecibidasAsync(filtros, Sesion.UsuarioActual(HttpContext));
        return Ok(pagina);
    }

    // GET /api/requests/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(string id)
    {
        SolicitudDto solicitud = await servicio.ObtenerAsync(id, Sesion.UsuarioActual(HttpContext));
        return Ok(solicitud);
    }

    // PUT /api/requests/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(string id)
    {
        DatosSolicitudDto datos = SolicitudesValidacion.ValidarSolicitud(CuerpoJson.Del(HttpContext), false);
        SolicitudDto solicitud = await servicio.ActualizarAsync(id, datos, Sesion.UsuarioActual(HttpContext));
        return Ok(solicitud);
    }

    // PATCH /api/requests/{id}/status
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> CambiarEstado(string id)
    {
        CambioDeEstadoDto datos = SolicitudesValidacion.ValidarCambioDeEstado(CuerpoJson.Del(HttpContext));
        SolicitudDto solicitud = await servicio.CambiarEstadoAsync(id, datos, Sesion.UsuarioActual(HttpContext));
        return Ok(solicitud);
    }
}
