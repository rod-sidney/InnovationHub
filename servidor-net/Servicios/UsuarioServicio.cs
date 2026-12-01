// Servicios/UsuarioServicio.cs
// Búsqueda de usuarios, consulta y modificación del perfil y desactivación de la cuenta.
// Es usuarios.servicio.js del servidor de Express
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public class UsuarioServicio
{
    private InnovationHubContext contexto;
    private CompetenciaServicio competencias;
    private AutenticacionServicio autenticacion;

    public UsuarioServicio(InnovationHubContext contexto, CompetenciaServicio competencias,
        AutenticacionServicio autenticacion)
    {
        this.contexto = contexto;
        this.competencias = competencias;
        this.autenticacion = autenticacion;
    }

    public async Task<PaginaDto<UsuarioDto>> BuscarAsync(ConsultaUsuariosDto filtros)
    {
        // Solo se listan cuentas activas
        IQueryable<Usuario> consulta = contexto.Users.Where(u => u.Status == "active");

        // Cada palabra buscada debe aparecer en el nombre o en alguno de los apellidos
        if (filtros.Q != "")
        {
            foreach (string palabra in Regex.Split(filtros.Q, @"\s+"))
            {
                consulta = consulta.Where(u => u.FirstName.Contains(palabra) || u.LastName.Contains(palabra)
                    || (u.SecondLastName != null && u.SecondLastName.Contains(palabra)));
            }
        }
        if (filtros.Skill != null) consulta = consulta.Where(u => u.Skills.Any(c => c.SkillId == filtros.Skill));
        if (filtros.Career != "") consulta = consulta.Where(u => u.Career.Contains(filtros.Career));
        if (filtros.Availability != null) consulta = consulta.Where(u => u.Availability == filtros.Availability);
        if (filtros.MemberType != null) consulta = consulta.Where(u => u.MemberType == filtros.MemberType);

        // El total y la página se piden aparte: la base no envía la tabla completa
        int total = await consulta.CountAsync();

        // El Id desempata: así cada página es siempre la misma
        IOrderedQueryable<Usuario> ordenada = filtros.Paginacion.Sort == "recent"
            ? consulta.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id)
            : consulta.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).ThenBy(u => u.Id);

        List<Usuario> usuarios = await ordenada
            .Skip(filtros.Paginacion.Salto)
            .Take(filtros.Paginacion.Size)
            .Include(u => u.Skills).ThenInclude(c => c.Skill)
            .Include(u => u.Interests)
            .AsNoTracking()
            .ToListAsync();

        return filtros.Paginacion.Armar(usuarios.Select(u => Representaciones.AUsuario(u)).ToList(), total);
    }

    // El perfil con sus competencias e intereses (sin seguimiento: solo se lee)
    private async Task<Usuario?> BuscarPerfilAsync(int id)
    {
        return await contexto.Users
            .Include(u => u.Skills).ThenInclude(c => c.Skill)
            .Include(u => u.Interests)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<UsuarioDto> ObtenerAsync(string id, Usuario usuarioActual)
    {
        int? numero = Reglas.LeerId(id);
        Usuario? usuario = numero == null ? null : await BuscarPerfilAsync(numero.Value);
        if (usuario == null)
        {
            throw ErrorApi.NoEncontrado("El usuario no existe.");
        }

        // El correo solo se muestra en el propio perfil
        bool esPropio = usuario.Id == usuarioActual.Id;
        return Representaciones.AUsuario(usuario, esPropio);
    }

    public async Task<UsuarioDto> ActualizarAsync(string id, PerfilDto datos, Usuario usuarioActual)
    {
        int? numero = Reglas.LeerId(id);
        Usuario? usuario = numero == null
            ? null
            : await contexto.Users.Include(u => u.Skills).Include(u => u.Interests).FirstOrDefaultAsync(u => u.Id == numero);
        if (usuario == null)
        {
            throw ErrorApi.NoEncontrado("El usuario no existe.");
        }

        // Cada persona solo modifica su propio perfil
        if (usuario.Id != usuarioActual.Id)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo puedes modificar tu propio perfil.");
        }

        // El correo identifica la cuenta y no se cambia desde el perfil
        if (datos.Email != "" && datos.Email != usuario.Email)
        {
            throw ErrorApi.DeValidacion(new List<DetalleError>
            {
                new DetalleError("email", "El correo no se puede modificar desde el perfil.")
            });
        }

        await competencias.VerificarAsync(datos.Skills.Select(c => c.SkillId).ToList(), "skills");

        // Solo se copian los campos editables: email, role, memberType y status no cambian
        usuario.FirstName = datos.Nombres.FirstName;
        usuario.LastName = datos.Nombres.LastName;
        usuario.SecondLastName = Reglas.VacioANulo(datos.Nombres.SecondLastName);
        usuario.Career = datos.Career;
        usuario.Description = Reglas.VacioANulo(datos.Description);
        usuario.Availability = datos.Availability;
        usuario.Portfolio = Reglas.VacioANulo(datos.Portfolio);
        usuario.Photo = datos.Photo;
        usuario.UpdatedAt = Fechas.Ahora();

        // Las competencias y los intereses se reemplazan completos: se borran las filas viejas y se
        // insertan las nuevas. Va en dos SaveChanges porque EF toma "react" y "React" como la misma
        // fila: si el borrado y la inserción fueran juntos, un cambio de mayúsculas no se guardaría.
        // La transacción (como BEGIN TRAN y COMMIT en SQL) hace que los dos cuenten como uno solo:
        // si algo falla antes del Commit, se deshace todo y el perfil no queda a medias
        using IDbContextTransaction transaccion = await contexto.Database.BeginTransactionAsync();

        contexto.UserSkills.RemoveRange(usuario.Skills.ToList());      // ToList: una copia de la lista
        contexto.UserInterests.RemoveRange(usuario.Interests.ToList());
        await contexto.SaveChangesAsync();          // UPDATE del usuario y DELETE de las listas viejas

        foreach (CompetenciaDelPerfilDto competencia in datos.Skills)
        {
            usuario.Skills.Add(new CompetenciaDeUsuario { SkillId = competencia.SkillId, Level = competencia.Level });
        }
        foreach (string interes in datos.Interests)
        {
            usuario.Interests.Add(new InteresDeUsuario { Interest = interes });
        }
        await contexto.SaveChangesAsync();          // INSERT de las listas nuevas

        await transaccion.CommitAsync();

        // Se lee de nuevo para responder con el nombre de cada competencia (como populate en Express)
        Usuario actualizado = (await BuscarPerfilAsync(usuario.Id))!;
        return Representaciones.AUsuario(actualizado, true);
    }

    // DELETE /api/users/{id}: desactivar la propia cuenta. La fila no se borra (se conserva el
    // historial: iniciativas, equipos y solicitudes); el estado pasa a inactive y la sesión se cierra
    public async Task DesactivarAsync(string id, Usuario usuarioActual, DatosToken token)
    {
        int? numero = Reglas.LeerId(id);
        Usuario? usuario = numero == null ? null : await contexto.Users.FindAsync(numero.Value);
        if (usuario == null)
        {
            throw ErrorApi.NoEncontrado("El usuario no existe.");
        }

        if (usuario.Id != usuarioActual.Id)
        {
            throw new ErrorApi(403, "FORBIDDEN", "Solo puedes desactivar tu propia cuenta.");
        }

        usuario.Status = "inactive";
        usuario.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();

        // El token con el que se hizo la petición queda revocado, como al cerrar sesión. Cualquier
        // otro token de esta cuenta ya no sirve: la sesión exige una cuenta activa
        await autenticacion.CerrarSesionAsync(token);
    }
}
