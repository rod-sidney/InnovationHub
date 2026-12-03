# Documento de respuestas — Entrega final

Innovation Hub · SOFT-12 Programación Web Avanzada · Sidney Rodríguez Carranza

Los CRUD escogidos son **Iniciativas** (categoría A) y **Solicitudes de participación**
(categoría B).

---

## Pregunta 1. Arquitectura
**"Explique la arquitectura del servidor .NET siguiendo una petición real de su proyecto, por ejemplo crear un registro de su CRUD de la categoría B. Muestre los extractos del controlador, el servicio, el DbContext o la entidad y el DTO, e indique qué responsabilidad tiene cada pieza y en qué orden participa, desde que llega la petición hasta que se envía la respuesta"**

Petición real del CRUD de la categoría B: **crear una solicitud de participación**
(`POST /api/requests`). En React, la pantalla «Solicitar participación» envía el JSON con el rol, la
competencia, la disponibilidad y el mensaje, y el encabezado `Authorization: Bearer <token>`.

**1. Program.cs: el orden de los middlewares.** Toda petición pasa primero por estos pasos, en este orden:

Archivo: `servidor-net/Program.cs`
```csharp
app.UseCors();                              // primero, para que también los errores lleven CORS
app.UseMiddleware<ManejoDeErrores>();       // envuelve todo lo que viene después
app.UseMiddleware<LectorDeJson>();          // lee el cuerpo JSON (como express.json)
app.MapControllers();                       // las rutas de los controladores
app.MapFallback("{*ruta}", ManejoDeErrores.RutaNoEncontradaAsync);   // si ninguna coincidió: 404
```

CORS deja pasar solo al cliente de `localhost:5173`. `ManejoDeErrores` envuelve todo lo que sigue para
atrapar cualquier error. `LectorDeJson` lee el cuerpo y lo deja guardado en la petición. Después,
`MapControllers` busca el controlador cuya ruta coincide: `[Route("api/requests")]` + `[HttpPost]`.

**2. La sesión.** Antes de entrar al método corre el atributo `[RequerirSesion]`, que está sobre la clase
del controlador. Revisa el token y, si no es válido, responde 401 sin entrar al método:

Archivo: `servidor-net/Middlewares/Autenticacion.cs`
```csharp
public class RequerirSesionAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate siguiente)
    {
        await Sesion.RequerirAsync(contexto.HttpContext);
        await siguiente();      // como next() en Express: sigue con el método del controlador
    }
}
```

**3. El controlador.** Recibe el servicio por el constructor y no toca la base de datos: valida, llama al
servicio y traduce el resultado a la respuesta (201 con la solicitud creada).

Archivo: `servidor-net/Controladores/SolicitudesController.cs`
```csharp
    private SolicitudServicio servicio;

    public SolicitudesController(SolicitudServicio servicio)
    {
        this.servicio = servicio;
    }

    // POST /api/requests
    [HttpPost]
    public async Task<IActionResult> Crear()
    {
        DatosSolicitudDto datos = SolicitudesValidacion.ValidarSolicitud(CuerpoJson.Del(HttpContext), true);
        SolicitudDto solicitud = await servicio.CrearAsync(datos, Sesion.UsuarioActual(HttpContext));
        return StatusCode(201, solicitud);
    }
```

La validación revisa cada campo con los mismos mensajes que tenía Express. Si hay errores, lanza un
solo 400 con todos los campos; si no, devuelve el DTO de entrada `DatosSolicitudDto`.

**4. El servicio.** Aplica las reglas de negocio (la iniciativa existe, el usuario puede verla, no es el
propietario, no está archivada, no es miembro, no tiene otra solicitud pendiente, el equipo no está
lleno) y después crea la entidad con `Add` y `SaveChangesAsync`, como en los laboratorios:

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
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
```

**5. El DbContext y la entidad.** El servicio recibe el `InnovationHubContext` por su constructor. Su
`DbSet` `Requests` representa la tabla `Requests`. `SaveChangesAsync` envía el `INSERT` y copia el `Id`
nuevo a la entidad.

Archivo: `servidor-net/Datos/InnovationHubContext.cs`
```csharp
    public DbSet<Solicitud> Requests => Set<Solicitud>();
```

**6. La respuesta.** El servicio vuelve a leer la solicitud con sus datos relacionados y la convierte en
el DTO de salida con `Representaciones.ASolicitud`. El controlador responde `StatusCode(201, solicitud)`
y ASP.NET Core lo convierte en JSON camelCase.

**7. Si algo falla.** El servicio no devuelve el error: lo lanza (`throw new ErrorApi(409, ...)`). El
middleware lo atrapa y responde con el formato del contrato:

Archivo: `servidor-net/Middlewares/ManejoDeErrores.cs`
```csharp
        try
        {
            await siguiente(http);
        }
        catch (ErrorApi error)
        {
            // Errores previstos: los lanzan las validaciones y los servicios
            await ResponderAsync(http, error.Status, error.Codigo, error.Message, error.Detalles);
        }
```

| Pieza | Responsabilidad | Orden |
|---|---|---|
| `Program.cs` | Registra los servicios y arma la cadena de middlewares | 1 |
| `[RequerirSesion]` | Exige un token válido (401) y una cuenta activa (403) | 2 |
| `SolicitudesController` | Lee la petición, llama a la validación y al servicio, responde 201 | 3 |
| `SolicitudesValidacion` | Revisa los campos y arma el DTO de entrada | 4 |
| `SolicitudServicio` | Reglas de negocio y operaciones con EF | 5 |
| `InnovationHubContext` | Traduce las operaciones a SQL y guarda | 6 |
| `Representaciones` + DTO | Arman la respuesta campo por campo | 7 |
| `ManejoDeErrores` | Convierte cualquier error en `{ "error": { ... } }` | si algo falla |

---

## Pregunta 2. Entity Framework
**"Muestre una relación entre tablas de sus CRUD (una llave foránea o una tabla intermedia) en su script SQL o en su migración, cómo la representan sus entidades y su DbContext, y una consulta con EF que la use: explique qué SQL genera y en qué momento se ejecuta. Muestre además un método que modifique datos y explique cómo sabe EF qué debe guardar al llamar a SaveChangesAsync"**

**La relación.** Una solicitud pertenece a una iniciativa: es una llave foránea de `Requests` hacia
`Initiatives`. En el script SQL:

Archivo: `servidor-net/sql/01-crear-base.sql`
```sql
    CONSTRAINT PK_Requests PRIMARY KEY (Id),
    -- Sin CASCADE: una iniciativa con solicitudes no se borra, se archiva (RN-09)
    CONSTRAINT FK_Requests_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id),
    CONSTRAINT FK_Requests_Users FOREIGN KEY (RequesterId) REFERENCES Users (Id),
    CONSTRAINT FK_Requests_Skills FOREIGN KEY (SkillId) REFERENCES Skills (Id),
```

**En las entidades** la relación es una propiedad con la llave (`InitiativeId`) y una propiedad de
navegación (`Initiative`). Por la convención de nombres (navegación `Initiative` + `Id`), EF reconoce
solo la llave foránea:

Archivo: `servidor-net/Modelos/Solicitud.cs`
```csharp
    public int Id { get; set; }
    public int InitiativeId { get; set; }
    public int RequesterId { get; set; }
    public int SkillId { get; set; }
```

Archivo: `servidor-net/Modelos/Solicitud.cs`
```csharp
    // Navegaciones: la iniciativa, quien solicita y la competencia que aporta
    public Iniciativa Initiative { get; set; } = null!;
    public Usuario Requester { get; set; } = null!;
    public Competencia Skill { get; set; } = null!;
```

**Una consulta que usa la relación.** Las solicitudes recibidas son las que llegan a mis propias
iniciativas. Filtro por el dueño de la iniciativa navegando por la relación:

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
            // Todas las iniciativas del usuario: EF lo convierte en un JOIN con Initiatives
            consulta = contexto.Requests.Where(s => s.Initiative.OwnerId == usuario.Id);
```

Después se cuenta, se ordena y se pide una sola página:

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
        int total = await consulta.CountAsync();

        IOrderedQueryable<Solicitud> ordenada = paginacion.Sort == "oldest"
            ? consulta.OrderBy(s => s.CreatedAt).ThenBy(s => s.Id)
            : consulta.OrderByDescending(s => s.CreatedAt).ThenBy(s => s.Id);

        List<Solicitud> solicitudes = await ConRelaciones(ordenada.Skip(paginacion.Salto).Take(paginacion.Size))
            .AsNoTracking()
            .ToListAsync();
```

Este es el SQL que genera EF (copiado de la consola de la API con el registro de comandos activado):

```sql
SELECT COUNT(*)
FROM [Requests] AS [r]
INNER JOIN [Initiatives] AS [i] ON [r].[InitiativeId] = [i].[Id]
WHERE [i].[OwnerId] = @usuario_Id AND [r].[Status] = @filtros_Status

SELECT ...
FROM [Requests] AS [r]
INNER JOIN [Initiatives] AS [i] ON [r].[InitiativeId] = [i].[Id]
WHERE [i].[OwnerId] = @usuario_Id AND [r].[Status] = @filtros_Status
ORDER BY [r].[CreatedAt] DESC, [r].[Id]
OFFSET @p ROWS FETCH NEXT @p3 ROWS ONLY
```

`s.Initiative.OwnerId` se convirtió en un `INNER JOIN` con `Initiatives`, y `Skip`/`Take` en
`OFFSET ... FETCH NEXT`: la base devuelve solo la página.
**¿Cuándo se ejecuta?** `Where`, `OrderBy`, `Skip` y `Take` solo arman la consulta (un `IQueryable`); nada viaja a SQL Server hasta `CountAsync()` (el primer `SELECT`) y `ToListAsync()` (el segundo). Los valores van como parámetros (`@usuario_Id`), no se pegan en el texto del SQL.

**Un método que modifica datos.** Modificar una solicitud pendiente sigue el patrón traer, cambiar y
guardar. Primero la traigo con `FindAsync`:

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
        int? numero = Reglas.LeerId(id);
        Solicitud? solicitud = numero == null ? null : await contexto.Requests.FindAsync(numero.Value);
```

Después cambio sus propiedades y guardo:

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
        // No cambian la iniciativa, el solicitante ni la fecha original
        solicitud.Role = datos.Role;
        solicitud.SkillId = datos.SkillId;
        solicitud.Availability = datos.Availability;
        solicitud.Message = Reglas.VacioANulo(datos.Message);
        solicitud.UpdatedAt = Fechas.Ahora();
        await contexto.SaveChangesAsync();
```

**¿Cómo sabe EF qué guardar?** Cuando `FindAsync` carga la solicitud, el contexto empieza a darle
seguimiento: guarda una copia de los valores originales. Al llamar `SaveChangesAsync`, compara cada
propiedad con esa copia, marca la entidad como modificada y arma un `UPDATE` solo con las columnas que
cambiaron. Este es el SQL real:

```sql
UPDATE [Requests] SET [Availability] = @p0, [Message] = @p1, [Role] = @p2, [SkillId] = @p3, [UpdatedAt] = @p4
OUTPUT 1
WHERE [Id] = @p5;
```

No aparecen `Status`, `InitiativeId` ni `CreatedAt` porque no cambiaron. En las consultas que solo leen
uso `AsNoTracking()` para que EF no guarde esas copias.

---

## Pregunta 3. DTO
**"Muestre una entidad y los DTO de entrada y de salida de una misma ruta. Explique qué campos difieren y por qué, en qué lugar convierte la entidad en DTO y qué problema tendría si la ruta devolviera la entidad directamente"**

Uso la ruta `POST /api/requests`. La entidad es la fila de la tabla `Requests` (ver la pregunta 2):
tiene todas las columnas, las llaves como números y las navegaciones a otras entidades.

Los **DTO** de la misma ruta:

Archivo: `servidor-net/Dtos/SolicitudDtos.cs`
```csharp
// SALE: una solicitud de participación (sección 4.9 del contrato)
public record SolicitudDto(string Id, string Status, string Role, string Message, string Availability,
    CompetenciaDto Skill, IniciativaDeSolicitudDto Initiative, UsuarioDelEquipoDto Requester,
    string? ResponseComment, string? DecidedAt, string CreatedAt, string UpdatedAt);

// ENTRA: el cuerpo de POST /api/requests y de PUT /api/requests/{id}, ya validado.
// InitiativeId es null al modificar: la iniciativa de una solicitud no cambia
public record DatosSolicitudDto(int? InitiativeId, string Role, int SkillId, string Availability, string Message);
```

**Por qué los campos difieren:**

| Campo | Entidad `Solicitud` | Entrada `DatosSolicitudDto` | Salida `SolicitudDto` |
|---|---|---|---|
| `Id` | `int` | no viene: lo genera la base | `string` («7»): el contrato dice que el id es texto |
| `RequesterId` | `int` | no viene: sale del token | va dentro de `Requester`, con nombre y competencias |
| `Status` | `string` | no viene: siempre empieza en `pending` | sí |
| `InitiativeId` | `int` | `int?`: null al modificar | `Initiative` con id, título y propietario |
| `SkillId` | `int` | `int` | `Skill` con id, nombre y categoría |
| `Message` | `string?` (NULL en la base) | `string` | `""` si está vacío, como Express |
| Fechas | `DateTime` | no vienen: las pone el servidor | texto ISO: `"2026-10-20T14:00:00.000Z"` |

La entrada no trae `Id`, `RequesterId`, `Status` ni fechas a propósito: así el cliente no puede enviar
una solicitud a nombre de otra persona ni crearla ya aceptada.

**Dónde se convierte.** El JSON se convierte en `DatosSolicitudDto` en la validación (el último
`return new DatosSolicitudDto(...)` de `ValidarSolicitud`). El DTO se convierte en entidad en el
servicio (el `new Solicitud()` de la pregunta 1). La entidad se convierte en DTO de salida aquí:

Archivo: `servidor-net/Utilidades/Representaciones.cs`
```csharp
        return new SolicitudDto(
            solicitud.Id.ToString(),
            solicitud.Status,
            solicitud.Role,
            solicitud.Message ?? "",
            solicitud.Availability,
            ACompetencia(solicitud.Skill),
            iniciativa,
            AUsuarioDelEquipo(solicitud.Requester),
            solicitud.ResponseComment,
            Fechas.Iso(solicitud.DecidedAt),
            Fechas.Iso(solicitud.CreatedAt),
            Fechas.Iso(solicitud.UpdatedAt));
```

**Qué pasaría si la ruta devolviera la entidad.** La navegación `Requester` es la entidad `Usuario`
completa: saldrían el `PasswordHash` y el correo de quien solicita. Además, las navegaciones se
apuntan entre sí (la solicitud lleva su iniciativa, la iniciativa a su equipo, cada integrante a su
usuario...), así que el JSON podría formar un ciclo. También se rompería el contrato: los id saldrían
como números, las fechas en otro formato y los nombres de las columnas quedarían a la vista. Con el
DTO solo sale lo que el contrato pide, aunque la consulta haya cargado más datos.

---

## Pregunta 4. Records
**"Muestre al menos dos records de su proyecto. Explique por qué usó record y no class en esos casos, qué significa que sean inmutables, qué genera el compilador a partir de la declaración posicional y por qué las entidades de EF no se declaran como records"**

Dos records de mi proyecto:

Archivo: `servidor-net/Dtos/CompetenciaDtos.cs`
```csharp
// SALE: una competencia del catálogo (sección 4.3 del contrato)
public record CompetenciaDto(string Id, string Name, string Category);
```

Archivo: `servidor-net/Dtos/SolicitudDtos.cs`
```csharp
public record DatosSolicitudDto(int? InitiativeId, string Role, int SkillId, string Availability, string Message);
```

**Por qué record y no class.** Un DTO solo transporta datos de un lado a otro: no tiene lógica ni
cambia después de crearse. El record se escribe en una línea, compara por valor (dos `CompetenciaDto`
con los mismos datos son iguales) y es inmutable.

**Qué significa que sean inmutables.** Las propiedades de un record posicional solo se pueden asignar al
crearlo. `datos.Role = "otro"` no compila. Si se necesita uno distinto, se crea una copia con `with`:
`datos with { Role = "otro" }`. Así nadie puede cambiar los datos ya validados en medio del camino.

**Qué genera el compilador.** De la línea `record CompetenciaDto(string Id, string Name, string Category)`
el compilador crea:
- un constructor con esos tres parámetros, en ese orden;
- tres propiedades públicas `{ get; init; }`;
- `Equals`, `GetHashCode` y los operadores `==` y `!=`, que comparan valor por valor;
- `ToString()`, que muestra `CompetenciaDto { Id = 2, Name = React, Category = ... }`;
- `Deconstruct`, para escribir `var (id, nombre, categoria) = competencia;`;
- lo necesario para la expresión `with`.

**Por qué las entidades no son records.** Entity Framework necesita cambiar las propiedades después de
cargar la entidad: el patrón traer, cambiar y guardar de la pregunta 2 hace `solicitud.Role = ...`, y
con propiedades `init` no se podría. Además, una entidad se identifica por su llave (dos objetos con el
mismo `Id` son la misma fila), no por el valor de todos sus campos: si `Solicitud` comparara por valor,
el seguimiento de cambios del contexto se confundiría cuando cambia una propiedad. Por eso las clases
de `Modelos/` son `class` con `{ get; set; }`.

**Un caso especial.** Los resúmenes y detalles de iniciativas y proyectos (`ResumenIniciativaDto` y
`DetalleIniciativaDto`, `ResumenProyectoDto` y `ProyectoDto`) también son records, pero no posicionales:

Archivo: `servidor-net/Dtos/IniciativaDtos.cs`
```csharp
public record DetalleIniciativaDto : ResumenIniciativaDto
```

El detalle hereda del resumen (tiene todos sus campos y otros más), y `Representaciones` llena los
campos uno por uno. Por eso usan `{ get; set; }`: son records, pero mutables.

---

## Pregunta 5. Comparación de los dos servidores y de las dos bases de datos
**"Muestre la misma operación en sus dos servidores (Express con MongoDB y ASP.NET Core con EF Core y SQL Server). Explique qué tuvo que construir a mano en uno que el otro resuelve por usted, cómo se guardaba una relación concreta del dominio en MongoDB (documento incrustado o referencia) y cómo se guarda ahora en tablas, y qué se ganó y qué se perdió con cada sistema de base de datos"**

La misma operación en los dos servidores: **aceptar una solicitud** (`PATCH /api/requests/{id}/status`
con `"status": "accepted"`). La persona entra al equipo y la iniciativa pasa a «en formación».

**Cómo se guardaba la relación en MongoDB.** El equipo vivía **incrustado** en el documento de la
iniciativa, en dos arreglos: los integrantes actuales y los retirados.

Archivo: `servidor/src/modelos/Iniciativa.js`
```js
// Integrante actual del equipo: referencia al usuario, rol y fecha de incorporación
const esquemaMiembro = new mongoose.Schema({
    user: { type: ObjectId, ref: 'User', required: true },
    role: { type: String, required: true, trim: true },
    joinedAt: { type: Date, default: Date.now }
}, { _id: false });
```

**Cómo se guarda ahora en tablas.** Cada integrante es una fila de `InitiativeMembers` con llave foránea
a la iniciativa y al usuario. El retiro ya no pasa a otro arreglo: se marca con `RemovedAt`.

Archivo: `servidor-net/sql/01-crear-base.sql`
```sql
CREATE TABLE InitiativeMembers (
    Id             INT IDENTITY(1, 1) NOT NULL,
    InitiativeId   INT           NOT NULL,
    UserId         INT           NOT NULL,
    Role           NVARCHAR(60)  NOT NULL,
    JoinedAt       DATETIME2     NOT NULL,
    RemovedAt      DATETIME2     NULL,
    RemovalReason  NVARCHAR(300) NULL,
```

**La operación en Express:**

Archivo: `servidor/src/servicios/solicitudes.servicio.js`
```js
    iniciativa.members.push({ user: solicitud.requester, role: solicitud.role, joinedAt: new Date() });

    // Con el primer integrante aceptado, el equipo empieza a formarse
    if (iniciativa.status === 'published') {
        iniciativa.status = 'team_building';
    }

    await iniciativa.save();
```

Archivo: `servidor/src/servicios/solicitudes.servicio.js`
```js
    await solicitud.save();
```

**La operación en .NET:**

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
        iniciativa.Members.Add(new MiembroDeIniciativa { UserId = solicitud.RequesterId, Role = solicitud.Role, JoinedAt = ahora });
```

Archivo: `servidor-net/Servicios/SolicitudServicio.cs`
```csharp
        // Un solo SaveChanges: el nuevo integrante, el estado de la iniciativa y el de la solicitud
        // se guardan juntos (en una transacción) o no se guarda ninguno
        try
        {
            await contexto.SaveChangesAsync();
        }
```

**Qué tuve que construir a mano en uno que el otro resuelve por mí:**
- **Guardar todo junto.** En Express hay dos guardados separados: primero `iniciativa.save()` y después
  `solicitud.save()`. Si el segundo fallaba, la persona quedaba en el equipo con la solicitud todavía
  pendiente. En .NET, EF junta el `INSERT` del integrante y los dos `UPDATE` en un solo
  `SaveChangesAsync`, dentro de una transacción: o se guarda todo o nada.
- **No repetir integrantes.** En MongoDB la regla vivía solo en el código (`members.some(...)`). En SQL
  Server, además del código, lo garantiza la base con un índice único filtrado
  (`UX_InitiativeMembers_Actual`, `WHERE RemovedAt IS NULL`).
- **Al revés, en .NET tuve que construir a mano** lo que Express traía listo: la lectura del cuerpo
  JSON con sus errores (`express.json` → `LectorDeJson`) y el manejo uniforme de errores
  (`ManejoDeErrores`). También pasar los id de ObjectId a números.

**Qué se ganó y qué se perdió:**

| | MongoDB (documento) | SQL Server (tablas) |
|---|---|---|
| Se gana | La iniciativa se lee con su equipo de una sola vez, sin JOIN. Agregar un campo no requiere cambiar un esquema. | Integridad: una llave foránea no puede apuntar a un usuario que no existe, y `CHECK` y `UNIQUE` frenan los datos inválidos. Transacciones, y consultas entre tablas con JOIN (por ejemplo, las solicitudes recibidas). |
| Se pierde | Un `ObjectId` puede apuntar a algo borrado; las reglas dependen del código; cambiar dos documentos no es atómico; los arreglos crecen dentro del documento. | Más tablas y más código para el mapeo (entidades, contexto, DTO). Hay que unir tablas para armar la respuesta, y cambiar el esquema exige scripts. |
