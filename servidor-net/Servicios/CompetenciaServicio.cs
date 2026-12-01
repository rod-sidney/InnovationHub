// Servicios/CompetenciaServicio.cs
// Lógica del catálogo de competencias
// Es competencias.servicio.js del servidor de Express: lee y guarda en la tabla Skills
using Microsoft.EntityFrameworkCore;

public class CompetenciaServicio
{
    private InnovationHubContext contexto;

    public CompetenciaServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    public async Task<List<CompetenciaDto>> ListarAsync(ConsultaCompetenciasDto filtros)
    {
        // IQueryable: la consulta se arma por partes y se envía a SQL Server al final, en ToListAsync
        IQueryable<Competencia> consulta = contexto.Skills;

        // Contains se convierte en LIKE '%texto%'; la base no distingue mayúsculas ni tildes
        if (filtros.Q != "") consulta = consulta.Where(c => c.Name.Contains(filtros.Q));
        if (filtros.Category != "") consulta = consulta.Where(c => c.Category == filtros.Category);

        // Orden alfabético del español (lo da la intercalación Modern_Spanish de la base)
        List<Competencia> competencias = await consulta
            .OrderBy(c => c.Category).ThenBy(c => c.Name)
            .ToListAsync();

        return competencias.Select(c => Representaciones.ACompetencia(c)).ToList();
    }

    public async Task<CompetenciaDto> ObtenerAsync(string id)
    {
        // Un id con formato inválido es igual que uno que no existe (contrato, sección 1.2)
        int? numero = Reglas.LeerId(id);
        Competencia? competencia = numero == null ? null : await contexto.Skills.FindAsync(numero.Value);
        if (competencia == null)
        {
            throw ErrorApi.NoEncontrado("La competencia no existe.");
        }
        return Representaciones.ACompetencia(competencia);
    }

    public async Task<CompetenciaDto> CrearAsync(CrearCompetenciaDto datos)
    {
        // "react" y "React" son la misma: la base compara sin distinguir mayúsculas
        bool existe = await contexto.Skills.AnyAsync(c => c.Name == datos.Name);
        if (existe)
        {
            throw new ErrorApi(409, "SKILL_EXISTS", "Ya existe una competencia con ese nombre.");
        }

        Competencia competencia = new Competencia();
        competencia.Name = datos.Name;
        competencia.Category = datos.Category;
        contexto.Skills.Add(competencia);

        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // La restricción UNIQUE detiene a dos iguales que lleguen a la vez
            if (BaseDeDatos.EsDuplicado(error))
            {
                throw new ErrorApi(409, "SKILL_EXISTS", "Ya existe una competencia con ese nombre.");
            }
            throw;
        }

        return Representaciones.ACompetencia(competencia);
    }

    // Comprueba que todas las competencias existan en el catálogo. La usan el perfil y las
    // iniciativas: si alguna no existe, la petición tiene datos inválidos (400)
    public async Task VerificarAsync(List<int> ids, string campo)
    {
        if (ids.Count == 0)
        {
            return;
        }

        int encontradas = await contexto.Skills.CountAsync(c => ids.Contains(c.Id));
        if (encontradas != ids.Count)
        {
            throw ErrorApi.DeValidacion(new List<DetalleError>
            {
                new DetalleError(campo, "Una o más competencias no existen en el catálogo.")
            });
        }
    }
}
