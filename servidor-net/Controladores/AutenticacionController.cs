// Controladores/AutenticacionController.cs
// Capa HTTP del registro y del inicio de sesión
// Es autenticacion.controlador.js y autenticacion.rutas.js del servidor de Express juntos: cada
// método tiene encima su verbo y su ruta, y los que exigen sesión llevan [RequerirSesion]
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/auth")]
public class AutenticacionController : ControllerBase
{
    private AutenticacionServicio servicio;

    // ASP.NET Core crea el controlador en cada petición y le entrega el servicio
    public AutenticacionController(AutenticacionServicio servicio)
    {
        this.servicio = servicio;
    }

    // POST /api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Registrar()
    {
        RegistroDto datos = AutenticacionValidacion.ValidarRegistro(CuerpoJson.Del(HttpContext));
        SesionDto resultado = await servicio.RegistrarAsync(datos);
        return StatusCode(201, resultado);
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> IniciarSesion()
    {
        InicioSesionDto datos = AutenticacionValidacion.ValidarInicioSesion(CuerpoJson.Del(HttpContext));
        SesionDto resultado = await servicio.IniciarSesionAsync(datos);
        return Ok(resultado);
    }

    // POST /api/auth/logout ([RequerirSesion] ya dejó los datos del token en la petición)
    [HttpPost("logout")]
    [RequerirSesion]
    public async Task<IActionResult> CerrarSesion()
    {
        await servicio.CerrarSesionAsync(Sesion.TokenActual(HttpContext));
        return NoContent();
    }

    // GET /api/auth/me
    [HttpGet("me")]
    [RequerirSesion]
    public async Task<IActionResult> UsuarioActual()
    {
        UsuarioDto perfil = await servicio.PerfilDeSesionAsync(Sesion.UsuarioActual(HttpContext));
        return Ok(perfil);
    }
}
