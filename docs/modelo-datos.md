# Modelo de datos

Este documento tiene dos partes:

1. [MongoDB (Avance 2)](#1-mongodb-avance-2): cómo se guarda hoy la información y por qué cada
   relación se resolvió con documentos embebidos o con referencias.
2. [Modelo relacional en SQL Server (Tarea 3)](#2-modelo-relacional-en-sql-server-tarea-3): el mismo
   dominio pasado a tablas para la entrega final (diagrama, tablas y plan de migración).

# 1. MongoDB (Avance 2)

Esta parte describe cómo se guarda la información de Innovation Hub en MongoDB y por qué cada
relación se resolvió con **documentos embebidos** o con **referencias**. Los nombres de colecciones y
campos están en inglés, igual que el contrato de la API (`docs/api-contract.md`), para que el mismo
vocabulario se use en la base de datos, en el servidor y en el cliente.

## Criterio general

- **Se embebe** cuando la información pertenece a un solo documento, tiene un tamaño acotado y casi
  siempre se lee junto con él (por ejemplo, los miembros del equipo dentro de su iniciativa).
- **Se referencia** cuando la información es una entidad independiente, se consulta por separado,
  puede crecer sin límite o se comparte entre varios documentos (por ejemplo, los usuarios, las
  competencias del catálogo y las solicitudes).
- No se copian datos que puedan cambiar (como el nombre de un usuario) dentro de otros documentos:
  se guarda el identificador y el servidor completa los datos al responder (`populate` de Mongoose).

## Diagrama de colecciones

```
users ───────────────┐ owner (1)            skills (catálogo)
  │ skills[] ────────┼───────────────────────▲   ▲
  │  {skill, level}  │                       │   │
  │                  ▼                       │   │
  │            initiatives ── skills[] ──────┘   │
  │              │ members[]  {user, role, joinedAt}      (embebido)
  │              │ removedMembers[] {user, role, ...}     (embebido)
  │              │                                │
  │   requester  ▼ initiative                     │ skill
  └────────▶ requests ────────────────────────────┘
                 ▲
  projects ── initiative (1 a 1, índice único)
  revokedTokens ── user
```

## Colecciones

### `users`

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | Identificador generado por MongoDB |
| `firstName`, `lastName`, `secondLastName` | String | El segundo apellido es opcional |
| `email` | String | Único (índice único), se guarda en minúsculas; no se modifica desde el perfil |
| `passwordHash` | String | Hash de bcrypt; `select: false` para que nunca salga en una consulta normal |
| `memberType` | String | `student`, `teacher` o `staff` |
| `role` | String | `user` o `admin`; al registrarse siempre es `user` |
| `career` | String | Carrera o área profesional |
| `description` | String | Descripción personal |
| `skills` | [{ `skill`: ObjectId → skills, `level`: String }] | **Embebido con referencia** (ver decisión 1) |
| `interests` | [String] | Lista de textos cortos |
| `availability` | String o null | `low` (menos de 5 h), `medium` (5 a 10 h), `high` (más de 10 h) |
| `portfolio` | String | Enlace opcional |
| `photo` | String o null | Foto reducida en formato data URL o enlace |
| `status` | String | `active` o `inactive` |
| `createdAt`, `updatedAt` | Date | Los genera Mongoose (`timestamps`) |

### `skills` (catálogo de competencias)

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | |
| `name` | String | Único (índice único) |
| `category` | String | Por ejemplo, "Desarrollo de software" o "Diseño" |

### `initiatives`

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | |
| `title`, `summary`, `description` | String | Obligatorios |
| `problem`, `beneficiaries` | String | Opcionales |
| `type` | String | `idea`, `need` o `challenge` (RN-04) |
| `category` | String | `technology`, `education`, `sustainability`, `social_impact`, `business`, `health`, `culture` u `other` |
| `visibility` | String | `public`, `institutional`, `restricted` o `private`; exactamente uno (RN-05) |
| `status` | String | `published`, `team_building`, `converted` o `archived` (`draft` queda reservado) |
| `tags` | [String] | Etiquetas |
| `skills` | [ObjectId → skills] | **Referencias** al catálogo (ver decisión 2) |
| `owner` | ObjectId → users | **Referencia**; exactamente un propietario (RN-02) |
| `members` | [{ `user`: ObjectId → users, `role`: String, `joinedAt`: Date }] | **Embebido**: equipo actual, incluye al propietario (RN-16) |
| `removedMembers` | [{ `user`, `role`, `joinedAt`, `removedAt`, `reason` }] | **Embebido**: historial de retiros |
| `memberLimit` | Number | Cantidad estimada de integrantes (1 a 20) |
| `image` | String o null | Imagen reducida (data URL) o enlace |
| `createdAt`, `updatedAt` | Date | `timestamps` |

### `requests` (solicitudes de participación)

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | |
| `initiative` | ObjectId → initiatives | **Referencia** |
| `requester` | ObjectId → users | **Referencia** |
| `skill` | ObjectId → skills | Competencia principal que ofrece |
| `role` | String | Rol que desea desempeñar |
| `availability` | String | Mismos valores que en `users` |
| `message` | String | Mensaje de presentación |
| `status` | String | `pending`, `accepted`, `rejected` o `cancelled` |
| `responseComment` | String | Comentario opcional del propietario al resolver |
| `decidedAt` | Date o null | Fecha de la decisión del propietario |
| `createdAt`, `updatedAt` | Date | `timestamps` |

Índice único parcial `{ initiative: 1, requester: 1 }` solo para los documentos con `status: "pending"`:
la base de datos impide que exista una segunda solicitud pendiente del mismo usuario para la misma
iniciativa (RN-11), aunque dos peticiones lleguen al mismo tiempo.

### `projects`

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | |
| `initiative` | ObjectId → initiatives | **Referencia** con índice único: una iniciativa genera un solo proyecto (RN-18) |
| `owner` | ObjectId → users | Copia del propietario de la iniciativa (ver decisión 6) |
| `name`, `objective`, `description` | String | |
| `technologies` | [String] | Tecnologías previstas |
| `startDate` | Date | Fecha de inicio |
| `estimatedEndDate` | Date o null | Fecha estimada de finalización (opcional) |
| `status` | String | `planning`, `in_progress`, `paused`, `finished` o `archived`; inicia en `planning` |
| `repository` | { `owner`: String, `name`: String } o null | Solo lo necesario para identificar el repositorio de GitHub |
| `createdAt`, `updatedAt` | Date | `timestamps` |

### `revokedTokens` (tokens de sesión cerrados)

La sesión es un JSON Web Token (JWT) firmado por el servidor, así que iniciar sesión no guarda nada en
la base de datos. Esta colección solo guarda los tokens que se cerraron antes de vencer.

| Campo | Tipo | Notas |
|---|---|---|
| `_id` | ObjectId | |
| `jti` | String | Identificador del token (no el token completo); índice único |
| `user` | ObjectId → users | **Referencia** al dueño del token |
| `expiresAt` | Date | Fecha en que el token habría vencido. Índice TTL: MongoDB borra el documento después de esa fecha |
| `createdAt`, `updatedAt` | Date | `timestamps` (`createdAt` es el momento en que se cerró la sesión) |

## Decisiones de embebido y referencia

1. **Competencias del usuario: arreglo embebido de `{ skill, level }`.** El nivel (`basic`,
   `intermediate`, `advanced`) no es un dato del usuario ni de la competencia, sino de la relación entre
   ambos, así que vive en un subdocumento dentro del usuario. La lista es corta y siempre se lee con el
   perfil. Dentro del subdocumento se guarda la **referencia** a la competencia del catálogo y no su
   nombre: si el catálogo corrige un nombre, todos los perfiles lo muestran actualizado, y el filtro de
   usuarios por competencia compara identificadores.
2. **Competencias requeridas por una iniciativa: arreglo de referencias.** Es una relación de muchos a
   muchos con el catálogo compartido. Un arreglo de identificadores es pequeño, permite filtrar el
   catálogo de iniciativas por competencia (`skills: id`) y no duplica nombres.
3. **Propietario de la iniciativa: referencia.** El usuario es una entidad independiente que se
   modifica por separado. Si se copiara su nombre en cada iniciativa, un cambio de nombre dejaría
   datos inconsistentes. Al responder, el servidor completa nombre y foto con `populate`.
4. **Equipo (`members`) embebido en la iniciativa.** El equipo está acotado por `memberLimit` (máximo
   20), siempre se consulta junto con su iniciativa (detalle, espacios disponibles, permisos de
   visibilidad) y cambia como parte de la misma operación (al aceptar una solicitud se agrega un
   miembro). Embebido, la verificación "¿es miembro?" se resuelve en el mismo documento, sin otra
   consulta. Cada miembro guarda la **referencia** al usuario, su rol y la fecha de incorporación. Los
   retiros se mueven a `removedMembers` para conservar la fecha de retiro y el motivo.
5. **Solicitudes en su propia colección, con referencias.** Las solicitudes crecen sin límite (incluye
   las rechazadas y canceladas), tienen su propio ciclo de vida y se consultan desde dos lados: "mis
   solicitudes" (por solicitante) y "solicitudes recibidas" (por iniciativa del propietario). Si
   estuvieran embebidas en la iniciativa, el documento crecería sin control y listar las solicitudes de
   un usuario obligaría a revisar todas las iniciativas.
6. **Proyecto en su propia colección, con referencia a la iniciativa de origen.** El proyecto tiene su
   propio ciclo de vida (estado, repositorio) y se lista por separado; la iniciativa se conserva para
   mantener el vínculo con el problema original (RN-19). El índice único sobre `initiative` garantiza
   desde la base de datos que una iniciativa genere un solo proyecto (RN-18). Los integrantes **no se
   copian** al proyecto: se leen del equipo de la iniciativa, que es la única fuente. El campo `owner`
   sí se copia porque el propietario de una iniciativa nunca cambia (RN-02); así, filtrar proyectos
   por propietario no requiere consultar las iniciativas.
7. **Etiquetas, intereses y tecnologías: arreglos de textos embebidos.** Son valores sin identidad
   propia que solo tienen sentido dentro de su documento.
8. **Tokens revocados en su propia colección, con referencia al usuario.** La sesión es un JWT: el
   token mismo lleva el usuario y la fecha de vencimiento, firmados por el servidor, así que no hace
   falta guardar las sesiones abiertas. Lo único que se guarda es el `jti` de los tokens que se
   cerraron (`POST /api/auth/logout`), para que dejen de servir al instante aunque su firma siga siendo
   válida. Se guarda el `jti` y no el token completo, así que con acceso a la base de datos no se
   puede usar ninguna sesión. El índice TTL borra cada registro cuando el token ya habría vencido.
9. **Imágenes como texto dentro del documento.** Las fotos se reducen en el navegador antes de enviarse
   (300 px las de perfil y 800 px las de iniciativas), así que pesan pocos kilobytes y caben con
   holgura en el límite de 16 MB de un documento. Con archivos grandes convendría guardarlas fuera de
   la base de datos (por ejemplo, GridFS o un servicio de archivos) y conservar solo el enlace.

# 2. Modelo relacional en SQL Server (Tarea 3)

En la entrega final el servidor se escribe en .NET con Entity Framework Core y los datos pasan de
MongoDB a SQL Server. Esta parte es el diseño de esa base de datos: qué tablas hay, cómo se
relacionan, qué reglas cuida la base y cómo se pasan los datos. Se hace antes de programar para que en
la entrega final solo haya que convertirlo en código.

El contrato de la API no cambia: el cliente React recibe los mismos JSON que hoy. Lo único distinto es
el valor de los identificadores (`"id": "2"` en lugar de `"id": "670000000000000000000007"`), y el
contrato ya los define como texto opaco (sección 1.2 de `docs/api-contract.md`).

Convenciones del diseño:

- Tablas y columnas en inglés y en `PascalCase` (`Users`, `OwnerId`), con el mismo vocabulario del
  contrato y como los espera EF Core.
- Cada tabla principal tiene la llave primaria `Id` de tipo `INT IDENTITY`: SQL Server la numera
  sola (1, 2, 3...).
- Las tablas intermedias y las tablas hijas usan una **llave primaria compuesta** por dos columnas (por
  ejemplo, `UserId + SkillId`). Así, la misma pareja no se puede repetir.
- Los valores controlados (`public`, `pending`...) se guardan como texto y una restricción `CHECK` solo
  deja guardar los valores del contrato.
- Las fechas con hora son `DATETIME2` en UTC y las fechas sin hora (`StartDate`) son `DATE`.

## Diagrama

### Diagrama entidad-relación

El diagrama está hecho con Mermaid (GitHub lo dibuja solo). Muestra las 12 tablas con su llave primaria
(`PK`), sus llaves foráneas (`FK`) y las columnas únicas (`UK`), además de las columnas principales.
Todas las columnas están en la sección [Tablas](#tablas).

```mermaid
erDiagram
    Users ||--o{ UserSkills : "tiene"
    Skills ||--o{ UserSkills : "la tienen"
    Users ||--o{ UserInterests : "tiene"
    Users ||--o{ Initiatives : "es propietario de"
    Initiatives ||--o{ InitiativeSkills : "requiere"
    Skills ||--o{ InitiativeSkills : "la requieren"
    Initiatives ||--o{ InitiativeTags : "tiene"
    Initiatives ||--o{ InitiativeMembers : "tiene en su equipo"
    Users ||--o{ InitiativeMembers : "participa como"
    Initiatives ||--o{ Requests : "recibe"
    Users ||--o{ Requests : "envía"
    Skills ||--o{ Requests : "se ofrece en"
    Initiatives ||--o| Projects : "se convierte en"
    Users ||--o{ Projects : "es propietario de"
    Projects ||--o{ ProjectTechnologies : "usa"
    Users ||--o{ RevokedTokens : "cerró sesión con"

    Users {
        int Id PK
        nvarchar Email UK
        nvarchar FirstName
        nvarchar LastName
        nvarchar Role
        nvarchar Status
    }
    Skills {
        int Id PK
        nvarchar Name UK
        nvarchar Category
    }
    UserSkills {
        int UserId PK, FK
        int SkillId PK, FK
        nvarchar Level
    }
    UserInterests {
        int UserId PK, FK
        nvarchar Interest PK
    }
    Initiatives {
        int Id PK
        int OwnerId FK
        nvarchar Title
        nvarchar Visibility
        nvarchar Status
        int MemberLimit
    }
    InitiativeSkills {
        int InitiativeId PK, FK
        int SkillId PK, FK
    }
    InitiativeTags {
        int InitiativeId PK, FK
        nvarchar Tag PK
    }
    InitiativeMembers {
        int Id PK
        int InitiativeId FK
        int UserId FK
        nvarchar Role
        datetime2 JoinedAt
        datetime2 RemovedAt
    }
    Requests {
        int Id PK
        int InitiativeId FK
        int RequesterId FK
        int SkillId FK
        nvarchar Role
        nvarchar Status
    }
    Projects {
        int Id PK
        int InitiativeId FK, UK
        int OwnerId FK
        nvarchar Name
        nvarchar Status
    }
    ProjectTechnologies {
        int ProjectId PK, FK
        nvarchar Technology PK
    }
    RevokedTokens {
        uniqueidentifier Jti PK
        int UserId FK
        datetime2 ExpiresAt
    }
```

Cómo leer las líneas: `||--o{` es "uno a muchos" (el lado `||` es el uno y el lado `o{` son los
muchos, que pueden ser cero). `||--o|` es "uno a cero o uno".

### Relaciones y cómo se resuelven

Una relación **1 a muchos** se resuelve con una llave foránea en la tabla del lado "muchos". Una
relación **muchos a muchos** se resuelve con una tabla intermedia que tiene una llave foránea hacia
cada lado.

| Relación | Tipo | Cómo se resuelve |
|---|---|---|
| Usuario – competencia | Muchos a muchos: un usuario tiene varias competencias y una competencia la tienen varios usuarios | Tabla intermedia `UserSkills (UserId, SkillId)`, que además guarda el nivel (`Level`) |
| Usuario – iniciativa (propietario) | 1 a muchos: un usuario es dueño de muchas iniciativas y cada iniciativa tiene un solo dueño (RN-02) | Llave foránea `Initiatives.OwnerId → Users` |
| Usuario – iniciativa (equipo) | Muchos a muchos: una persona puede estar en varios equipos y un equipo tiene varias personas | Tabla intermedia `InitiativeMembers (InitiativeId, UserId)`, que además guarda el rol, la fecha de ingreso y, si se retiró, la fecha y el motivo |
| Iniciativa – competencia | Muchos a muchos: una iniciativa requiere varias competencias y una competencia la requieren varias iniciativas | Tabla intermedia `InitiativeSkills (InitiativeId, SkillId)` |
| Iniciativa – solicitud | 1 a muchos: una iniciativa recibe muchas solicitudes y cada solicitud es para una sola iniciativa | Llave foránea `Requests.InitiativeId → Initiatives` |
| Proyecto – usuario | 1 a muchos: un usuario es propietario de muchos proyectos y cada proyecto tiene un solo propietario | Llave foránea `Projects.OwnerId → Users`. Los integrantes del proyecto no se guardan otra vez: se leen de `InitiativeMembers` a través de `Projects.InitiativeId` |
| Proyecto – iniciativa | 1 a 1: una iniciativa genera como máximo un proyecto (RN-18) | Es un 1 a muchos con `UNIQUE`: llave foránea `Projects.InitiativeId → Initiatives` y una restricción `UNIQUE` sobre esa columna |

Otras relaciones del modelo, todas 1 a muchos con una llave foránea: usuario – solicitud
(`Requests.RequesterId`), competencia – solicitud (`Requests.SkillId`), usuario – token revocado
(`RevokedTokens.UserId`) y las tablas hijas de las listas de textos (`UserInterests`, `InitiativeTags` y
`ProjectTechnologies`).

### Del documento a la tabla

En una tabla cada celda guarda un solo valor, así que los arreglos de MongoDB no caben en una columna:
cada arreglo pasa a ser una tabla aparte, con una fila por elemento. Las referencias (`owner`,
`initiative`...) pasan a ser llaves foráneas, y la base de datos comprueba que apunten a algo que
existe.

| Colección o arreglo (MongoDB) | Tabla (SQL Server) | Por qué |
|---|---|---|
| `users` | `Users` | Cada documento pasa a ser una fila y cada campo simple, una columna |
| `users.skills[]` (`{ skill, level }`) | `UserSkills` | Es un muchos a muchos con un dato propio, el nivel: tabla intermedia con la llave `(UserId, SkillId)` y la columna `Level` |
| `users.interests[]` | `UserInterests` | Lista de textos: tabla hija con una fila por interés. La llave `(UserId, Interest)` no deja repetirlos |
| `skills` | `Skills` | El catálogo pasa igual. El índice único sobre `name` pasa a ser `UNIQUE` |
| `initiatives` | `Initiatives` | La referencia `owner` pasa a ser la llave foránea `OwnerId` |
| `initiatives.skills[]` (referencias) | `InitiativeSkills` | Muchos a muchos sin datos propios: tabla intermedia con las dos llaves y nada más |
| `initiatives.tags[]` | `InitiativeTags` | Lista de textos: tabla hija con una fila por etiqueta |
| `initiatives.members[]` | `InitiativeMembers` (filas con `RemovedAt` vacío) | Muchos a muchos con datos propios (rol y fecha de ingreso). En MongoDB iba embebido porque el equipo siempre se lee con la iniciativa; en SQL se lee con un `JOIN` |
| `initiatives.removedMembers[]` | `InitiativeMembers` (filas con `RemovedAt` lleno) | Son los mismos datos más la fecha y el motivo del retiro. En una sola tabla, retirar a alguien es llenar `RemovedAt`, en vez de mover datos de un arreglo a otro |
| `requests` | `Requests` | Ya era una colección con referencias: `initiative`, `requester` y `skill` pasan a ser llaves foráneas. El índice único parcial pasa a ser un índice único filtrado |
| `projects` | `Projects` | `initiative` pasa a ser una llave foránea con `UNIQUE` y `owner`, una llave foránea. El subdocumento `repository { owner, name }` es un solo objeto (no un arreglo), así que pasa a dos columnas: `RepositoryOwner` y `RepositoryName` |
| `projects.technologies[]` | `ProjectTechnologies` | Lista de textos: tabla hija |
| `revokedTokens` | `RevokedTokens` | El `jti` pasa a ser la llave primaria y `user`, la llave foránea `UserId` |

## Tablas

Cada tabla indica sus columnas con el tipo, si es obligatoria (`NOT NULL`), su llave y su regla. En
las llaves foráneas se indica a qué tabla apuntan y qué pasa si se intenta borrar la fila a la que
apuntan:

- **Se impide** (`NO ACTION`): la base de datos no deja borrar la fila mientras alguien la use.
- **Se borra también** (`CASCADE`): al borrar la fila, se borran con ella las filas que dependen de
  ella.
- **Queda vacío** (`SET NULL`): la llave foránea pasa a `NULL`. En este diseño no se usa (ver el
  resumen al final de esta sección).

### `Users`

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| FirstName | NVARCHAR(40) | Sí | | |
| LastName | NVARCHAR(40) | Sí | | |
| SecondLastName | NVARCHAR(40) | No | | |
| Email | NVARCHAR(100) | Sí | | `UNIQUE`: el correo no se repite (RN-01). La base no distingue mayúsculas, así que `ANA@...` y `ana@...` cuentan como el mismo correo |
| PasswordHash | NVARCHAR(60) | Sí | | Hash de bcrypt (60 caracteres). Ninguna respuesta lo incluye |
| MemberType | NVARCHAR(10) | Sí | | `CHECK`: `student`, `teacher` o `staff` |
| Role | NVARCHAR(10) | Sí | | `CHECK`: `user` o `admin`. Por defecto `user`: nadie se registra como administrador |
| Career | NVARCHAR(80) | Sí | | |
| Description | NVARCHAR(500) | No | | |
| Availability | NVARCHAR(10) | No | | `CHECK`: `low`, `medium` o `high` (o vacío) |
| Portfolio | NVARCHAR(200) | No | | |
| Photo | NVARCHAR(MAX) | No | | Enlace o imagen en data URL (hasta 300 000 caracteres) |
| Status | NVARCHAR(10) | Sí | | `CHECK`: `active` o `inactive`. Por defecto `active`. Una cuenta no se borra: se desactiva |
| CreatedAt | DATETIME2 | Sí | | Por defecto, la fecha y hora actual en UTC |
| UpdatedAt | DATETIME2 | Sí | | Igual que `CreatedAt`; se actualiza en cada cambio |

### `Skills`

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| Name | NVARCHAR(60) | Sí | | `UNIQUE`: no hay dos competencias con el mismo nombre |
| Category | NVARCHAR(60) | Sí | | |

### `UserSkills` (competencias de cada usuario)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| UserId | INT | Sí | Primaria (1 de 2) y foránea → `Users` | Al borrar el usuario: se borra también |
| SkillId | INT | Sí | Primaria (2 de 2) y foránea → `Skills` | Al borrar la competencia: se impide |
| Level | NVARCHAR(15) | Sí | | `CHECK`: `basic`, `intermediate` o `advanced` |

La llave compuesta `(UserId, SkillId)` impide que un usuario tenga la misma competencia dos veces.

### `UserInterests` (intereses de cada usuario)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| UserId | INT | Sí | Primaria (1 de 2) y foránea → `Users` | Al borrar el usuario: se borra también |
| Interest | NVARCHAR(40) | Sí | Primaria (2 de 2) | Un usuario no repite el mismo interés |

### `Initiatives`

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| Title | NVARCHAR(100) | Sí | | |
| Type | NVARCHAR(10) | Sí | | `CHECK`: `idea`, `need` o `challenge` (RN-04) |
| Category | NVARCHAR(20) | Sí | | `CHECK`: uno de los 8 valores de la sección 2 del contrato |
| Summary | NVARCHAR(300) | Sí | | |
| Description | NVARCHAR(3000) | Sí | | |
| Problem | NVARCHAR(1000) | No | | |
| Beneficiaries | NVARCHAR(150) | No | | |
| Visibility | NVARCHAR(15) | Sí | | `CHECK`: `public`, `institutional`, `restricted` o `private`. Es una sola columna obligatoria: exactamente una visibilidad (RN-05) |
| Status | NVARCHAR(15) | Sí | | `CHECK`: `draft`, `published`, `team_building`, `converted` o `archived`. Por defecto `published` |
| OwnerId | INT | Sí | Foránea → `Users` | Obligatoria: exactamente un propietario (RN-02). Al borrar el usuario: se impide |
| MemberLimit | INT | Sí | | `CHECK`: entre 1 y 20 |
| Image | NVARCHAR(MAX) | No | | Enlace o imagen en data URL |
| CreatedAt | DATETIME2 | Sí | | Por defecto, la fecha actual (UTC) |
| UpdatedAt | DATETIME2 | Sí | | |

### `InitiativeSkills` (competencias que requiere cada iniciativa)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| InitiativeId | INT | Sí | Primaria (1 de 2) y foránea → `Initiatives` | Al borrar la iniciativa: se borra también |
| SkillId | INT | Sí | Primaria (2 de 2) y foránea → `Skills` | Al borrar la competencia: se impide |

### `InitiativeTags` (etiquetas de cada iniciativa)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| InitiativeId | INT | Sí | Primaria (1 de 2) y foránea → `Initiatives` | Al borrar la iniciativa: se borra también |
| Tag | NVARCHAR(30) | Sí | Primaria (2 de 2) | Una iniciativa no repite la misma etiqueta (sin distinguir mayúsculas) |

### `InitiativeMembers` (equipo de cada iniciativa)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| InitiativeId | INT | Sí | Foránea → `Initiatives` | Al borrar la iniciativa: se borra también |
| UserId | INT | Sí | Foránea → `Users` | Al borrar el usuario: se impide |
| Role | NVARCHAR(60) | Sí | | El propietario entra con el rol "Propietario" al crear la iniciativa (RN-16) |
| JoinedAt | DATETIME2 | Sí | | Fecha de ingreso al equipo |
| RemovedAt | DATETIME2 | No | | Vacío (`NULL`) = sigue en el equipo; con fecha = se retiró. `CHECK`: no puede ser anterior a `JoinedAt` |
| RemovalReason | NVARCHAR(300) | No | | Motivo del retiro |

- **Índice único filtrado** `UX_InitiativeMembers_Actual` sobre `(InitiativeId, UserId)` solo para las
  filas con `RemovedAt IS NULL`: una persona no puede estar dos veces en el equipo actual (RN-15),
  pero sí puede volver después de retirarse. Por eso la llave primaria es un `Id` propio y no la
  pareja `(InitiativeId, UserId)`.
- Que el equipo no supere `MemberLimit` lo verifica el servidor (`409 TEAM_FULL`): un `CHECK` solo
  puede revisar los datos de una fila y aquí hay que contar varias.

### `Requests` (solicitudes de participación)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| InitiativeId | INT | Sí | Foránea → `Initiatives` | Al borrar la iniciativa: se impide. Con solicitudes, la iniciativa se archiva y no se borra (RN-09) |
| RequesterId | INT | Sí | Foránea → `Users` | Al borrar el usuario: se impide |
| SkillId | INT | Sí | Foránea → `Skills` | Al borrar la competencia: se impide |
| Role | NVARCHAR(60) | Sí | | Rol que la persona quiere cumplir |
| Availability | NVARCHAR(10) | Sí | | `CHECK`: `low`, `medium` o `high` |
| Message | NVARCHAR(500) | No | | |
| Status | NVARCHAR(10) | Sí | | `CHECK`: `pending`, `accepted`, `rejected` o `cancelled`. Por defecto `pending` |
| ResponseComment | NVARCHAR(300) | No | | Comentario del propietario al aceptar o rechazar |
| DecidedAt | DATETIME2 | No | | Fecha en que el propietario aceptó o rechazó |
| CreatedAt | DATETIME2 | Sí | | |
| UpdatedAt | DATETIME2 | Sí | | |

- **Índice único filtrado** `UX_Requests_Pendiente` sobre `(InitiativeId, RequesterId)` solo para las
  filas con `Status = 'pending'`: una sola solicitud pendiente por persona e iniciativa (RN-11). Es el
  mismo índice único parcial que ya existe en MongoDB.
- Dos reglas comparan con otra tabla, así que las verifica el servidor: que nadie solicite en su
  propia iniciativa (RN-10, `403 OWN_INITIATIVE`) y que la competencia ofrecida sea una de las que
  requiere la iniciativa (`400 VALIDATION_ERROR`).

### `Projects`

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Id | INT IDENTITY | Sí | Primaria | |
| InitiativeId | INT | Sí | Foránea → `Initiatives` | `UNIQUE`: una iniciativa genera un solo proyecto (RN-18). Al borrar la iniciativa: se impide; la iniciativa convertida se conserva (RN-19) |
| OwnerId | INT | Sí | Foránea → `Users` | Al borrar el usuario: se impide. Es el mismo propietario de la iniciativa, que nunca cambia (RN-02) |
| Name | NVARCHAR(100) | Sí | | |
| Objective | NVARCHAR(500) | Sí | | |
| Description | NVARCHAR(2000) | Sí | | |
| StartDate | DATE | Sí | | |
| EstimatedEndDate | DATE | No | | `CHECK`: igual o posterior a `StartDate` |
| Status | NVARCHAR(15) | Sí | | `CHECK`: `planning`, `in_progress`, `paused`, `finished` o `archived`. Por defecto `planning` |
| RepositoryOwner | NVARCHAR(100) | No | | `CHECK`: `RepositoryOwner` y `RepositoryName` van los dos llenos o los dos vacíos |
| RepositoryName | NVARCHAR(100) | No | | El enlace `https://github.com/{owner}/{name}` lo arma el servidor al responder |
| CreatedAt | DATETIME2 | Sí | | |
| UpdatedAt | DATETIME2 | Sí | | |

### `ProjectTechnologies` (tecnologías de cada proyecto)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| ProjectId | INT | Sí | Primaria (1 de 2) y foránea → `Projects` | Al borrar el proyecto: se borra también |
| Technology | NVARCHAR(40) | Sí | Primaria (2 de 2) | Un proyecto no repite la misma tecnología |

### `RevokedTokens` (sesiones cerradas)

| Columna | Tipo | ¿Obligatoria? | Llave | Regla |
|---|---|---|---|---|
| Jti | UNIQUEIDENTIFIER | Sí | Primaria | Identificador del JWT cerrado (un UUID). El servidor lo busca en cada petición con sesión |
| UserId | INT | Sí | Foránea → `Users` | Al borrar el usuario: se borra también |
| ExpiresAt | DATETIME2 | Sí | | Fecha en que el token habría vencido |
| CreatedAt | DATETIME2 | Sí | | Momento en que se cerró la sesión |

SQL Server no tiene índices TTL como MongoDB. Para limpiar la tabla, el servidor borra cada cierto
tiempo los tokens que ya vencieron: `DELETE FROM RevokedTokens WHERE ExpiresAt < SYSUTCDATETIME();`.

### Resumen: qué pasa al borrar

- **Se borra también (`CASCADE`)** en los datos que solo existen dentro de su dueño: `UserSkills`,
  `UserInterests` y `RevokedTokens` (del usuario); `InitiativeSkills`, `InitiativeTags` e
  `InitiativeMembers` (de la iniciativa); `ProjectTechnologies` (del proyecto). Es lo mismo que pasaba
  en MongoDB con un arreglo embebido: se iba con su documento.
- **Se impide (`NO ACTION`)** en todo lo que tiene vida propia o historial: no se borra un usuario
  con iniciativas, solicitudes o equipos; no se borra una competencia que alguien usa; y no se borra
  una iniciativa con solicitudes o con proyecto. Así la base de datos también cuida RN-09 y RN-19: en
  esos casos el servidor archiva en vez de borrar.
- **Queda vacío (`SET NULL`)** no se usa: todas las llaves foráneas son obligatorias porque cada fila
  necesita saber a quién pertenece (por ejemplo, una solicitud sin iniciativa no tendría sentido).
- SQL Server no permite dos caminos de cascada que lleguen a la misma tabla. En este diseño cada tabla
  tiene como máximo una llave con `CASCADE`, así que no hay ese problema.

## Plan de migración

Pasos para pasar los datos de Innovation Hub de MongoDB a SQL Server, en orden.

### Paso 1 — Inventario

Las colecciones del Avance 2 con sus campos. Se separan los campos simples, los **arreglos
embebidos** (datos que viven dentro del documento) y las **referencias** (campos que guardan el `_id`
de otro documento).

| Colección | Campos simples | Arreglos y objetos embebidos | Referencias a otra colección |
|---|---|---|---|
| `users` | `firstName`, `lastName`, `secondLastName`, `email`, `passwordHash`, `memberType`, `role`, `career`, `description`, `availability`, `portfolio`, `photo`, `status`, `createdAt`, `updatedAt` | `skills[]` (`{ skill, level }`), `interests[]` (textos) | `skills[].skill` → `skills` |
| `skills` | `name`, `category` | — | — |
| `initiatives` | `title`, `type`, `category`, `summary`, `description`, `problem`, `beneficiaries`, `visibility`, `status`, `memberLimit`, `image`, `createdAt`, `updatedAt` | `tags[]` (textos), `members[]` (`{ user, role, joinedAt }`), `removedMembers[]` (`{ user, role, joinedAt, removedAt, reason }`) | `owner` → `users`; `skills[]` → `skills` (arreglo de referencias); `members[].user` y `removedMembers[].user` → `users` |
| `requests` | `role`, `availability`, `message`, `status`, `responseComment`, `decidedAt`, `createdAt`, `updatedAt` | — | `initiative` → `initiatives`; `requester` → `users`; `skill` → `skills` |
| `projects` | `name`, `objective`, `description`, `startDate`, `estimatedEndDate`, `status`, `createdAt`, `updatedAt` | `technologies[]` (textos), `repository` (objeto `{ owner, name }`) | `initiative` → `initiatives`; `owner` → `users` |
| `revokedTokens` | `jti`, `expiresAt`, `createdAt`, `updatedAt` | — | `user` → `users` |

### Paso 2 — Correspondencia

Cada colección pasa a su tabla y cada arreglo a la tabla hija o intermedia que lo reemplaza: es la
tabla [Del documento a la tabla](#del-documento-a-la-tabla) de la sección «Diagrama». Las referencias
pasan a estas llaves foráneas:

| Referencia en MongoDB | Llave foránea en SQL Server |
|---|---|
| `users.skills[].skill` | `UserSkills.SkillId → Skills` |
| `initiatives.owner` | `Initiatives.OwnerId → Users` |
| `initiatives.skills[]` | `InitiativeSkills.SkillId → Skills` |
| `initiatives.members[].user` y `removedMembers[].user` | `InitiativeMembers.UserId → Users` |
| `requests.initiative`, `requests.requester`, `requests.skill` | `Requests.InitiativeId → Initiatives`, `Requests.RequesterId → Users`, `Requests.SkillId → Skills` |
| `projects.initiative`, `projects.owner` | `Projects.InitiativeId → Initiatives`, `Projects.OwnerId → Users` |
| `revokedTokens.user` | `RevokedTokens.UserId → Users` |

Además, cada tabla hija o intermedia tiene la llave foránea hacia su dueño, que en MongoDB no hacía
falta porque el arreglo vivía dentro del documento: `UserSkills.UserId`, `UserInterests.UserId`,
`InitiativeSkills.InitiativeId`, `InitiativeTags.InitiativeId`, `InitiativeMembers.InitiativeId` y
`ProjectTechnologies.ProjectId`.

### Paso 3 — Orden de creación de las tablas

Primero las tablas que no apuntan a ninguna otra y después las que dependen de ellas. No se puede
crear una llave foránea hacia una tabla que todavía no existe.

1. `Users`, `Skills` (no apuntan a nadie)
2. `UserSkills`, `UserInterests`, `Initiatives`, `RevokedTokens` (apuntan a `Users` y a `Skills`)
3. `InitiativeSkills`, `InitiativeTags`, `InitiativeMembers`, `Requests`, `Projects` (apuntan a
   `Initiatives`, y algunas también a `Users` o a `Skills`)
4. `ProjectTechnologies` (apunta a `Projects`)

Los datos se cargan en el mismo orden, por la misma razón: una fila no puede apuntar a otra que
todavía no se ha insertado. Para borrar todo se usa el orden contrario.

### Paso 4 — Identificadores

En MongoDB cada documento tiene un `_id` de tipo ObjectId (24 caracteres hexadecimales). En SQL
Server cada fila tendrá un `Id` numérico que genera `IDENTITY`. Las referencias se mantienen con una
**tabla de equivalencias** `_id → Id`:

1. Los documentos de cada colección se insertan ordenados por su `_id`, así `IDENTITY` les asigna 1, 2,
   3... en ese orden.
2. Mientras dura la migración, cada tabla principal tiene una columna temporal `MongoId CHAR(24)` con
   el `_id` original. Esa columna es la tabla de equivalencias.
3. Para llenar una llave foránea se busca el `Id` nuevo por medio del `_id` viejo. Por ejemplo, para
   `Initiatives.OwnerId`:

   ```sql
   -- Users ya se cargó con su MongoId. CargaIniciativas es una tabla temporal con los documentos
   -- de initiatives tal como salen de MongoDB (OwnerMongoId es el owner del documento).
   INSERT INTO Initiatives (Title, Type, Category, Summary, Description, Visibility, Status, OwnerId, MemberLimit, MongoId)
   SELECT c.Title, c.Type, c.Category, c.Summary, c.Description, c.Visibility, c.Status,
          u.Id,                              -- el Id nuevo del propietario
          c.MemberLimit, c.MongoId
   FROM CargaIniciativas AS c
   INNER JOIN Users AS u ON u.MongoId = c.OwnerMongoId
   ORDER BY c.MongoId;
   ```

   Si un `owner` apuntara a un usuario que no existe, el `JOIN` no lo encontraría y esa iniciativa no
   se cargaría. El conteo del paso 6 lo mostraría (habría menos filas que documentos): así salen a la
   luz las referencias rotas que MongoDB permitía guardar.
4. Al final, después de verificar (paso 6), se borran las columnas `MongoId`.

La API sigue enviando los identificadores como texto (`"id": "2"`), así que el cliente no se entera
del cambio. Los tokens revocados no se migran: un JWT emitido por el servidor de Express lleva en
`sub` un ObjectId que ya no existe en SQL Server, así que después de la migración todos inician sesión
otra vez.

Equivalencias de los datos de prueba (paso 5):

> **Nota (entrega final):** las tablas de los pasos 4 y 5 son una muestra para entender cómo funciona
> la migración. La base de la entrega final carga **todos** los datos del Avance 2 con
> `servidor-net/basedatos/02-datos-prueba.sql`, y ahí cada `Id` sigue el orden de los `_id`
> (`650…001` → 1, `650…007` → 7, `670…002` → 2...), así que no coincide con estas equivalencias.

| Colección | `_id` en MongoDB | `Id` en SQL Server | Qué es |
|---|---|---|---|
| users | `650000000000000000000001` | 1 | Carla Montero |
| users | `650000000000000000000007` | 2 | Elena Campos |
| users | `650000000000000000000013` | 3 | Lucía Méndez |
| users | `650000000000000000000014` | 4 | Felipe Arce |
| users | `650000000000000000000015` | 5 | Daniela Vega |
| users | `650000000000000000000016` | 6 | Andrés Castro |
| skills | `660000000000000000000001` | 1 | JavaScript |
| skills | `660000000000000000000002` | 2 | React |
| skills | `660000000000000000000003` | 3 | Node.js |
| skills | `660000000000000000000004` | 4 | Express |
| skills | `660000000000000000000005` | 5 | APIs REST |
| skills | `660000000000000000000007` | 6 | CSS |
| skills | `660000000000000000000009` | 7 | Python |
| skills | `660000000000000000000014` | 8 | Bases de datos |
| skills | `660000000000000000000015` | 9 | SQL |
| skills | `660000000000000000000016` | 10 | MongoDB |
| skills | `660000000000000000000019` | 11 | Estadística |
| skills | `660000000000000000000020` | 12 | Machine Learning |
| skills | `660000000000000000000021` | 13 | Visualización de datos |
| skills | `660000000000000000000027` | 14 | Internet de las Cosas (IoT) |
| skills | `660000000000000000000028` | 15 | Electrónica |
| skills | `660000000000000000000030` | 16 | Linux |
| initiatives | `670000000000000000000002` | 1 | Red de huertas hidropónicas urbanas |
| initiatives | `670000000000000000000007` | 2 | Plataforma de tutorías cruzadas entre pares |
| initiatives | `670000000000000000000009` | 3 | Asistente de recordatorios para entregas de cursos |
| initiatives | `670000000000000000000010` | 4 | Sensores de calidad del aire en laboratorios |
| requests | `680000000000000000000003` | 1 | Lucía Méndez → Red de huertas hidropónicas urbanas |
| requests | `680000000000000000000004` | 2 | Felipe Arce → Red de huertas hidropónicas urbanas |
| requests | `680000000000000000000009` | 3 | Carla Montero → Sensores de calidad del aire en laboratorios |
| projects | `690000000000000000000001` | 1 | TutorHub |

### Paso 5 — Carga de datos

Los datos de prueba son una muestra de los datos del Avance 2 (`servidor/datos-prueba/`), con todas
sus relaciones completas: 6 usuarios, 16 competencias, 4 iniciativas con tres niveles de visibilidad
(dos públicas, una restringida y una privada), 3 solicitudes y 1 proyecto. Van escritos como tablas y
en el orden del paso 3. Las fechas están en UTC.

**`Users`** (6 filas)

| Id | FirstName | LastName | SecondLastName | Email | MemberType | Role | Career | Availability | Status | CreatedAt |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Carla | Montero | Ruiz | cmontero@ucenfotec.ac.cr | student | user | Desarrollo de Software | medium | active | 2026-08-01 12:00:00 |
| 2 | Elena | Campos | Arias | ecampos@ucenfotec.ac.cr | teacher | user | Ciencia de Datos | medium | active | 2026-08-01 12:00:00 |
| 3 | Lucía | Méndez | Araya | lmendez@ucenfotec.ac.cr | student | user | Desarrollo de Software | medium | active | 2026-08-12 12:00:00 |
| 4 | Felipe | Arce | Navarro | farce@ucenfotec.ac.cr | student | user | Desarrollo de Software | medium | active | 2026-08-12 12:00:00 |
| 5 | Daniela | Vega | Chaves | dvega@ucenfotec.ac.cr | student | user | Ingeniería del Software | low | active | 2026-08-13 12:00:00 |
| 6 | Andrés | Castro | Fallas | acastro@ucenfotec.ac.cr | student | user | Tecnologías de Información | medium | active | 2026-08-14 12:00:00 |

Las demás columnas de `Users`:

| Id | PasswordHash | Description | Portfolio | Photo | UpdatedAt |
|---|---|---|---|---|---|
| 1 | `$2b$10$…` (hash de `Hub12345`) | Me gusta unir la programación con proyectos ambientales. Disfruto prototipar con sensores y construir interfaces sencillas. | https://example.com/portafolio/cmontero | https://picsum.photos/id/64/150/150 | 2026-08-01 12:00:00 |
| 2 | `$2b$10$…` (hash de `Hub12345`) | Docente de estadística aplicada e investigación con datos abiertos. | *NULL* | *NULL* | 2026-08-01 12:00:00 |
| 3 | `$2b$10$…` (hash de `Hub12345`) | Fui tutora de programación y quiero que más estudiantes reciban apoyo. | *NULL* | *NULL* | 2026-08-12 12:00:00 |
| 4 | `$2b$10$…` (hash de `Hub12345`) | Desarrollo frontend con React. | *NULL* | *NULL* | 2026-08-12 12:00:00 |
| 5 | `$2b$10$…` (hash de `Hub12345`) | Me gusta construir APIs y servicios del lado del servidor. | *NULL* | *NULL* | 2026-08-13 12:00:00 |
| 6 | `$2b$10$…` (hash de `Hub12345`) | Administración de bases de datos y servidores. | *NULL* | *NULL* | 2026-08-14 12:00:00 |

**`Skills`** (16 filas)

| Id | Name | Category |
|---|---|---|
| 1 | JavaScript | Desarrollo de software |
| 2 | React | Desarrollo de software |
| 3 | Node.js | Desarrollo de software |
| 4 | Express | Desarrollo de software |
| 5 | APIs REST | Desarrollo de software |
| 6 | CSS | Desarrollo de software |
| 7 | Python | Desarrollo de software |
| 8 | Bases de datos | Datos e inteligencia artificial |
| 9 | SQL | Datos e inteligencia artificial |
| 10 | MongoDB | Datos e inteligencia artificial |
| 11 | Estadística | Datos e inteligencia artificial |
| 12 | Machine Learning | Datos e inteligencia artificial |
| 13 | Visualización de datos | Datos e inteligencia artificial |
| 14 | Internet de las Cosas (IoT) | Hardware e infraestructura |
| 15 | Electrónica | Hardware e infraestructura |
| 16 | Linux | Hardware e infraestructura |

**`UserSkills`** (19 filas: qué competencias tiene cada usuario y con qué nivel)

| UserId | SkillId | Level | (quién → qué) |
|---|---|---|---|
| 1 | 14 | advanced | Carla Montero → Internet de las Cosas (IoT) |
| 1 | 7 | intermediate | Carla Montero → Python |
| 1 | 2 | basic | Carla Montero → React |
| 1 | 3 | advanced | Carla Montero → Node.js |
| 2 | 12 | advanced | Elena Campos → Machine Learning |
| 2 | 11 | intermediate | Elena Campos → Estadística |
| 2 | 7 | basic | Elena Campos → Python |
| 3 | 1 | advanced | Lucía Méndez → JavaScript |
| 3 | 2 | intermediate | Lucía Méndez → React |
| 3 | 9 | basic | Lucía Méndez → SQL |
| 4 | 2 | advanced | Felipe Arce → React |
| 4 | 1 | intermediate | Felipe Arce → JavaScript |
| 4 | 6 | basic | Felipe Arce → CSS |
| 5 | 3 | advanced | Daniela Vega → Node.js |
| 5 | 4 | intermediate | Daniela Vega → Express |
| 5 | 10 | basic | Daniela Vega → MongoDB |
| 6 | 9 | advanced | Andrés Castro → SQL |
| 6 | 8 | intermediate | Andrés Castro → Bases de datos |
| 6 | 16 | basic | Andrés Castro → Linux |

**`UserInterests`** (13 filas)

| UserId | Interest | (quién) |
|---|---|---|
| 1 | Sostenibilidad | Carla Montero |
| 1 | Medio ambiente | Carla Montero |
| 1 | Automatización | Carla Montero |
| 2 | Sostenibilidad | Elena Campos |
| 2 | Datos abiertos | Elena Campos |
| 3 | Educación | Lucía Méndez |
| 3 | Mentoría | Lucía Méndez |
| 4 | Educación | Felipe Arce |
| 4 | Videojuegos | Felipe Arce |
| 5 | Educación | Daniela Vega |
| 5 | Backend | Daniela Vega |
| 6 | Infraestructura | Andrés Castro |
| 6 | Educación | Andrés Castro |

**`RevokedTokens`**: sin filas (ver el paso 4).

**`Initiatives`** (4 filas: dos públicas, una privada y una restringida)

| Id | Title | Type | Category | Visibility | Status | OwnerId | MemberLimit | Image | CreatedAt |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Red de huertas hidropónicas urbanas | idea | sustainability | public | published | 1 | 4 | https://picsum.photos/id/12/800/450 | 2026-08-18 15:00:00 |
| 2 | Plataforma de tutorías cruzadas entre pares | idea | education | public | converted | 3 | 5 | https://picsum.photos/id/17/800/450 | 2026-08-31 15:00:00 |
| 3 | Asistente de recordatorios para entregas de cursos | idea | education | private | published | 1 | 3 | https://picsum.photos/id/19/800/450 | 2026-09-10 15:00:00 |
| 4 | Sensores de calidad del aire en laboratorios | challenge | health | restricted | team_building | 2 | 4 | https://picsum.photos/id/20/800/450 | 2026-09-12 15:00:00 |

<details>
<summary>Textos de cada iniciativa (Summary, Problem, Beneficiaries y Description)</summary>

**1. Red de huertas hidropónicas urbanas** (`UpdatedAt` = 2026-08-18 15:00:00)

- **Summary:** Sistema IoT de monitoreo automático de nutrientes y humedad para huertas sostenibles en espacios reducidos del campus.
- **Problem:** El campus no cuenta con suficientes espacios verdes y no existe un modelo de cultivo urbano que se pueda medir y replicar.
- **Beneficiaries:** Comunidad universitaria y vecinos del campus
- **Description:** La falta de espacios verdes y la creciente necesidad de promover la sostenibilidad en entornos urbanos han inspirado la creación de este proyecto. Se busca implementar una serie de huertas hidropónicas compactas que puedan ubicarse en balcones, azoteas o espacios reducidos dentro de las instalaciones universitarias, optimizando así el uso del suelo.

  Para asegurar el éxito y la escalabilidad del cultivo, el proyecto integrará un sistema basado en el Internet de las Cosas (IoT). Mediante sensores conectados a placas programables, se monitorearán en tiempo real variables críticas como los niveles de nutrientes, el pH del agua y la humedad ambiente. Estos datos se enviarán a un servidor central donde podrán visualizarse y gestionarse a través de un panel de control.

  Este esfuerzo no solo fomenta la conciencia ambiental, sino que sirve como un laboratorio vivo para que estudiantes de tecnología y ciencias apliquen sus conocimientos en un entorno real. El objetivo final es crear un modelo de agricultura urbana automatizada que sea replicable y pueda extenderse a la comunidad local.

**2. Plataforma de tutorías cruzadas entre pares** (`UpdatedAt` = 2026-08-31 15:00:00)

- **Summary:** Espacio virtual donde estudiantes avanzados ofrecen acompañamiento académico a compañeros de primeros ingresos en materias de programación.
- **Problem:** Muchos estudiantes de primer ingreso abandonan los cursos de programación por falta de un acompañamiento cercano.
- **Beneficiaries:** Estudiantes de primeros cuatrimestres y tutores voluntarios
- **Description:** La curva de aprendizaje en las materias introductorias de programación y tecnología suele ser muy pronunciada, ocasionando episodios de frustración y altas tasas de deserción durante los primeros ciclos universitarios. Aunque existen profesores y asistentes, a menudo la explicación recibida de un par, quien comparte un lenguaje más cercano a las vivencias del estudiante, resulta ser el recurso didáctico más empático y efectivo.

  La propuesta consiste en construir una plataforma web que conecte proactivamente a estudiantes experimentados, dispuestos a compartir sus conocimientos, con aquellos que requieren apoyo académico puntual. El sistema permitirá agendar sesiones de tutoría virtuales o presenciales en tiempo real, filtrar mentores por áreas de dominio (como lógica de programación, bases de datos o desarrollo web) y contará con un sistema de calificación y retroalimentación bidireccional.

  El desarrollo implicará la creación de una aplicación robusta utilizando React para el frontend y SQL para la gestión de usuarios, horarios y el almacenamiento del progreso. A largo plazo, se espera que esta plataforma logre institucionalizarse como el sistema oficial de acompañamiento estudiantil, fortaleciendo la retención y el tejido de apoyo mutuo dentro de la comunidad.

**3. Asistente de recordatorios para entregas de cursos** (`UpdatedAt` = 2026-09-10 15:00:00)

- **Summary:** Bot que envía recordatorios de tareas y exámenes a partir del calendario de cada curso matriculado.
- **Problem:** Las fechas de entrega están dispersas entre varias plataformas y quienes llevan muchas materias las olvidan o se enteran tarde de los cambios.
- **Beneficiaries:** Estudiantes con cargas académicas altas
- **Description:** Durante el cuatrimestre, las fechas de entrega están repartidas entre el campus virtual, los programas de curso y los mensajes de cada docente. Es común que un estudiante con varias materias olvide una tarea o se entere tarde de un cambio de fecha.

  La idea es construir un asistente que reúna esas fechas en un solo lugar y envíe recordatorios por correo con algunos días de anticipación. Cada estudiante podría elegir qué cursos seguir y con cuánta antelación recibir los avisos.

  Por ahora la iniciativa es privada mientras se define el alcance con el equipo inicial. Se necesitan personas con experiencia en JavaScript, Node.js y consumo de APIs de calendario.

**4. Sensores de calidad del aire en laboratorios** (`UpdatedAt` = 2026-09-12 15:00:00)

- **Summary:** Medir CO2, temperatura y humedad en los laboratorios para decidir cuándo ventilar y reducir el consumo del aire acondicionado.
- **Problem:** La ventilación de los laboratorios se maneja por horario fijo y no existen datos para saber cuándo empeora la calidad del aire.
- **Beneficiaries:** Estudiantes, docentes y personal de mantenimiento que usan los laboratorios
- **Description:** Los laboratorios de cómputo pasan muchas horas con grupos llenos y puertas cerradas. Hoy la ventilación y el aire acondicionado funcionan con un horario fijo, sin saber si la calidad del aire realmente lo requiere.

  El reto consiste en instalar un conjunto pequeño de sensores de CO2, temperatura y humedad, enviar las lecturas a un servidor y mostrarlas en un tablero sencillo. Con esos datos, el personal de mantenimiento podría ventilar cuando haga falta y apagar equipos cuando no.

  La ubicación de los sensores y el plan de instalación se mantienen restringidos al equipo por la seguridad de los laboratorios.

</details>

**`InitiativeSkills`** (11 filas: qué competencias requiere cada iniciativa)

| InitiativeId | SkillId | (iniciativa → competencia) |
|---|---|---|
| 1 | 14 | 1. Red… → Internet de las Cosas (IoT) |
| 1 | 7 | 1. Red… → Python |
| 2 | 1 | 2. Plataforma… → JavaScript |
| 2 | 2 | 2. Plataforma… → React |
| 2 | 9 | 2. Plataforma… → SQL |
| 3 | 1 | 3. Asistente… → JavaScript |
| 3 | 3 | 3. Asistente… → Node.js |
| 3 | 5 | 3. Asistente… → APIs REST |
| 4 | 14 | 4. Sensores… → Internet de las Cosas (IoT) |
| 4 | 15 | 4. Sensores… → Electrónica |
| 4 | 13 | 4. Sensores… → Visualización de datos |

**`InitiativeTags`** (12 filas)

| InitiativeId | Tag |
|---|---|
| 1 | IoT |
| 1 | Sostenibilidad |
| 1 | Agricultura urbana |
| 2 | Tutorías |
| 2 | React |
| 2 | Retención estudiantil |
| 3 | Bot |
| 3 | Productividad |
| 3 | Calendario |
| 4 | Sensores |
| 4 | Calidad del aire |
| 4 | IoT |

**`InitiativeMembers`** (8 filas: quién está en cada equipo)

| Id | InitiativeId | UserId | Role | JoinedAt | RemovedAt | RemovalReason | (quién) |
|---|---|---|---|---|---|---|---|
| 1 | 1 | 1 | Propietario | 2026-08-18 15:00:00 | *NULL* | *NULL* | Carla Montero |
| 2 | 2 | 3 | Propietario | 2026-08-31 15:00:00 | *NULL* | *NULL* | Lucía Méndez |
| 3 | 2 | 4 | Frontend | 2026-08-28 15:00:00 | *NULL* | *NULL* | Felipe Arce |
| 4 | 2 | 5 | Backend | 2026-08-28 15:00:00 | *NULL* | *NULL* | Daniela Vega |
| 5 | 2 | 6 | Base de datos | 2026-08-28 15:00:00 | *NULL* | *NULL* | Andrés Castro |
| 6 | 3 | 1 | Propietario | 2026-09-10 15:00:00 | *NULL* | *NULL* | Carla Montero |
| 7 | 4 | 2 | Propietario | 2026-09-12 15:00:00 | *NULL* | *NULL* | Elena Campos |
| 8 | 4 | 1 | Sensores IoT | 2026-09-15 15:00:00 | *NULL* | *NULL* | Carla Montero |

**`Requests`** (3 filas: dos pendientes y una aceptada)

| Id | InitiativeId | RequesterId | SkillId | Role | Availability | Status | ResponseComment | DecidedAt | CreatedAt | UpdatedAt |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | 1 | 3 | 7 | Programación de sensores | medium | pending | *NULL* | *NULL* | 2026-10-22 14:00:00 | 2026-10-22 16:00:00 |
| 2 | 1 | 4 | 14 | Montaje de prototipos | low | pending | *NULL* | *NULL* | 2026-10-24 14:00:00 | 2026-10-24 16:00:00 |
| 3 | 4 | 1 | 14 | Sensores IoT | medium | accepted | ¡Bienvenida! | 2026-09-20 16:00:00 | 2026-09-18 14:00:00 | 2026-09-20 16:00:00 |

Mensajes (`Message`):

- Solicitud 1: Tengo experiencia con Python y Raspberry Pi; puedo ayudar con la lectura de los sensores.
- Solicitud 2: Puedo apoyar con el armado de los primeros prototipos.
- Solicitud 3: Tengo experiencia con sensores ambientales.

**`Projects`** (1 fila)

| Id | InitiativeId | OwnerId | Name | StartDate | EstimatedEndDate | Status | RepositoryOwner | RepositoryName | CreatedAt |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 2 | 3 | TutorHub | 2026-10-05 | 2027-02-26 | in_progress | expressjs | express | 2026-10-05 17:00:00 |

- **Objective:** Conectar a estudiantes que necesitan apoyo con compañeros que dominan el tema.
- **Description:** Plataforma web donde los estudiantes publican los temas en los que necesitan ayuda y otros estudiantes ofrecen sesiones de tutoría. Incluye un calendario de sesiones y una valoración al final de cada tutoría.

**`ProjectTechnologies`** (4 filas)

| ProjectId | Technology |
|---|---|
| 1 | React |
| 1 | Node.js |
| 1 | Express |
| 1 | MongoDB |

### Paso 6 — Verificación

Para comprobar que no se perdió nada:

1. **Contar.** Cada tabla principal debe tener tantas filas como documentos tenía su colección, y
   cada tabla hija tantas filas como elementos tenían sus arreglos.

   | Qué se cuenta | En MongoDB | En SQL Server | Muestra |
   |---|---|---|---|
   | Usuarios | `db.users.countDocuments()` | `SELECT COUNT(*) FROM Users` | 6 |
   | Competencias | `db.skills.countDocuments()` | `SELECT COUNT(*) FROM Skills` | 16 |
   | Competencias de los usuarios | suma de `users.skills[]` | `SELECT COUNT(*) FROM UserSkills` | 19 |
   | Intereses | suma de `users.interests[]` | `SELECT COUNT(*) FROM UserInterests` | 13 |
   | Iniciativas | `db.initiatives.countDocuments()` | `SELECT COUNT(*) FROM Initiatives` | 4 |
   | Competencias requeridas | suma de `initiatives.skills[]` | `SELECT COUNT(*) FROM InitiativeSkills` | 11 |
   | Etiquetas | suma de `initiatives.tags[]` | `SELECT COUNT(*) FROM InitiativeTags` | 12 |
   | Integrantes y retiros | suma de `members[]` y `removedMembers[]` | `SELECT COUNT(*) FROM InitiativeMembers` | 8 |
   | Solicitudes | `db.requests.countDocuments()` | `SELECT COUNT(*) FROM Requests` | 3 |
   | Proyectos | `db.projects.countDocuments()` | `SELECT COUNT(*) FROM Projects` | 1 |
   | Tecnologías | suma de `projects.technologies[]` | `SELECT COUNT(*) FROM ProjectTechnologies` | 4 |

   Para sumar los elementos de un arreglo en MongoDB se usa `$size`. Por ejemplo, para las
   competencias de los usuarios:

   ```js
   db.users.aggregate([{ $group: { _id: null, total: { $sum: { $size: '$skills' } } } }])
   ```

2. **Revisar las referencias.** En SQL Server una llave foránea no deja guardar una referencia rota.
   Si la carga terminó sin errores, todas las referencias apuntan a filas que existen.
3. **Comparar algunos datos.** Por ejemplo, el equipo de cada iniciativa: en MongoDB,
   `members.length`; en SQL Server, `SELECT InitiativeId, COUNT(*) FROM InitiativeMembers WHERE
   RemovedAt IS NULL GROUP BY InitiativeId`. Con la muestra da 1, 4, 1 y 2.
4. **Comparar las respuestas de la API.** Las dos rutas de [`docs/rutas.md`](rutas.md) deben devolver
   los mismos datos que hoy devuelve Express, con la única diferencia de los identificadores.