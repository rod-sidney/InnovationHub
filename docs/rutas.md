# Diseño de dos rutas de lectura sobre SQL Server

Este documento diseña cómo el servidor de la entrega final responderá dos rutas `GET` del contrato
(`docs/api-contract.md`) leyendo las tablas de SQL Server (`docs/modelo-datos.md`). Las dos funcionan
sin iniciar sesión (acceso "Opcional": un visitante ve las iniciativas públicas).

| Ruta | Qué devuelve | Relación muchos a muchos que muestra |
|---|---|---|
| `GET /api/initiatives` | El catálogo: una página de iniciativas en resumen | Las competencias de cada iniciativa (`InitiativeSkills`) |
| `GET /api/initiatives/{id}` | El detalle de una iniciativa | Las competencias de la iniciativa, el equipo (`InitiativeMembers`) y las competencias de cada integrante (`UserSkills`) |

Los ejemplos usan los datos de prueba del «Plan de migración» (paso 5) y una persona sin sesión.

> **Nota (entrega final):** los ejemplos son para entender cómo funcionan las rutas. La API de .NET
> carga todos los datos del Avance 2 (`servidor-net/basedatos/02-datos-prueba.sql`), con otros `Id`,
> y arma estas consultas con LINQ de Entity Framework Core en lugar de SQL escrito a mano: están en
> `servidor-net/Servicios/IniciativaServicio.cs` (`ListarAsync` y `ObtenerAsync`).

Reglas que valen para las dos rutas:

- **Identificadores como texto.** En SQL Server los `Id` son números, pero el servidor los envía como
  texto (`"id": "2"`), igual que el contrato pide hoy con los ObjectId. El cliente no nota el cambio.
- **Nombre completo.** `fullName` se arma con `CONCAT_WS(' ', FirstName, LastName, SecondLastName)`,
  que une las partes con un espacio y se salta el segundo apellido si está vacío: lo mismo que hace
  hoy `nombreCompleto()` en Express.
- **Orden de las listas.** En MongoDB un arreglo guarda el orden en que se escribió; en SQL las filas
  no tienen un orden propio. Por eso cada consulta lleva `ORDER BY`: las competencias y las etiquetas
  van en orden alfabético y el equipo empieza por el propietario. El contrato no fija el orden de esas
  listas, así que el cliente funciona igual.
- **Fechas.** Las columnas `DATETIME2` están en UTC y se envían en ISO 8601, como Express:
  `"2026-08-31T15:00:00.000Z"`.
- **Varias consultas pequeñas en vez de un solo JOIN gigante.** Si se unieran en un solo `JOIN` la
  iniciativa, sus competencias y sus etiquetas, cada iniciativa saldría repetida una vez por cada
  combinación (2 competencias × 3 etiquetas = 6 filas). Con una consulta por lista, cada dato sale una
  sola vez y el servidor arma el JSON.

## Ruta 1 — `GET /api/initiatives` (catálogo)

### Qué devuelve

Una página (`Page<InitiativeSummary>`, secciones 1.5 y 4.5 del contrato) con las iniciativas que el
visitante puede ver: las públicas que no están archivadas, de la más reciente a la más antigua (el
orden por defecto, `sort=recent`). Ejemplo: `GET /api/initiatives?page=1&size=10`.

### Tablas que lee

- `Initiatives`: los datos del resumen, el filtro de visibilidad y el orden.
- `Users`: el propietario de cada iniciativa (relación 1 a muchos por `OwnerId`).
- `InitiativeMembers`: solo para contar cuántas personas hay en el equipo (`memberCount`).
- `InitiativeSkills` y `Skills`: las competencias de cada iniciativa (muchos a muchos).
- `InitiativeTags`: las etiquetas de cada iniciativa.

### Consultas SQL

```sql
DECLARE @page INT = 1, @size INT = 10;

-- a) La página: iniciativas públicas no archivadas, con su propietario y el tamaño de su equipo.
--    OFFSET salta las filas de las páginas anteriores y FETCH NEXT toma solo las de esta página.
--    i.Id desempata cuando dos iniciativas tienen la misma fecha, para que las páginas no se mezclen.
SELECT i.Id, i.Title, i.Type, i.Category, i.Summary, i.Visibility, i.Status,
       u.Id AS OwnerId,
       CONCAT_WS(' ', u.FirstName, u.LastName, u.SecondLastName) AS OwnerFullName,
       u.Photo AS OwnerPhoto,
       (SELECT COUNT(*) FROM InitiativeMembers AS m
        WHERE m.InitiativeId = i.Id AND m.RemovedAt IS NULL) AS MemberCount,
       i.MemberLimit, i.Image, i.CreatedAt, i.UpdatedAt
FROM Initiatives AS i
INNER JOIN Users AS u ON u.Id = i.OwnerId
WHERE i.Visibility = 'public' AND i.Status <> 'archived'
ORDER BY i.CreatedAt DESC, i.Id
OFFSET (@page - 1) * @size ROWS FETCH NEXT @size ROWS ONLY;

-- b) El total de resultados con el mismo filtro (para total y totalPages)
SELECT COUNT(*) AS Total
FROM Initiatives AS i
WHERE i.Visibility = 'public' AND i.Status <> 'archived';

-- c) Las competencias de las iniciativas de la página (muchos a muchos).
--    Los Id del IN son los que devolvió la consulta a).
SELECT ic.InitiativeId, s.Id, s.Name, s.Category
FROM InitiativeSkills AS ic
INNER JOIN Skills AS s ON s.Id = ic.SkillId
WHERE ic.InitiativeId IN (2, 1)
ORDER BY ic.InitiativeId, s.Name;

-- d) Las etiquetas de esas mismas iniciativas
SELECT InitiativeId, Tag
FROM InitiativeTags
WHERE InitiativeId IN (2, 1)
ORDER BY InitiativeId, Tag;
```

Con los datos de prueba, la consulta a) devuelve dos filas: la iniciativa 2 (creada el 31 de agosto)
y la 1 (creada el 18 de agosto). La iniciativa 3 es privada y la 4 es restringida, así que un
visitante no las ve. La consulta b) da 2.

### Cómo se arma la respuesta

| Campo del JSON | De dónde sale |
|---|---|
| `data[].id` | `Initiatives.Id`, convertido a texto |
| `title`, `type`, `category`, `summary`, `visibility`, `status`, `memberLimit`, `image`, `createdAt`, `updatedAt` | Columnas de `Initiatives` (consulta a) |
| `tags` | Consulta d), las filas de esa iniciativa |
| `skills` | Consulta c): `{ id, name, category }` de cada competencia |
| `owner` | Consulta a): `{ id: OwnerId, fullName: OwnerFullName, photo: OwnerPhoto }` |
| `memberCount` | Consulta a): el conteo de `InitiativeMembers` sin `RemovedAt` |
| `availableSlots` | Lo calcula el servidor: `memberLimit - memberCount` (nunca menos de 0) |
| `access` | Siempre `"summary"`: el catálogo nunca incluye la descripción ni el equipo |
| `page`, `size` | Los parámetros de la petición (o 1 y 10 por defecto) |
| `total` | Consulta b) |
| `totalPages` | Lo calcula el servidor: `total / size` redondeado hacia arriba |

### JSON que respondería

```json
{
  "data": [
    {
      "id": "2",
      "title": "Plataforma de tutorías cruzadas entre pares",
      "type": "idea",
      "category": "education",
      "summary": "Espacio virtual donde estudiantes avanzados ofrecen acompañamiento académico a compañeros de primeros ingresos en materias de programación.",
      "tags": ["React", "Retención estudiantil", "Tutorías"],
      "visibility": "public",
      "status": "converted",
      "skills": [
        {"id": "1", "name": "JavaScript", "category": "Desarrollo de software"},
        {"id": "2", "name": "React", "category": "Desarrollo de software"},
        {"id": "9", "name": "SQL", "category": "Datos e inteligencia artificial"}
      ],
      "owner": {"id": "3", "fullName": "Lucía Méndez Araya", "photo": null},
      "memberCount": 4,
      "memberLimit": 5,
      "availableSlots": 1,
      "image": "https://picsum.photos/id/17/800/450",
      "createdAt": "2026-08-31T15:00:00.000Z",
      "updatedAt": "2026-08-31T15:00:00.000Z",
      "access": "summary"
    },
    {
      "id": "1",
      "title": "Red de huertas hidropónicas urbanas",
      "type": "idea",
      "category": "sustainability",
      "summary": "Sistema IoT de monitoreo automático de nutrientes y humedad para huertas sostenibles en espacios reducidos del campus.",
      "tags": ["Agricultura urbana", "IoT", "Sostenibilidad"],
      "visibility": "public",
      "status": "published",
      "skills": [
        {"id": "14", "name": "Internet de las Cosas (IoT)", "category": "Hardware e infraestructura"},
        {"id": "7", "name": "Python", "category": "Desarrollo de software"}
      ],
      "owner": {"id": "1", "fullName": "Carla Montero Ruiz", "photo": "https://picsum.photos/id/64/150/150"},
      "memberCount": 1,
      "memberLimit": 4,
      "availableSlots": 3,
      "image": "https://picsum.photos/id/12/800/450",
      "createdAt": "2026-08-18T15:00:00.000Z",
      "updatedAt": "2026-08-18T15:00:00.000Z",
      "access": "summary"
    }
  ],
  "page": 1,
  "size": 10,
  "total": 2,
  "totalPages": 1
}
```

Con `GET /api/initiatives?page=2&size=1`, la consulta a) usa `OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY`:
salta la iniciativa 2 y devuelve solo la 1, con `"page": 2`, `"size": 1`, `"total": 2` y
`"totalPages": 2`. La base de datos envía solo esa fila; el servidor nunca descarga todas las
iniciativas para cortarlas después.

## Ruta 2 — `GET /api/initiatives/{id}` (detalle)

### Qué devuelve

El detalle de una iniciativa (`InitiativeView`, secciones 4.6 y 4.7 del contrato). El ejemplo es
`GET /api/initiatives/2`, "Plataforma de tutorías cruzadas entre pares": es pública, así que un
visitante la ve completa (`"access": "full"`), con su equipo y el proyecto que generó (TutorHub).

### Tablas que lee

- `Initiatives` y `Users`: la iniciativa y su propietario.
- `InitiativeSkills` y `Skills`: las competencias que requiere (muchos a muchos).
- `InitiativeTags`: sus etiquetas.
- `InitiativeMembers` y `Users`: el equipo actual, con el rol y la fecha de ingreso (muchos a muchos
  con datos propios).
- `UserSkills` y `Skills`: las competencias de cada integrante, con su nivel (muchos a muchos con
  datos propios).
- `Projects`: el proyecto que generó la iniciativa, si existe.

### Consultas SQL

```sql
DECLARE @id INT = 2;

-- a) La iniciativa y su propietario
SELECT i.Id, i.Title, i.Type, i.Category, i.Summary, i.Description, i.Problem, i.Beneficiaries,
       i.Visibility, i.Status, i.MemberLimit, i.Image, i.CreatedAt, i.UpdatedAt,
       u.Id AS OwnerId,
       CONCAT_WS(' ', u.FirstName, u.LastName, u.SecondLastName) AS OwnerFullName,
       u.Photo AS OwnerPhoto
FROM Initiatives AS i
INNER JOIN Users AS u ON u.Id = i.OwnerId
WHERE i.Id = @id;

-- b) Las competencias que requiere (muchos a muchos: Initiatives -> InitiativeSkills -> Skills)
SELECT s.Id, s.Name, s.Category
FROM InitiativeSkills AS ic
INNER JOIN Skills AS s ON s.Id = ic.SkillId
WHERE ic.InitiativeId = @id
ORDER BY s.Name;

-- c) Las etiquetas
SELECT Tag
FROM InitiativeTags
WHERE InitiativeId = @id
ORDER BY Tag;

-- d) El equipo actual (muchos a muchos con datos propios), empezando por el propietario
SELECT u.Id AS UserId,
       CONCAT_WS(' ', u.FirstName, u.LastName, u.SecondLastName) AS FullName,
       u.Photo, u.Career, m.Role, m.JoinedAt,
       CASE WHEN u.Id = i.OwnerId THEN 1 ELSE 0 END AS IsOwner
FROM InitiativeMembers AS m
INNER JOIN Users AS u ON u.Id = m.UserId
INNER JOIN Initiatives AS i ON i.Id = m.InitiativeId
WHERE m.InitiativeId = @id AND m.RemovedAt IS NULL
ORDER BY IsOwner DESC, m.JoinedAt, m.Id;

-- e) Las competencias de cada integrante, con su nivel (muchos a muchos: UserSkills)
SELECT us.UserId, s.Id, s.Name, s.Category, us.Level
FROM UserSkills AS us
INNER JOIN Skills AS s ON s.Id = us.SkillId
INNER JOIN InitiativeMembers AS m ON m.UserId = us.UserId
WHERE m.InitiativeId = @id AND m.RemovedAt IS NULL
ORDER BY us.UserId, s.Name;

-- f) El proyecto que generó (si no hay fila, projectId es null)
SELECT Id
FROM Projects
WHERE InitiativeId = @id;
```

### Recorrido de la ruta sobre las tablas

1. **Buscar la iniciativa** (consulta a). Si no hay fila, responde `404 NOT_FOUND`.
2. **Revisar la visibilidad.** La iniciativa 2 es `public`, así que el visitante la ve completa. Si
   fuera `institutional`, `restricted` o `private`, un visitante recibiría `401 UNAUTHENTICATED` y el
   servidor no haría las demás consultas (sección 3 del contrato).
3. **Competencias de la iniciativa** (consulta b): de `Initiatives` pasa a la tabla intermedia
   `InitiativeSkills` y de ahí a `Skills`. Da JavaScript, React y SQL.
4. **Etiquetas** (consulta c): React, Retención estudiantil y Tutorías.
5. **Equipo** (consulta d): de `Initiatives` pasa a `InitiativeMembers` y de ahí a `Users`. Da 4
   personas: Lucía (propietaria), Felipe, Daniela y Andrés. `memberCount` es 4.
6. **Competencias de cada integrante** (consulta e): de `Users` pasa a `UserSkills` y de ahí a
   `Skills`. Da 3 competencias por persona, cada una con su nivel.
7. **Proyecto** (consulta f): la iniciativa 2 generó el proyecto 1, así que `projectId` es `"1"`.
8. **Relación del visitante** (`viewer`): sin sesión, `isOwner` y `isMember` son `false` y
   `pendingRequestId` es `null`, sin consultar nada. Con sesión, el servidor buscaría la solicitud
   pendiente de esa persona: `SELECT Id FROM Requests WHERE InitiativeId = @id AND RequesterId =
   @usuario AND Status = 'pending'`.

### Cómo se arma la respuesta

| Campo del JSON | De dónde sale |
|---|---|
| `id`, `title`, `type`, `category`, `summary`, `visibility`, `status`, `memberLimit`, `image`, `createdAt`, `updatedAt`, `description`, `problem`, `beneficiaries` | Columnas de `Initiatives` (consulta a) |
| `tags` | Consulta c) |
| `skills` | Consulta b) |
| `owner` | Consulta a): `{ id, fullName, photo }` del propietario |
| `memberCount` | Cantidad de filas de la consulta d) |
| `availableSlots` | `memberLimit - memberCount` (nunca menos de 0) |
| `access` | `"full"`, porque el visitante puede ver la iniciativa completa |
| `members[].user` | Consulta d) (`id`, `fullName`, `photo`, `career`) más sus competencias de la consulta e) |
| `members[].role`, `members[].joinedAt` | Columnas de `InitiativeMembers` (consulta d) |
| `members[].isOwner` | Columna calculada `IsOwner` de la consulta d) |
| `projectId` | Consulta f), como texto, o `null` si no hay proyecto |
| `viewer` | Sin sesión: `{ "isOwner": false, "isMember": false, "pendingRequestId": null }` |

### JSON que respondería

```json
{
  "id": "2",
  "title": "Plataforma de tutorías cruzadas entre pares",
  "type": "idea",
  "category": "education",
  "summary": "Espacio virtual donde estudiantes avanzados ofrecen acompañamiento académico a compañeros de primeros ingresos en materias de programación.",
  "tags": ["React", "Retención estudiantil", "Tutorías"],
  "visibility": "public",
  "status": "converted",
  "skills": [
    {"id": "1", "name": "JavaScript", "category": "Desarrollo de software"},
    {"id": "2", "name": "React", "category": "Desarrollo de software"},
    {"id": "9", "name": "SQL", "category": "Datos e inteligencia artificial"}
  ],
  "owner": {"id": "3", "fullName": "Lucía Méndez Araya", "photo": null},
  "memberCount": 4,
  "memberLimit": 5,
  "availableSlots": 1,
  "image": "https://picsum.photos/id/17/800/450",
  "createdAt": "2026-08-31T15:00:00.000Z",
  "updatedAt": "2026-08-31T15:00:00.000Z",
  "access": "full",
  "description": "La curva de aprendizaje en las materias introductorias de programación y tecnología suele ser muy pronunciada, ocasionando episodios de frustración y altas tasas de deserción durante los primeros ciclos universitarios. Aunque existen profesores y asistentes, a menudo la explicación recibida de un par, quien comparte un lenguaje más cercano a las vivencias del estudiante, resulta ser el recurso didáctico más empático y efectivo.\n\nLa propuesta consiste en construir una plataforma web que conecte proactivamente a estudiantes experimentados, dispuestos a compartir sus conocimientos, con aquellos que requieren apoyo académico puntual. El sistema permitirá agendar sesiones de tutoría virtuales o presenciales en tiempo real, filtrar mentores por áreas de dominio (como lógica de programación, bases de datos o desarrollo web) y contará con un sistema de calificación y retroalimentación bidireccional.\n\nEl desarrollo implicará la creación de una aplicación robusta utilizando React para el frontend y SQL para la gestión de usuarios, horarios y el almacenamiento del progreso. A largo plazo, se espera que esta plataforma logre institucionalizarse como el sistema oficial de acompañamiento estudiantil, fortaleciendo la retención y el tejido de apoyo mutuo dentro de la comunidad.",
  "problem": "Muchos estudiantes de primer ingreso abandonan los cursos de programación por falta de un acompañamiento cercano.",
  "beneficiaries": "Estudiantes de primeros cuatrimestres y tutores voluntarios",
  "members": [
    {
      "user": {
        "id": "3",
        "fullName": "Lucía Méndez Araya",
        "photo": null,
        "career": "Desarrollo de Software",
        "skills": [
          {
            "skill": {"id": "1", "name": "JavaScript", "category": "Desarrollo de software"},
            "level": "advanced"
          },
          {
            "skill": {"id": "2", "name": "React", "category": "Desarrollo de software"},
            "level": "intermediate"
          },
          {
            "skill": {"id": "9", "name": "SQL", "category": "Datos e inteligencia artificial"},
            "level": "basic"
          }
        ]
      },
      "role": "Propietario",
      "joinedAt": "2026-08-31T15:00:00.000Z",
      "isOwner": true
    },
    {
      "user": {
        "id": "4",
        "fullName": "Felipe Arce Navarro",
        "photo": null,
        "career": "Desarrollo de Software",
        "skills": [
          {"skill": {"id": "6", "name": "CSS", "category": "Desarrollo de software"}, "level": "basic"},
          {
            "skill": {"id": "1", "name": "JavaScript", "category": "Desarrollo de software"},
            "level": "intermediate"
          },
          {"skill": {"id": "2", "name": "React", "category": "Desarrollo de software"}, "level": "advanced"}
        ]
      },
      "role": "Frontend",
      "joinedAt": "2026-08-28T15:00:00.000Z",
      "isOwner": false
    },
    {
      "user": {
        "id": "5",
        "fullName": "Daniela Vega Chaves",
        "photo": null,
        "career": "Ingeniería del Software",
        "skills": [
          {
            "skill": {"id": "4", "name": "Express", "category": "Desarrollo de software"},
            "level": "intermediate"
          },
          {
            "skill": {"id": "10", "name": "MongoDB", "category": "Datos e inteligencia artificial"},
            "level": "basic"
          },
          {"skill": {"id": "3", "name": "Node.js", "category": "Desarrollo de software"}, "level": "advanced"}
        ]
      },
      "role": "Backend",
      "joinedAt": "2026-08-28T15:00:00.000Z",
      "isOwner": false
    },
    {
      "user": {
        "id": "6",
        "fullName": "Andrés Castro Fallas",
        "photo": null,
        "career": "Tecnologías de Información",
        "skills": [
          {
            "skill": {"id": "8", "name": "Bases de datos", "category": "Datos e inteligencia artificial"},
            "level": "intermediate"
          },
          {"skill": {"id": "16", "name": "Linux", "category": "Hardware e infraestructura"}, "level": "basic"},
          {
            "skill": {"id": "9", "name": "SQL", "category": "Datos e inteligencia artificial"},
            "level": "advanced"
          }
        ]
      },
      "role": "Base de datos",
      "joinedAt": "2026-08-28T15:00:00.000Z",
      "isOwner": false
    }
  ],
  "projectId": "1",
  "viewer": {"isOwner": false, "isMember": false, "pendingRequestId": null}
}
```
