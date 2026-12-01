// Controladores/UsuariosController.cs
// Capa HTTP de los usuarios: búsqueda, perfil y desactivación
// Es usuarios.controlador.js y usuarios.rutas.js del servidor de Express.
// [RequerirSesion] sobre la clase: todas las rutas de usuarios exigen sesión
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/users")]
[RequerirSesion]
public class UsuariosController : ControllerBase
{
    private UsuarioServicio servicio;

    public UsuariosController(UsuarioServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/users
    [HttpGet]
    public async Task<IActionResult> Buscar()
    {
        ConsultaUsuariosDto filtros = UsuariosValidacion.ValidarConsulta(CuerpoJson.DesdeConsulta(Request.Query));
        PaginaDto<UsuarioDto> pagina = await servicio.BuscarAsync(filtros);
        return Ok(pagina);
    }

    // GET /api/users/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(string id)
    {
        UsuarioDto perfil = await servicio.ObtenerAsync(id, Sesion.UsuarioActual(HttpContext));
        return Ok(perfil);
    }

    // PUT /api/users/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Actualizar(string id)
    {
        PerfilDto datos = UsuariosValidacion.ValidarPerfil(CuerpoJson.Del(HttpContext));
        UsuarioDto perfil = await servicio.ActualizarAsync(id, datos, Sesion.UsuarioActual(HttpContext));
        return Ok(perfil);
    }

    // DELETE /api/users/{id} (ruta reservada para la entrega final: desactivar la propia cuenta)
    [HttpDelete("{id}")]
    public async Task<IActionResult> Desactivar(string id)
    {
        await servicio.DesactivarAsync(id, Sesion.UsuarioActual(HttpContext), Sesion.TokenActual(HttpContext));
        return NoContent();
    }
}
