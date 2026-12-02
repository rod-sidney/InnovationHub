// Servicios/IniciativaServicio.cs
// Lógica de las iniciativas: catálogo con búsqueda, filtros, orden y paginación, detalle, registro, modificación y eliminación o archivado.
// Es iniciativas.servicio.js del servidor de Express
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class IniciativaServicio
{
    private InnovationHubContext contexto;
    private CompetenciaServicio competencias;

    public IniciativaServicio(InnovationHubContext contexto, CompetenciaServicio competencias)
    {
        this.contexto = contexto;
        this.competencias = competencias;
    }

    public async Task<PaginaDto<ResumenIniciativaDto>> ListarAsync(ConsultaIniciativasDto filtros, Usuario? usuario)
    {
        // La primera condición es siempre la visibilidad; las demás se agregan con más Where (AND)
        IQueryable<Iniciativa> consulta = Visibilidad.FiltrarVisibles(contexto.Initiatives, usuario);

        // Búsqueda de texto en el título, el resumen y las etiquetas
        if (filtros.Q != "")
        {
            consulta = consulta.Where(i => i.Title.Contains(filtros.Q) || i.Summary.Contains(filtros.Q)
                || i.Tags.Any(t => t.Tag.Contains(filtros.Q)));
        }
        if (filtros.Type != null) consulta = consulta.Where(i => i.Type == filtros.Type);
        if (filtros.Category != null) consulta = consulta.Where(i => i.Category == filtros.Category);
        if (filtros.Skill != null) consulta = consulta.Where(i => i.Skills.Any(c => c.SkillId == filtros.Skill));
        if (filtros.Visibility != null) consulta = consulta.Where(i => i.Visibility == filtros.Visibility);
        if (filtros.Owner != null) consulta = consulta.Where(i => i.OwnerId == filtros.Owner);
        if (filtros.Member != null)
        {
            consulta = consulta.Where(i => i.Members.Any(m => m.RemovedAt == null && m.UserId == filtros.Member));
        }

        // Sin filtro de estado, las iniciativas archivadas no aparecen en el catálogo
        if (filtros.Status != null)
        {
            consulta = consulta.Where(i => i.Status == filtros.Status);
        }
        else
        {
            consulta = consulta.Where(i => i.Status != "archived");
        }

        // Espacios disponibles: el equipo actual tiene menos integrantes que el límite
        if (filtros.Available)
        {
            consulta = consulta.Where(i => i.Members.Count(m => m.RemovedAt == null) < i.MemberLimit);
        }

        int total = await consulta.CountAsync();

        // El Id desempata para que las páginas no se mezclen
        IOrderedQueryable<Iniciativa> ordenada;
        if (filtros.Paginacion.Sort == "oldest")
        {
            ordenada = consulta.OrderBy(i => i.CreatedAt).ThenBy(i => i.Id);
        }
        else if (filtros.Paginacion.Sort == "title")
        {
            ordenada = consulta.OrderBy(i => i.Title).ThenBy(i => i.Id);
        }
        else
        {
            ordenada = consulta.OrderByDescending(i => i.CreatedAt).ThenBy(i => i.Id);
        }

        // Include trae lo que necesita el resumen: el propietario, las competencias, las etiquetas y
        // el equipo (para contar los integrantes)
        List<Iniciativa> iniciativas = await ordenada
            .Skip(filtros.Paginacion.Salto)
            .Take(filtros.Paginacion.Size)
            .Include(i => i.Owner)
            .Include(i => i.Skills).ThenInclude(c => c.Skill)
            .Include(i => i.Tags)
            .Include(i => i.Members)
            .AsNoTracking()
            .ToListAsync();

        List<ResumenIniciativaDto> resumenes = iniciativas.Select(i => Representaciones.AResumenIniciativa(i)).ToList();
        return filtros.Paginacion.Armar(resumenes, total);
    }

    // Busca una iniciativa para verificar reglas y modificarla (con seguimiento: EF anota los cambios).
    // Trae sus listas. Si no existe, 404. La usan también el equipo, las solicitudes y los proyectos
    public async Task<Iniciativa> BuscarAsync(string id)
    {
        int? numero = Reglas.LeerId(id);
        Iniciativa? iniciativa = numero == null
            ? null
            : await contexto.Initiatives
                .Include(i => i.Skills)
                .Include(i => i.Tags)
                .Include(i => i.Members)
                .FirstOrDefaultAsync(i => i.Id == numero);

        if (iniciativa == null)
        {
            throw ErrorApi.NoEncontrado("La iniciativa no existe.");
        }
        return iniciativa;
    }

    // Busca una iniciativa con todo lo que necesita el detalle (solo lectura). Si no existe, 404
    public async Task<Iniciativa> BuscarCompletaAsync(string id)
    {
        int? numero = Reglas.LeerId(id);
        Iniciativa? iniciativa = numero == null
            ? null
            : await contexto.Initiatives
                .Include(i => i.Owner)
                .Include(i => i.Skills).ThenInclude(c => c.Skill)
                .Include(i => i.Tags)
                .Include(i => i.Members).ThenInclude(m => m.User).ThenInclude(u => u.Skills).ThenInclude(c => c.Skill)
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.Id == numero);

        if (iniciativa == null)
        {
            throw ErrorApi.NoEncontrado("La iniciativa no existe.");
        }
        return iniciativa;
    }

    // Detalle completo, con el identificador del proyecto que generó (si existe)
    private async Task<DetalleIniciativaDto> ArmarDetalleAsync(Iniciativa iniciativa)
    {
        int? idProyecto = await contexto.Projects
            .Where(p => p.InitiativeId == iniciativa.Id)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();
        return Representaciones.ADetalleIniciativa(iniciativa, idProyecto);
    }

    // Lee de nuevo la iniciativa ya guardada y arma su detalle (como populate en Express)
    private async Task<DetalleIniciativaDto> DetalleDeAsync(int id)
    {
        return await ArmarDetalleAsync(await BuscarCompletaAsync(id.ToString()));
    }

    // Relación de quien consulta con la iniciativa (sección 4.7). El cliente la usa para decidir qué
    // botones mostrar; la API igual vuelve a verificar cada acción
    private async Task<VistaDto> RelacionDelUsuarioAsync(Iniciativa iniciativa, Usuario? usuario)
    {
        if (usuario == null)
        {
            return new VistaDto(false, false, null);
        }

        int? pendiente = await contexto.Requests
            .Where(r => r.InitiativeId == iniciativa.Id && r.RequesterId == usuario.Id && r.Status == "pending")
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync();

        return new VistaDto(Visibilidad.EsPropietario(iniciativa, usuario), Visibilidad.EsMiembro(iniciativa, usuario),
            pendiente?.ToString());
    }

    public async Task<ResumenIniciativaDto> ObtenerAsync(string id, Usuario? usuario)
    {
        Iniciativa iniciativa = await BuscarCompletaAsync(id);

        // 401 o 403 si no la puede ver; si la ve, ¿completa o solo el resumen?
        string acceso = Visibilidad.VerificarQuePuedeVer(iniciativa, usuario);
        ResumenIniciativaDto vista = acceso == "full"
            ? await ArmarDetalleAsync(iniciativa)
            : Representaciones.AResumenIniciativa(iniciativa);

        vista.Viewer = await RelacionDelUsuarioAsync(iniciativa, usuario);
        return vista;
    }

    public async Task<DetalleIniciativaDto> CrearAsync(DatosIniciativaDto datos, Usuario usuario)
    {
        await competencias.VerificarAsync(datos.Skills, "skills");

        DateTime ahora = Fechas.Ahora();
        Iniciativa iniciativa = new Iniciativa();
        CopiarDatos(iniciativa, datos);
        // El propietario es el usuario de la sesión, no un dato del cliente
        iniciativa.OwnerId = usuario.Id;
        iniciativa.Status = "published";
        iniciativa.CreatedAt = ahora;
        iniciativa.UpdatedAt = ahora;
        foreach (int idCompetencia in datos.Skills)
        {
            iniciativa.Skills.Add(new CompetenciaDeIniciativa { SkillId = idCompetencia });
        }
        foreach (string etiqueta in datos.Tags)
        {
            iniciativa.Tags.Add(new EtiquetaDeIniciativa { Tag = etiqueta });
        }
        // El propietario entra al equipo de forma automática, sin solicitud
        iniciativa.Members.Add(new MiembroDeIniciativa { UserId = usuario.Id, Role = "Propietario", JoinedAt = ahora });

        // Un solo SaveChanges guarda la iniciativa y sus filas en InitiativeSkills, InitiativeTags e
        // InitiativeMembers: EF pone el Id nuevo de la iniciativa en cada fila hija
        contexto.Initiatives.Add(iniciativa);
        await contexto.SaveChangesAsync();

        return await DetalleDeAsync(iniciativa.Id);
    }

    public async Task<DetalleIniciativaDto> ActualizarAsync(string id, DatosIniciativaDto datos, Usuario usuario)
    {
        Iniciativa iniciativa = await BuscarAsync(id);

        // Solo el propietario puede modificar la iniciativa
        if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede modificar esta iniciativa.");
        }

        await competencias.VerificarAsync(datos.Skills, "skills");

        // No se modifica una iniciativa archivada
        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada y no se puede modificar.");
        }

        // El límite no puede quedar por debajo de los integrantes que ya están en el equipo
        int integrantes = iniciativa.Members.Count(m => m.RemovedAt == null);
        if (datos.MemberLimit < integrantes)
        {
            throw new ErrorApi(409, "MEMBER_LIMIT_TOO_LOW",
                $"El equipo ya tiene {integrantes} integrantes: el límite no puede ser menor.");
        }

        // Se conservan el Id, el propietario, el equipo, el estado y CreatedAt
        CopiarDatos(iniciativa, datos);
        iniciativa.UpdatedAt = Fechas.Ahora();

        // Las competencias y las etiquetas se reemplazan completas, en dos pasos dentro de una
        // transacción (la explicación está en UsuarioServicio.ActualizarAsync)
        using IDbContextTransaction transaccion = await contexto.Database.BeginTransactionAsync();

        contexto.InitiativeSkills.RemoveRange(iniciativa.Skills.ToList());
        contexto.InitiativeTags.RemoveRange(iniciativa.Tags.ToList());
        await contexto.SaveChangesAsync();

        foreach (int idCompetencia in datos.Skills)
        {
            iniciativa.Skills.Add(new CompetenciaDeIniciativa { SkillId = idCompetencia });
        }
        foreach (string etiqueta in datos.Tags)
        {
            iniciativa.Tags.Add(new EtiquetaDeIniciativa { Tag = etiqueta });
        }
        await contexto.SaveChangesAsync();

        await transaccion.CommitAsync();

        return await DetalleDeAsync(iniciativa.Id);
    }

    // Elimina la iniciativa si no tiene información relacionada; si tiene, la archiva (RN-09).
    // Devuelve null si se eliminó, o el detalle si se archivó
    public async Task<DetalleIniciativaDto?> EliminarAsync(string id, Usuario usuario)
    {
        Iniciativa iniciativa = await BuscarAsync(id);

        // Solo el propietario puede eliminar o archivar
        if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede eliminar o archivar esta iniciativa.");
        }

        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "ALREADY_ARCHIVED", "La iniciativa ya está archivada.");
        }

        // Antes de decidir se revisan las solicitudes, el equipo (actual y retirados) y el proyecto
        int cantidadSolicitudes = await contexto.Requests.CountAsync(r => r.InitiativeId == iniciativa.Id);
        bool tieneProyecto = await contexto.Projects.AnyAsync(p => p.InitiativeId == iniciativa.Id);
        bool tieneMiembros = iniciativa.Members.Count(m => m.RemovedAt == null) > 1
            || iniciativa.Members.Any(m => m.RemovedAt != null);

        // Sin información relacionada, se elimina de verdad. Las filas hijas (competencias,
        // etiquetas y equipo) se borran con ella: sus llaves foráneas tienen ON DELETE CASCADE
        if (cantidadSolicitudes == 0 && !tieneProyecto && !tieneMiembros)
        {
            contexto.Initiatives.Remove(iniciativa);
            await contexto.SaveChangesAsync();
            return null;
        }

        // Con información relacionada, se archiva para conservar el historial
        iniciativa.Status = "archived";
        iniciativa.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();
        return await DetalleDeAsync(iniciativa.Id);
    }

    // Copia los campos editables que vienen del cliente
    private static void CopiarDatos(Iniciativa iniciativa, DatosIniciativaDto datos)
    {
        iniciativa.Title = datos.Title;
        iniciativa.Type = datos.Type;
        iniciativa.Category = datos.Category;
        iniciativa.Summary = datos.Summary;
        iniciativa.Description = datos.Description;
        iniciativa.Problem = Reglas.VacioANulo(datos.Problem);
        iniciativa.Beneficiaries = Reglas.VacioANulo(datos.Beneficiaries);
        iniciativa.Visibility = datos.Visibility;
        iniciativa.MemberLimit = datos.MemberLimit;
        iniciativa.Image = datos.Image;
    }
}
