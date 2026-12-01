// Servicios/AutenticacionServicio.cs
// Registro, inicio y cierre de sesión
// Es autenticacion.servicio.js del servidor de Express.
// Las contraseñas se guardan con bcrypt, un hash lento y con sal: aunque alguien lea la BD, no puede saber la contraseña original.
// La sesión es un JWT firmado (Utilidades/Tokens.cs): iniciar sesión no guarda nada en la base de datos.
using Microsoft.EntityFrameworkCore;

public class AutenticacionServicio
{
    // Rondas de bcrypt (2^10 vueltas): cada ronda más duplica el tiempo del hash
    private const int RondasBcrypt = 10;

    private InnovationHubContext contexto;
    private Tokens tokens;

    public AutenticacionServicio(InnovationHubContext contexto, Tokens tokens)
    {
        this.contexto = contexto;
        this.tokens = tokens;
    }

    public async Task<SesionDto> RegistrarAsync(RegistroDto datos)
    {
        // El correo es único (RN-01). La base no distingue mayúsculas: "ANA@..." y "ana@..." son el mismo
        bool existe = await contexto.Users.AnyAsync(u => u.Email == datos.Email);
        if (existe)
        {
            throw new ErrorApi(409, "EMAIL_TAKEN", "El correo ya pertenece a otra cuenta.");
        }

        DateTime ahora = Fechas.Ahora();
        Usuario usuario = new Usuario();
        usuario.FirstName = datos.Nombres.FirstName;
        usuario.LastName = datos.Nombres.LastName;
        usuario.SecondLastName = Reglas.VacioANulo(datos.Nombres.SecondLastName);
        usuario.Email = datos.Email;
        usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(datos.Password, RondasBcrypt);
        usuario.MemberType = datos.MemberType;
        usuario.Career = datos.Career;
        usuario.Photo = datos.Photo;
        usuario.Role = "user";          // nadie puede registrarse como administrador
        usuario.Status = "active";
        usuario.CreatedAt = ahora;
        usuario.UpdatedAt = ahora;

        contexto.Users.Add(usuario);
        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // Si dos registros con el mismo correo llegan a la vez, la restricción UNIQUE detiene el segundo
            if (BaseDeDatos.EsDuplicado(error))
            {
                throw new ErrorApi(409, "EMAIL_TAKEN", "El correo ya pertenece a otra cuenta.");
            }
            throw;
        }

        string token = tokens.Crear(usuario.Id);
        return new SesionDto(token, Representaciones.AUsuario(usuario, true));
    }

    public async Task<SesionDto> IniciarSesionAsync(InicioSesionDto datos)
    {
        Usuario? usuario = await contexto.Users
            .Include(u => u.Skills).ThenInclude(c => c.Skill)
            .Include(u => u.Interests)
            .FirstOrDefaultAsync(u => u.Email == datos.Email);

        // Verify calcula el hash de la contraseña recibida con la sal guardada y los compara
        bool coincide = usuario != null && BCrypt.Net.BCrypt.Verify(datos.Password, usuario.PasswordHash);

        // El mismo mensaje si falla el correo o la contraseña: así no se revela qué cuentas existen
        if (usuario == null || !coincide)
        {
            throw new ErrorApi(401, "INVALID_CREDENTIALS", "El correo o la contraseña no son correctos.");
        }

        // Solo las cuentas activas pueden usar la plataforma
        if (usuario.Status != "active")
        {
            throw new ErrorApi(403, "ACCOUNT_INACTIVE", "La cuenta está inactiva.");
        }

        string token = tokens.Crear(usuario.Id);
        return new SesionDto(token, Representaciones.AUsuario(usuario, true));
    }

    // Cierra la sesión: guarda el jti del token en RevokedTokens hasta la fecha en que habría vencido.
    // Desde ese momento la API rechaza ese token, aunque su firma siga siendo válida
    public async Task CerrarSesionAsync(DatosToken token)
    {
        DateTime ahora = Fechas.Ahora();

        // SQL Server no borra filas solo (MongoDB tenía el índice TTL): aprovechando cada cierre de
        // sesión, se borran los tokens revocados que ya vencieron, porque ya no sirven de todos modos
        List<TokenRevocado> vencidos = await contexto.RevokedTokens.Where(t => t.ExpiresAt < ahora).ToListAsync();
        contexto.RevokedTokens.RemoveRange(vencidos);

        TokenRevocado revocado = new TokenRevocado();
        revocado.Jti = token.Jti;
        revocado.UserId = token.IdUsuario;
        revocado.ExpiresAt = token.Vence;
        revocado.CreatedAt = ahora;
        contexto.RevokedTokens.Add(revocado);

        try
        {
            await contexto.SaveChangesAsync();
        }
        catch (DbUpdateException error)
        {
            // Si llegan dos cierres de sesión con el mismo token a la vez, la llave primaria detiene el
            // segundo: el token ya quedó revocado, así que no es un error
            if (!BaseDeDatos.EsDuplicado(error))
            {
                throw;
            }
        }
    }

    // Perfil del usuario de la sesión, con el nombre de sus competencias y sus intereses
    public async Task<UsuarioDto> PerfilDeSesionAsync(Usuario usuario)
    {
        Usuario completo = await contexto.Users
            .Include(u => u.Skills).ThenInclude(c => c.Skill)
            .Include(u => u.Interests)
            .FirstAsync(u => u.Id == usuario.Id);
        return Representaciones.AUsuario(completo, true);
    }
}
