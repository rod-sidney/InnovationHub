# Investigación: Entity Framework Core en el diseño de Innovation Hub

## 1. Datos relacionados: `Select`, `Include` y `AsNoTracking`

**`Include` (carga diligente)** trae las entidades completas y, en la misma consulta, las relacionadas
que se le piden. Para el detalle de una iniciativa (`GET /api/initiatives/{id}`):

```csharp
var iniciativa = await context.Initiatives
    .Include(i => i.Owner).Include(i => i.Skills)
    .Include(i => i.Members).ThenInclude(m => m.User)
    .FirstOrDefaultAsync(i => i.Id == id);
```

Funciona, pero trae todas las columnas: también el `PasswordHash` y el `Email` del propietario y
de cada integrante, que la respuesta no debe incluir.

**`Select` (proyección)** describe la forma exacta del resultado, y EF Core arma un SQL que trae solo
esas columnas:

```csharp
var detalle = await context.Initiatives
    .Where(i => i.Id == id)
    .Select(i => new {
        i.Id, i.Title, i.Visibility,
        Owner = new { i.Owner.Id, i.Owner.FirstName, i.Owner.LastName, i.Owner.Photo },
        Skills = i.Skills.OrderBy(s => s.Name).Select(s => new { s.Id, s.Name, s.Category }),
        Members = i.Members.Where(m => m.RemovedAt == null).Select(m => new { m.UserId, m.Role })
    })
    .FirstOrDefaultAsync();
```

- **`Select` conviene para leer y responder** (las rutas `GET`): trae menos datos y nunca envía un
  campo interno por accidente, porque solo sale lo que se escribió.
- **`Include` conviene para modificar**: cuando se necesitan las entidades completas para cambiarlas y
  guardarlas con `SaveChanges`, como en `PUT /api/initiatives/{id}`.
- **`AsNoTracking`**: por defecto EF Core "sigue" cada entidad que carga (guarda una copia para saber
  qué cambió al llamar `SaveChanges`), y eso gasta tiempo y memoria. En una consulta que solo lee,
  `.AsNoTracking()` quita ese trabajo. Si la consulta usa `Select` y devuelve objetos que no son
  entidades, como el ejemplo, EF Core no les hace seguimiento, así que no hace falta.

## 2. Muchos a muchos con datos propios

Una relación muchos a muchos siempre usa una tabla intermedia. Lo que cambia es si esa tabla
necesita una clase en C#:

- **Sin clase**, cuando la tabla intermedia solo tiene las dos llaves: `InitiativeSkills
  (InitiativeId, SkillId)`. Basta una lista en cada lado (`Initiative.Skills` y `Skill.Initiatives`) y
  EF Core maneja la tabla solo: `iniciativa.Skills.Add(competencia)`.
- **Con entidad intermedia**, cuando la tabla guarda datos de la relación (payload): sin una clase
  no hay cómo leerlos ni escribirlos. `UserSkills` guarda el nivel de cada usuario en cada
  competencia (clase `UserSkill { UserId, SkillId, Level }`), e `InitiativeMembers` guarda el rol,
  la fecha de ingreso y el retiro, con su propio `Id` porque una persona puede volver después de
  retirarse (clase `InitiativeMember`).

## 3. Paginación en la base de datos

`Skip(n)` salta las primeras `n` filas y `Take(m)` toma las siguientes `m`. Para el catálogo:

```csharp
var pagina = await context.Initiatives
    .Where(i => i.Visibility == "public" && i.Status != "archived")
    .OrderByDescending(i => i.CreatedAt).ThenBy(i => i.Id)
    .Skip((page - 1) * size).Take(size)
    .ToListAsync();
```

La documentación de EF Core indica que `Skip` y `Take` corresponden a `OFFSET` y `LIMIT` en SQL. SQL
Server no usa `LIMIT`: según su documentación de `ORDER BY`, se escribe `OFFSET` (filas que se saltan)
y `FETCH NEXT` (filas que se devuelven). La consulta anterior termina así:
`ORDER BY i.CreatedAt DESC, i.Id OFFSET @p0 ROWS FETCH NEXT @p1 ROWS ONLY`.

- **El orden debe ser único.** La base no garantiza ningún orden si no se le pide; si dos iniciativas
  tienen la misma fecha, una podría repetirse entre páginas o perderse. Por eso se desempata con el `Id`.
- **No se pagina en memoria.** Si se llama `ToListAsync()` antes de `Skip` y `Take`, la base envía
  **todas** las iniciativas y el servidor bota casi todas: se gasta memoria, red y tiempo, y el problema
  crece con los datos (con pocos datos de prueba no se nota). Paginando en la base solo viaja la página;
  el `total` sale aparte con `CountAsync()`.

## Fuentes

Microsoft. (2021a, 11 de noviembre). *Carga diligente de datos relacionados*. Microsoft Learn.
https://learn.microsoft.com/es-es/ef/core/querying/related-data/eager

Microsoft. (2021b, 1 de octubre). *Consultas eficientes*. Microsoft Learn.
https://learn.microsoft.com/es-es/ef/core/performance/efficient-querying

Microsoft. (2021c, 19 de diciembre). *Paginación*. Microsoft Learn.
https://learn.microsoft.com/es-es/ef/core/querying/pagination

Microsoft. (2023a, 30 de marzo). *Relaciones de varios a varios*. Microsoft Learn.
https://learn.microsoft.com/es-es/ef/core/modeling/relationships/many-to-many

Microsoft. (2023b, 15 de marzo). *Seguimiento en comparación con consultas de No-Tracking*.
Microsoft Learn. https://learn.microsoft.com/es-es/ef/core/querying/tracking

Microsoft. (2026, 16 de septiembre). *SELECT: cláusula ORDER BY (Transact-SQL)*. Microsoft Learn.
https://learn.microsoft.com/es-es/sql/t-sql/queries/select-order-by-clause-transact-sql
