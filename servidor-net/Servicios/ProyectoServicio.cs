// Servicios/ProyectoServicio.cs
// Conversión de una iniciativa en proyecto, listado con búsqueda y filtros, detalle, modificación y archivado.
// Es proyectos.servicio.js del servidor de Express + PUT, DELETE y los filtros del listado.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class ProyectoServicio
{
    private InnovationHubContext contexto;

    public ProyectoServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    // Para el listado: la iniciativa de origen (con su equipo, para contarlo), el propietario y las tecnologías
    private static IQueryable<Proyecto> ConResumen(IQueryable<Proyecto> consulta)
    {
        return consulta
            .Include(p => p.Initiative).ThenInclude(i => i.Members)
            .Include(p => p.Owner)
            .Include(p => p.Technologies);
    }

    // Para el detalle: además, los datos de cada integrante del equipo de la iniciativa
    private static IQueryable<Proyecto> ConDetalle(IQueryable<Proyecto> consulta)
    {
        return consulta
            .Include(p => p.Initiative).ThenInclude(i => i.Members).ThenInclude(m => m.User)
                .ThenInclude(u => u.Skills).ThenInclude(c => c.Skill)
            .Include(p => p.Owner)
            .Include(p => p.Technologies);
    }

    // Lee el proyecto guardado y arma su detalle
    private async Task<ProyectoDto> RepresentarAsync(int id)
    {
        Proyecto proyecto = await ConDetalle(contexto.Projects).AsNoTracking().FirstAsync(p => p.Id == id);
        return Representaciones.AProyecto(proyecto);
    }

    // Busca un proyecto para modificarlo (con sus tecnologías). Si no existe, 404
    private async Task<Proyecto> BuscarAsync(string id)
    {
        int? numero = Reglas.LeerId(id);
        Proyecto? proyecto = numero == null
            ? null
            : await contexto.Projects.Include(p => p.Technologies).FirstOrDefaultAsync(p => p.Id == numero);
        if (proyecto == null)
        {
            throw ErrorApi.NoEncontrado("El proyecto no existe.");
        }
        return proyecto;
    }

    // El propietario convierte su iniciativa en proyecto (RF-I-PRO-01)
    public async Task<ProyectoDto> CrearAsync(DatosProyectoDto datos, Usuario usuario)
    {
        Iniciativa? iniciativa = await contexto.Initiatives
            .Include(i => i.Members)
            .FirstOrDefaultAsync(i => i.Id == datos.InitiativeId);

        if (iniciativa == null)
        {
            throw ErrorApi.DeValidacion(new List<DetalleError>
            {
                new DetalleError("initiativeId", "La iniciativa no existe.")
            });
        }

        if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede convertir la iniciativa en proyecto.");
        }

        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada.");
        }

        // Una iniciativa solamente puede generar un proyecto (RN-18)
        bool yaTieneProyecto = await contexto.Projects.AnyAsync(p => p.InitiativeId == iniciativa.Id);
        if (yaTieneProyecto)
        {
            throw new ErrorApi(409, "PROJECT_ALREADY_EXISTS", "Esta iniciativa ya se convirtió en proyecto.");
        }

        // Al menos un miembro además del propietario (RN-17). La API lo verifica aunque el cliente
        // oculte el botón
        if (iniciativa.Members.Count(m => m.RemovedAt == null) < 2)
        {
            throw new ErrorApi(409, "NOT_ENOUGH_MEMBERS",
                "Para convertirla en proyecto, el equipo necesita al menos un miembro además del propietario.");
        }

        DateTime ahora = Fechas.Ahora();
        Proyecto proyecto = new Proyecto();
        proyecto.InitiativeId = iniciativa.Id;          // se conserva el vínculo con la iniciativa de origen
        proyecto.OwnerId = iniciativa.OwnerId;
        CopiarDatos(proyecto, datos);
        proyecto.Status = "planning";                   // el estado inicial es Planificación
        proyecto.CreatedAt = ahora;
        proyecto.UpdatedAt = ahora;
        foreach (string tecnologia in datos.Technologies)
        {
            proyecto.Technologies.Add(new TecnologiaDeProyecto { Technology = tecnologia });
        }
        contexto.Projects.Add(proyecto);

        // La iniciativa no se borra: queda marcada como convertida en proyecto
        iniciativa.Status = "converted";
        iniciativa.UpdatedAt = ahora;

        // Un solo SaveChanges: el proyecto, sus tecnologías y el nuevo estado de la iniciativa
        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // UQ_Projects_InitiativeId detiene dos conversiones que lleguen al mismo tiempo
            if (BaseDeDatos.EsDuplicado(error))
            {
                throw new ErrorApi(409, "PROJECT_ALREADY_EXISTS", "Esta iniciativa ya se convirtió en proyecto.");
            }
            throw;
        }

        return await RepresentarAsync(proyecto.Id);
    }

    // Proyectos cuya iniciativa de origen el usuario puede ver completa, con búsqueda y filtros
    public async Task<PaginaDto<ResumenProyectoDto>> ListarAsync(ConsultaProyectosDto filtros, Usuario? usuario)
    {
        IQueryable<Proyecto> consulta = Visibilidad.FiltrarProyectosVisibles(contexto.Projects, usuario);

        // Sin filtro de estado, los proyectos archivados no aparecen (igual que en el catálogo de iniciativas)
        if (filtros.Status != null)
        {
            consulta = consulta.Where(p => p.Status == filtros.Status);
        }
        else
        {
            consulta = consulta.Where(p => p.Status != "archived");
        }

        // La categoría y las competencias son las de la iniciativa de origen
        if (filtros.Category != null) consulta = consulta.Where(p => p.Initiative.Category == filtros.Category);
        if (filtros.Skill != null) consulta = consulta.Where(p => p.Initiative.Skills.Any(c => c.SkillId == filtros.Skill));
        if (filtros.Technology != "") consulta = consulta.Where(p => p.Technologies.Any(t => t.Technology == filtros.Technology));
        if (filtros.Owner != null) consulta = consulta.Where(p => p.OwnerId == filtros.Owner);

        // Búsqueda de texto en el nombre, el objetivo y la descripción
        if (filtros.Q != "")
        {
            consulta = consulta.Where(p => p.Name.Contains(filtros.Q) || p.Objective.Contains(filtros.Q)
                || p.Description.Contains(filtros.Q));
        }

        int total = await consulta.CountAsync();

        IOrderedQueryable<Proyecto> ordenada = filtros.Paginacion.Sort == "oldest"
            ? consulta.OrderBy(p => p.CreatedAt).ThenBy(p => p.Id)
            : consulta.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id);

        List<Proyecto> proyectos = await ConResumen(ordenada.Skip(filtros.Paginacion.Salto).Take(filtros.Paginacion.Size))
            .AsNoTracking()
            .ToListAsync();

        List<ResumenProyectoDto> resumenes = proyectos.Select(p => Representaciones.AResumenProyecto(p)).ToList();
        return filtros.Paginacion.Armar(resumenes, total);
    }

    public async Task<ProyectoDto> ObtenerAsync(string id, Usuario? usuario)
    {
        int? numero = Reglas.LeerId(id);
        Proyecto? proyecto = numero == null
            ? null
            : await ConDetalle(contexto.Projects).AsNoTracking().FirstOrDefaultAsync(p => p.Id == numero);
        if (proyecto == null)
        {
            throw ErrorApi.NoEncontrado("El proyecto no existe.");
        }

        // El proyecto respeta la visibilidad de su iniciativa de origen
        Visibilidad.VerificarAccesoCompleto(proyecto.Initiative, usuario);
        return Representaciones.AProyecto(proyecto);
    }

    // PUT /api/projects/{id} (ruta reservada): el propietario modifica su proyecto. La iniciativa de
    // origen no cambia
    public async Task<ProyectoDto> ActualizarAsync(string id, DatosProyectoDto datos, Usuario usuario)
    {
        Proyecto proyecto = await BuscarAsync(id);

        if (proyecto.OwnerId != usuario.Id)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede modificar este proyecto.");
        }

        if (proyecto.Status == "archived")
        {
            throw new ErrorApi(409, "PROJECT_ARCHIVED", "El proyecto está archivado y no se puede modificar.");
        }

        CopiarDatos(proyecto, datos);
        proyecto.Status = datos.Status!;
        proyecto.UpdatedAt = Fechas.Ahora();

        // Las tecnologías se reemplazan completas, en dos pasos dentro de una transacción (la
        // explicación está en UsuarioServicio.ActualizarAsync)
        using IDbContextTransaction transaccion = await contexto.Database.BeginTransactionAsync();

        contexto.ProjectTechnologies.RemoveRange(proyecto.Technologies.ToList());
        await contexto.SaveChangesAsync();

        foreach (string tecnologia in datos.Technologies)
        {
            proyecto.Technologies.Add(new TecnologiaDeProyecto { Technology = tecnologia });
        }
        await contexto.SaveChangesAsync();

        await transaccion.CommitAsync();

        return await RepresentarAsync(proyecto.Id);
    }

    // DELETE /api/projects/{id} (ruta reservada): el proyecto nunca se borra; se archiva
    public async Task<ProyectoDto> ArchivarAsync(string id, Usuario usuario)
    {
        Proyecto proyecto = await BuscarAsync(id);

        if (proyecto.OwnerId != usuario.Id)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede archivar este proyecto.");
        }

        if (proyecto.Status == "archived")
        {
            throw new ErrorApi(409, "ALREADY_ARCHIVED", "El proyecto ya está archivado.");
        }

        proyecto.Status = "archived";
        proyecto.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();

        return await RepresentarAsync(proyecto.Id);
    }

    // Copia los campos editables que vienen del cliente
    private static void CopiarDatos(Proyecto proyecto, DatosProyectoDto datos)
    {
        proyecto.Name = datos.Name;
        proyecto.Objective = datos.Objective;
        proyecto.Description = datos.Description;
        proyecto.StartDate = datos.StartDate;
        proyecto.EstimatedEndDate = datos.EstimatedEndDate;
        // El repositorio lleva propietario y nombre juntos, o ninguno (restricción CK_Projects_Repository)
        proyecto.RepositoryOwner = datos.Repository?.Owner;
        proyecto.RepositoryName = datos.Repository?.Name;
    }
}
