// Servicios/EquipoServicio.cs
// Consulta del equipo de una iniciativa, retiro de miembros y cambio de rol.
// Es equipo.servicio.js del servidor de Express
// El equipo está en la tabla InitiativeMembers: los integrantes actuales tienen RemovedAt en null; al retirarse, la fila se queda con la fecha y el motivo (el historial no se borra)
public class EquipoServicio
{
    private InnovationHubContext contexto;
    private IniciativaServicio iniciativas;

    public EquipoServicio(InnovationHubContext contexto, IniciativaServicio iniciativas)
    {
        this.contexto = contexto;
        this.iniciativas = iniciativas;
    }

    // el equipo de la iniciativa, con filtros opcionales por competencia y rol
    public async Task<List<MiembroDto>> ListarAsync(string id, ConsultaEquipoDto filtros, Usuario? usuario)
    {
        Iniciativa iniciativa = await iniciativas.BuscarCompletaAsync(id);

        // el equipo es parte del detalle completo de la iniciativa
        Visibilidad.VerificarAccesoCompleto(iniciativa, usuario);

        List<MiembroDto> equipo = Representaciones.AEquipo(iniciativa.Members, iniciativa.OwnerId);

        // El equipo es pequeño (máximo 20), así que estos filtros se aplican sobre la lista en memoria
        if (filtros.Skill != null)
        {
            string idCompetencia = filtros.Skill.Value.ToString();
            equipo = equipo.Where(m => m.User.Skills.Any(c => c.Skill.Id == idCompetencia)).ToList();
        }
        if (filtros.Role != "")
        {
            equipo = equipo.Where(m => Reglas.ContieneTexto(m.Role, filtros.Role)).ToList();
        }

        return equipo;
    }

    // Busca al integrante actual con ese id de usuario dentro del equipo; si no está, 404
    private static MiembroDeIniciativa BuscarIntegrante(Iniciativa iniciativa, string idUsuario)
    {
        int? numero = Reglas.LeerId(idUsuario);
        MiembroDeIniciativa? miembro = iniciativa.Members.FirstOrDefault(m => m.RemovedAt == null && m.UserId == numero);
        if (miembro == null)
        {
            throw ErrorApi.NoEncontrado("Esa persona no forma parte del equipo.");
        }
        return miembro;
    }

    // el propietario retira a un miembro; el retiro queda en el historial
    public async Task RetirarAsync(string id, string idUsuario, string motivo, Usuario usuario)
    {
        Iniciativa iniciativa = await iniciativas.BuscarAsync(id);

        if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede retirar miembros del equipo.");
        }

        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada y no admite cambios.");
        }

        // el propietario no puede retirarse mediante esta operación
        if (Reglas.LeerId(idUsuario) == iniciativa.OwnerId)
        {
            throw new ErrorApi(409, "OWNER_CANNOT_LEAVE", "El propietario no puede retirarse de su propio equipo.");
        }

        MiembroDeIniciativa miembro = BuscarIntegrante(iniciativa, idUsuario);

        // No se borra la fila: se marca la fecha y el motivo del retiro
        DateTime ahora = Fechas.Ahora();
        miembro.RemovedAt = ahora;
        miembro.RemovalReason = Reglas.VacioANulo(motivo);
        iniciativa.UpdatedAt = ahora;

        // Si solo queda el propietario, la iniciativa deja de estar "en formación de equipo"
        int quedan = iniciativa.Members.Count(m => m.RemovedAt == null);
        if (quedan == 1 && iniciativa.Status == "team_building")
        {
            iniciativa.Status = "published";
        }

        await contexto.SaveChangesAsync();
    }

    // PATCH /api/initiatives/{id}/members/{userId} (ruta reservada para la entrega final): el
    // propietario cambia el rol de un integrante del equipo actual
    public async Task<MiembroDto> CambiarRolAsync(string id, string idUsuario, string rol, Usuario usuario)
    {
        Iniciativa iniciativa = await iniciativas.BuscarAsync(id);

        if (!Visibilidad.EsPropietario(iniciativa, usuario))
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo el propietario puede cambiar el rol de los integrantes.");
        }

        if (iniciativa.Status == "archived")
        {
            throw new ErrorApi(409, "INITIATIVE_ARCHIVED", "La iniciativa está archivada y no admite cambios.");
        }

        MiembroDeIniciativa miembro = BuscarIntegrante(iniciativa, idUsuario);
        miembro.Role = rol;
        iniciativa.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();

        // Se lee de nuevo el equipo para responder con los datos del integrante (sección 4.8)
        Iniciativa completa = await iniciativas.BuscarCompletaAsync(id);
        MiembroDeIniciativa actualizado = completa.Members.First(m => m.Id == miembro.Id);
        return Representaciones.AMiembro(actualizado, completa.OwnerId);
    }
}
