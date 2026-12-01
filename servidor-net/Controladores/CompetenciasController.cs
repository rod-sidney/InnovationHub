// Controladores/CompetenciasController.cs
// Capa HTTP del catálogo de competencias
// Es competencias.controlador.js y competencias.rutas.js del servidor de Express: toma los datos de
// la petición, los valida, llama al servicio y responde con el código de estado del contrato
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/skills")]
public class CompetenciasController : ControllerBase
{
    private CompetenciaServicio servicio;

    public CompetenciasController(CompetenciaServicio servicio)
    {
        this.servicio = servicio;
    }

    // GET /api/skills
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        ConsultaCompetenciasDto filtros = CompetenciasValidacion.ValidarConsulta(CuerpoJson.DesdeConsulta(Request.Query));
        List<CompetenciaDto> competencias = await servicio.ListarAsync(filtros);
        return Ok(competencias);
    }

    // GET /api/skills/{id}
    [HttpGet("{id}")]
    public async Task<IActionResult> Obtener(string id)
    {
        CompetenciaDto competencia = await servicio.ObtenerAsync(id);
        return Ok(competencia);
    }

    // POST /api/skills (solo administradores)
    [HttpPost]
    [RequerirAdministrador]
    public async Task<IActionResult> Crear()
    {
        CrearCompetenciaDto datos = CompetenciasValidacion.ValidarCompetencia(CuerpoJson.Del(HttpContext));
        CompetenciaDto competencia = await servicio.CrearAsync(datos);
        return StatusCode(201, competencia);
    }
}
