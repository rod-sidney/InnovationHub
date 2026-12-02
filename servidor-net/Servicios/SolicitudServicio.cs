// Servicios/SolicitudServicio.cs
// Solicitudes de participación: registro, consulta, listados, modificación, cancelación, aceptación y rechazo
// Es solicitudes.servicio.js del servidor de Express
using Microsoft.EntityFrameworkCore;

public class SolicitudServicio
{
    private InnovationHubContext contexto;

    public SolicitudServicio(InnovationHubContext contexto)
    {
        this.contexto = contexto;
    }

    // Los datos relacionados que necesita la representación de una solicitud (sección 4.9)
    private static IQueryable<Solicitud> ConRelaciones(IQueryable<Solicitud> consulta)
    {
        return consulta
            .Include(s => s.Initiative)
            .Include(s => s.Skill)
            .Include(s => s.Requester).ThenInclude(u => u.Skills).ThenInclude(c => c.Skill);
    }

    // Lee una solicitud con sus datos relacionados y la convierte en el objeto del contrato
    private async Task<SolicitudDto> RepresentarAsync(int id)
    {
        Solicitud solicitud = await ConRelaciones(contexto.Requests).AsNoTracking().FirstAsync(s => s.Id == id);
        return Representaciones.ASolicitud(solicitud);
    }

    // Busca una solicitud para verificar reglas y modificarla. Si no existe, 404
    private async Task<Solicitud> BuscarAsync(string id)
    {
        int? numero = Reglas.LeerId(id);
        Solicitud? solicitud = numero == null ? null : await contexto.Requests.FindAsync(numero.Value);
        if (solicitud == null)
        {
            throw ErrorApi.NoEncontrado("La solicitud no existe.");
        }
        return solicitud;
    }

    // La competencia ofrecida debe ser una de las que requiere la iniciativa (necesita sus Skills)
    private static void VerificarCompetenciaOfrecida(Iniciativa iniciativa, int idCompetencia)
    {
        bool esRequerida = iniciativa.Skills.Any(c => c.SkillId == idCompetencia);
        if (!esRequerida)
        {
            throw ErrorApi.DeValidacion(new List<DetalleError>
            {
                new DetalleError("skillId", "La competencia debe ser una de las que requiere la iniciativa.")
            });
        }
    }

    // Una página de solicitudes según una consulta ya filtrada
    private async Task<PaginaDto<SolicitudDto>> PaginarAsync(IQueryable<Solicitud> consulta, Paginacion paginacion)
    {
        int total = await consulta.CountAsync();

        IOrderedQueryable<Solicitud> ordenada = paginacion.Sort == "oldest"
            ? consulta.OrderBy(s => s.CreatedAt).ThenBy(s => s.Id)
            : consulta.OrderByDescending(s => s.CreatedAt).ThenBy(s => s.Id);

        List<Solicitud> solicitudes = await ConRelaciones(ordenada.Skip(paginacion.Salto).Take(paginacion.Size))
            .AsNoTracking()
            .ToListAsync();

        return paginacion.Armar(solicitudes.Select(s => Representaciones.ASolicitud(s)).ToList(), total);
    }

    // Registrar una solicitud de participación
    public async Task<SolicitudDto> CrearAsync(DatosSolicitudDto datos, Usuario usuario)
    {
        Iniciativa? iniciativa = await contexto.Initiatives
            .Include(i => i.Skills)
            .Include(i => i.Members)
            .FirstOrDefaultAsync(i => i.Id == datos.InitiativeId);

        // Un identificador dentro del cuerpo que no existe es un dato inválido (400), no un 404
        if (iniciativa == null)
        {
            throw ErrorApi.DeValidacion(new List<DetalleError>
            {
                new DetalleError("initiativeId", "La iniciativa no existe.")
            });
        }

        // No se puede solicitar en una iniciativa que el usuario no puede ver
        if (Visibilidad.NivelDeAcceso(iniciativa, usuario) == null)
        {
            throw new ErrorApi(403, "FORBIDDEN", "No tienes acceso a esta iniciativa.");
        }

        // El propietario no solicita participación en su propia iniciativa
        if (Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "OWN_INITIATIVE", "No puedes solicitar participación en tu propia iniciativa.");
        }

        VerificarCompetenciaOfrecida(iniciativa, datos.SkillId);

        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada y no recibe solicitudes.");
        }

        // No se entra dos veces al mismo equipo
        if (Visibilidad.EsMiembro(iniciativa, usuario))
        {
            throw new ErrorApi(409, "ALREADY_MEMBER", "Ya formas parte del equipo de esta iniciativa.");
        }

        // Una sola solicitud pendiente por usuario e iniciativa (RN-11)
        bool tienePendiente = await contexto.Requests.AnyAsync(s =>
            s.InitiativeId == iniciativa.Id && s.RequesterId == usuario.Id && s.Status == "pending");
        if (tienePendiente)
        {
            throw new ErrorApi(409, "PENDING_REQUEST_EXISTS", "Ya tienes una solicitud pendiente para esta iniciativa.");
        }

        if (iniciativa.Members.Count(m => m.RemovedAt == null) >= iniciativa.MemberLimit)
        {
            throw new ErrorApi(409, "TEAM_FULL", "El equipo ya no tiene espacios disponibles.");
        }

        DateTime ahora = Fechas.Ahora();
        Solicitud solicitud = new Solicitud();
        solicitud.InitiativeId = iniciativa.Id;
        solicitud.RequesterId = usuario.Id;
        solicitud.SkillId = datos.SkillId;
        solicitud.Role = datos.Role;
        solicitud.Availability = datos.Availability;
        solicitud.Message = Reglas.VacioANulo(datos.Message);
        solicitud.Status = "pending";
        solicitud.CreatedAt = ahora;
        solicitud.UpdatedAt = ahora;
        contexto.Requests.Add(solicitud);

        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // El índice único filtrado UX_Requests_Pendiente detiene una segunda solicitud pendiente
            // enviada al mismo tiempo
            if (BaseDeDatos.EsDuplicado(error))
            {
                throw new ErrorApi(409, "PENDING_REQUEST_EXISTS", "Ya tienes una solicitud pendiente para esta iniciativa.");
            }
            throw;
        }

        return await RepresentarAsync(solicitud.Id);
    }

    // Solicitudes que envió el usuario de la sesión
    public async Task<PaginaDto<SolicitudDto>> ListarEnviadasAsync(ConsultaEnviadasDto filtros, Usuario usuario)
    {
        IQueryable<Solicitud> consulta = contexto.Requests.Where(s => s.RequesterId == usuario.Id);
        if (filtros.Status != null) consulta = consulta.Where(s => s.Status == filtros.Status);
        if (filtros.Initiative != null) consulta = consulta.Where(s => s.InitiativeId == filtros.Initiative);
        return await PaginarAsync(consulta, filtros.Paginacion);
    }

    // Solicitudes recibidas en las iniciativas de las que el usuario es propietario
    public async Task<PaginaDto<SolicitudDto>> ListarRecibidasAsync(ConsultaRecibidasDto filtros, Usuario usuario)
    {
        IQueryable<Solicitud> consulta;

        if (filtros.Initiative != null)
        {
            // Esta iniciativa sí se verifica, porque además decide el permiso (contrato, sección 1.2)
            Iniciativa? iniciativa = await contexto.Initiatives.FindAsync(filtros.Initiative.Value);
            if (iniciativa == null)
            {
                throw ErrorApi.DeValidacion(new List<DetalleError>
                {
                    new DetalleError("initiative", "La iniciativa no existe.")
                });
            }
            if (!Visibilidad.EsPropietario(iniciativa, usuario))
            {
                throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede ver las solicitudes de esta iniciativa.");
            }
            consulta = contexto.Requests.Where(s => s.InitiativeId == iniciativa.Id);
        }
        else
        {
            // Todas las iniciativas del usuario: EF lo convierte en un JOIN con Initiatives
            consulta = contexto.Requests.Where(s => s.Initiative.OwnerId == usuario.Id);
        }

        if (filtros.Status != null) consulta = consulta.Where(s => s.Status == filtros.Status);
        if (filtros.Skill != null) consulta = consulta.Where(s => s.SkillId == filtros.Skill);
        if (filtros.Role != "") consulta = consulta.Where(s => s.Role.Contains(filtros.Role));

        return await PaginarAsync(consulta, filtros.Paginacion);
    }

    // La consultan el solicitante y el propietario de la iniciativa
    public async Task<SolicitudDto> ObtenerAsync(string id, Usuario usuario)
    {
        int? numero = Reglas.LeerId(id);
        Solicitud? solicitud = numero == null
            ? null
            : await ConRelaciones(contexto.Requests).AsNoTracking().FirstOrDefaultAsync(s => s.Id == numero);
        if (solicitud == null)
        {
            throw ErrorApi.NoEncontrado("La solicitud no existe.");
        }

        bool esDuenoDeLaIniciativa = solicitud.Initiative.OwnerId == usuario.Id;
        if (solicitud.RequesterId != usuario.Id && !esDuenoDeLaIniciativa)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el solicitante y el propietario de la iniciativa pueden ver esta solicitud.");
        }

        return Representaciones.ASolicitud(solicitud);
    }

    // El solicitante modifica su solicitud mientras está pendiente
    public async Task<SolicitudDto> ActualizarAsync(string id, DatosSolicitudDto datos, Usuario usuario)
    {
        Solicitud solicitud = await BuscarAsync(id);

        if (solicitud.RequesterId != usuario.Id)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo quien envió la solicitud puede modificarla.");
        }

        Iniciativa iniciativa = await contexto.Initiatives.Include(i => i.Skills).FirstAsync(i => i.Id == solicitud.InitiativeId);
        VerificarCompetenciaOfrecida(iniciativa, datos.SkillId);

        // Una solicitud aceptada, rechazada o cancelada ya no se modifica
        if (solicitud.Status != "pending")
        {
            throw new ErrorApi(409, "REQUEST_NOT_PENDING", "Solo se pueden modificar las solicitudes pendientes.");
        }

        // No cambian la iniciativa, el solicitante ni la fecha original
        solicitud.Role = datos.Role;
        solicitud.SkillId = datos.SkillId;
        solicitud.Availability = datos.Availability;
        solicitud.Message = Reglas.VacioANulo(datos.Message);
        solicitud.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();

        return await RepresentarAsync(solicitud.Id);
    }

    // Al aceptar, el solicitante entra al equipo con el rol que pidió y la fecha de hoy
    private static void IncorporarAlEquipo(Iniciativa iniciativa, Solicitud solicitud, DateTime ahora)
    {
        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada y no admite cambios.");
        }

        // No se entra dos veces al mismo equipo
        bool yaEsMiembro = iniciativa.Members.Any(m => m.RemovedAt == null && m.UserId == solicitud.RequesterId);
        if (yaEsMiembro)
        {
            throw new ErrorApi(409, "ALREADY_MEMBER", "Esa persona ya forma parte del equipo.");
        }

        if (iniciativa.Members.Count(m => m.RemovedAt == null) >= iniciativa.MemberLimit)
        {
            throw new ErrorApi(409, "TEAM_FULL", "El equipo ya no tiene espacios disponibles.");
        }

        iniciativa.Members.Add(new MiembroDeIniciativa { UserId = solicitud.RequesterId, Role = solicitud.Role, JoinedAt = ahora });

        // Con el primer integrante aceptado, el equipo empieza a formarse
        if (iniciativa.Status == "published")
        {
            iniciativa.Status = "team_building";
        }
        iniciativa.UpdatedAt = ahora;
    }

    // Cancelar (el solicitante), aceptar o rechazar (el propietario de la iniciativa)
    public async Task<SolicitudDto> CambiarEstadoAsync(string id, CambioDeEstadoDto datos, Usuario usuario)
    {
        Solicitud solicitud = await BuscarAsync(id);
        Iniciativa iniciativa = await contexto.Initiatives.Include(i => i.Members).FirstAsync(i => i.Id == solicitud.InitiativeId);

        if (datos.Status == "cancelled")
        {
            if (solicitud.RequesterId != usuario.Id)
            {
                throw new ErrorApi(403, "FORBIDDEN", "Solo quien envió la solicitud puede cancelarla.");
            }
        }
        else if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario de la iniciativa puede aceptar o rechazar solicitudes.");
        }

        // Solo las solicitudes pendientes se cancelan o se resuelven
        if (solicitud.Status != "pending")
        {
            throw new ErrorApi(409, "REQUEST_NOT_PENDING", "La solicitud ya no está pendiente.");
        }

        DateTime ahora = Fechas.Ahora();
        if (datos.Status == "accepted")
        {
            IncorporarAlEquipo(iniciativa, solicitud, ahora);
        }

        // La solicitud se conserva con su nuevo estado (trazabilidad), no se borra
        solicitud.Status = datos.Status;
        if (datos.Status != "cancelled")
        {
            solicitud.DecidedAt = ahora;
            solicitud.ResponseComment = Reglas.VacioANulo(datos.Comment);
        }
        solicitud.UpdatedAt = ahora;

        // Un solo SaveChanges: el nuevo integrante, el estado de la iniciativa y el de la solicitud
        // se guardan juntos (en una transacción) o no se guarda ninguno
        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // El índice único filtrado UX_InitiativeMembers_Actual detiene un integrante repetido
            if (BaseDeDatos.EsDuplicado(error))
            {
                throw new ErrorApi(409, "ALREADY_MEMBER", "Esa persona ya forma parte del equipo.");
            }
            throw;
        }

        return await RepresentarAsync(solicitud.Id);
    }
}
