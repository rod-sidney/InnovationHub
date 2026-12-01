// Controladores/SaludController.cs
// GET /api/health: comprueba que la API responde
using Microsoft.AspNetCore.Mvc;

// [ApiController] marca la clase como controlador de una API
// [Route] es la dirección base: igual que rutas.use('/health', ...) en Express
[ApiController]
[Route("api/health")]
public class SaludController : ControllerBase
{
    // [HttpGet] = el verbo. Ok(...) responde 200 con el objeto convertido a JSON: { "status": "ok" }
    [HttpGet]
    public IActionResult Obtener()
    {
        return Ok(new SaludDto("ok"));
    }
}
