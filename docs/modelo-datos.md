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
