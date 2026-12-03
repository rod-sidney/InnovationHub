# Innovation Hub

Proyecto del curso SOFT-12-C1 -- Programación Web Avanzada

**Estudiante:** Sidney Rodríguez Carranza

**Sección:** SCV2   **Periodo:** III Cuatrimestre 2026

**Docente:** Álvaro Cordero Peña

## Descripción

Aplicación web que permite publicar ideas, necesidades y retos, declarar las competencias que cada
iniciativa requiere y conformar equipos interdisciplinarios dentro de la comunidad universitaria.

- **Avance 1** (`avance1/`): prototipo navegable con HTML, CSS, JavaScript, Bootstrap y Sass.
- **Avance 2** (`cliente/` y `servidor/`): aplicación cliente-servidor. La interfaz es una aplicación
  de React (Vite) que consume una API propia hecha con Node.js y Express, y la información se guarda
  en MongoDB.
- **Tarea 3** (`docs/`): diseño de la base de datos relacional (SQL Server) para la entrega final, con
  el diagrama, las tablas, el plan de migración desde MongoDB, consultas SQL, el diseño de dos rutas y
  una investigación sobre Entity Framework Core. Ver [Diseño de la base de datos](#diseño-de-la-base-de-datos-relacional-tarea-3).
- **Entrega final** (`servidor-net/`): la API de Express se reemplaza por una API en C# con ASP.NET
  Core y Entity Framework Core sobre SQL Server. El cliente de React es el mismo: solo cambia la
  dirección de la API (`VITE_API_URL`). El servidor de Express se conserva como parte del historial.
  Ver [Entrega final](#entrega-final-api-en-aspnet-core-y-sql-server).

```
React (Vite)  --HTTP/JSON-->  API en Node.js con Express  -->  MongoDB
```

En la entrega final:

```
React (Vite)  --HTTP/JSON-->  API en ASP.NET Core (C#)  --Entity Framework Core-->  SQL Server
```

El cliente nunca se conecta a la base de datos: toda regla de negocio, verificación de permisos y
acceso a datos ocurre en el servidor.

## Estructura del repositorio

```
innovation-hub/
├── README.md
├── .gitignore
├── docs/
│   ├── api-contract.md      contrato de la API (rutas, verbos, formatos y códigos)
│   ├── modelo-datos.md      modelo de MongoDB y su diseño en tablas de SQL Server
│   ├── consultas.sql        consultas SQL sobre el modelo relacional
│   ├── rutas.md             diseño de dos rutas GET sobre las tablas
│   ├── investigacion-efcore.md  investigación sobre Entity Framework Core
│   ├── rutas-entrega-final.md   reglas de las rutas reservadas (sección 5.9 del contrato)
│   └── respuestas.md        documento de respuestas de la entrega final (5 preguntas)
├── avance1/                 prototipo del Avance 1 (se conserva)
├── cliente/                 aplicación React
│   ├── .env.example
│   └── src/
│       ├── api/             funciones que llaman a la API (una por recurso) y a GitHub
│       ├── componentes/     componentes por dominio: comunes, layout, iniciativas,
│       │                    solicitudes, usuarios y proyectos
│       ├── contexto/        sesión compartida con Context de React
│       ├── paginas/         una página por ruta de React Router
│       ├── styles/          Bootstrap y Sass del Avance 1
│       └── utils/           validaciones, etiquetas, formato de fechas e imágenes
├── servidor/                API con Express
│   ├── .env.example
│   ├── datos-prueba/        datos que carga el script de semilla
│   └── src/
│       ├── config/          variables de entorno y conexión a MongoDB
│       ├── rutas/           enrutamiento: ruta + verbo + middlewares -> controlador
│       ├── controladores/   capa HTTP: valida la entrada, llama al servicio y responde
│       ├── servicios/       lógica de negocio: reglas RN y visibilidad
│       ├── modelos/         acceso a datos: esquemas de Mongoose
│       ├── middlewares/     sesión (JWT) y manejo uniforme de errores
│       ├── validaciones/    validación de cuerpos y parámetros
│       └── utils/           errores, paginación, representaciones y valores controlados
├── servidor-net/            API de la entrega final con ASP.NET Core y EF Core
│   ├── sql/                 scripts de SQL Server: crear la base y cargar los datos de prueba
│   ├── Controladores/       capa HTTP: ruta + verbo + atributos de sesión -> servicio
│   ├── Servicios/           lógica de negocio: reglas RN y visibilidad
│   ├── Validaciones/        validación de cuerpos y parámetros (los mismos mensajes que Express)
│   ├── Modelos/             entidades de EF Core: una clase por tabla
│   ├── Datos/               InnovationHubContext: el DbContext con un DbSet por tabla
│   ├── Dtos/                lo que entra y lo que sale de cada ruta (records)
│   ├── Middlewares/         errores uniformes, lectura del JSON y sesión (JWT)
│   ├── Utilidades/          configuración, tokens, paginación, fechas y representaciones
│   └── Program.cs           arranque: servicios, CORS, middlewares y rutas
├── pruebas/                 colección de Postman de la API
│   ├── innovation-hub.postman_collection.json      servidor de Express (Avance 2)
│   └── innovation-hub-net.postman_collection.json  API de .NET (entrega final)
└── herramientas/            script que genera la tabla de commits de este README
```

## Requisitos

- Node.js 20.19 o superior (lo exige Mongoose 9; probado con Node.js 24) y npm.
- MongoDB Community Server 8 o superior escuchando en `localhost:27017`.
- Postman (opcional) para ejecutar la colección de pruebas.
- Para la entrega final: .NET SDK 10, SQL Server 2022 Express con autenticación de Windows y la
  extensión SQL Server (mssql) de Visual Studio Code (o SQL Server Management Studio) para ejecutar los
  scripts.

## 1. Instalar las dependencias

Cada parte tiene su propio `package.json`. Las dependencias (`node_modules`) no se suben al
repositorio, así que se instalan una vez:

```bash
cd servidor
npm install
cd ../cliente
npm install
```

## 2. Configurar las variables de entorno

Los archivos `.env` no se suben al repositorio porque pueden tener secretos. Cada carpeta trae un
`.env.example` que se copia con el nombre `.env`:

```bash
cp servidor/.env.example servidor/.env
cp cliente/.env.example cliente/.env
```

(En PowerShell: `Copy-Item servidor/.env.example servidor/.env`.)

**servidor/.env**

| Variable | Ejemplo | Para qué sirve |
|---|---|---|
| `PORT` | `3000` | Puerto donde escucha la API |
| `MONGODB_URI` | `mongodb://127.0.0.1:27017/innovation-hub` | Cadena de conexión de MongoDB |
| `CLIENT_ORIGIN` | `http://localhost:5173` | Origen del cliente permitido por CORS |
| `SESSION_HOURS` | `8` | Horas que dura una sesión (el JWT vence después de este tiempo) |
| `JWT_SECRET` | (64 caracteres al azar) | Clave secreta con la que el servidor firma los JWT; mínimo 32 caracteres |

`JWT_SECRET` viene vacía en el `.env.example` a propósito: cada quien genera la suya y el servidor no
arranca sin ella. Para generarla y pegarla en `servidor/.env`:

```bash
node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"
```

**cliente/.env**

| Variable | Ejemplo | Para qué sirve |
|---|---|---|
| `VITE_API_URL` | `http://localhost:3000/api` | Dirección de la API (en la entrega final solo cambia este valor) |
| `VITE_GITHUB_API_URL` | `https://api.github.com` | API pública de GitHub |

## 3. Levantar la base de datos y cargar los datos de prueba

1. Instalar MongoDB Community Server (incluye el servicio de Windows) y, si se quiere, MongoDB Compass:
   ```bash
   winget install MongoDB.Server
   winget install MongoDB.Compass.Full
   ```
   También se puede descargar el instalador desde mongodb.com. El instalador deja MongoDB como un
   servicio de Windows que se inicia solo.
2. Comprobar que el servicio está encendido (PowerShell):
   ```bash
   Get-Service MongoDB
   ```
3. Cargar los datos de prueba (vacía las colecciones y vuelve a llenarlas):
   ```bash
   cd servidor
   npm run seed
   ```
   La base de datos `innovation-hub` se crea sola. El script guarda las contraseñas con bcrypt y
   crea los índices (correo único, solicitud pendiente única, proyecto único por iniciativa y
   limpieza de los tokens revocados).

## 4. Ejecutar el servidor

```bash
cd servidor
npm run dev
```

`npm run dev` usa `node --watch`: el servidor se reinicia solo al guardar un archivo. Para
comprobar que funciona, abrir `http://localhost:3000/api/health` (responde `{"status":"ok"}`).

## 5. Ejecutar el cliente

En otra terminal:

```bash
cd cliente
npm run dev
```

Abrir `http://localhost:5173`. El cliente usa el puerto 5173 de forma fija porque es el origen que el
servidor acepta por CORS.

## 6. Probar la API con Postman

1. Cargar los datos de prueba (`npm run seed`) y encender el servidor.
2. En Postman: *Import* → `pruebas/innovation-hub.postman_collection.json`.
3. Ejecutar la colección completa en orden (*Run collection*): unas peticiones usan los tokens e
   identificadores que guardan las anteriores.

Cada recurso tiene casos **[Correcta]**, **[Datos inválidos]**, **[Inexistente]** y
**[No autorizado]**, y los casos **[Conflicto]** prueban las reglas de negocio (409). También se
puede ejecutar desde la terminal con Newman:

```bash
npx newman run pruebas/innovation-hub.postman_collection.json
```

## Entrega final: API en ASP.NET Core y SQL Server

La API de `servidor-net/` responde las mismas rutas del contrato que la de Express, con los mismos
códigos de estado y mensajes. Solo cambian la dirección (`http://localhost:5000/api`) y los
identificadores, que ahora son números de SQL Server enviados como texto (`"id": "7"`).

### 1. Crear la base de datos y cargar los datos de prueba

En Visual Studio Code, con la extensión SQL Server (mssql), conectarse a `localhost\SQLEXPRESS`
(autenticación de Windows) y ejecutar, en este orden:

1. `servidor-net/sql/01-crear-base.sql`: crea la base `InnovationHub` con sus tablas, llaves,
   restricciones e índices. Si la base ya existe, la borra y la crea de nuevo.
2. `servidor-net/sql/02-datos-prueba.sql`: carga todos los datos de prueba del Avance 2. Se puede
   ejecutar cada vez que se quiera volver a los datos iniciales (por ejemplo, antes de Postman).

### 2. Guardar los secretos con User Secrets

La cadena de conexión y la clave de los JWT no se escriben en el código ni en `appsettings.json`: se
guardan con User Secrets, fuera del repositorio, como en los laboratorios. En la carpeta `servidor-net`:

```bash
cd servidor-net
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost\SQLEXPRESS;Database=InnovationHub;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:Clave" "<clave de al menos 32 caracteres>"
```

La clave se genera con el mismo comando del servidor de Express:

```bash
node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"
```

`dotnet user-secrets list` muestra los valores guardados.

| Valor | Dónde | Para qué sirve |
|---|---|---|
| `ConnectionStrings:InnovationHub` | User Secrets | Cadena de conexión de SQL Server |
| `Jwt:Clave` | User Secrets | Clave secreta con la que la API firma los JWT; mínimo 32 caracteres |
| `OrigenCliente` | `appsettings.json` | Origen del cliente permitido por CORS (`http://localhost:5173`) |
| `HorasSesion` | `appsettings.json` | Horas que dura una sesión (8) |

### 3. Ejecutar la API

```bash
cd servidor-net
dotnet run
```

La API escucha en `http://localhost:5000` (`Properties/launchSettings.json`). Para comprobar que
funciona, abrir `http://localhost:5000/api/health`. Si falta un secreto o SQL Server no responde, la API
no arranca y el mensaje dice qué falta.

### 4. Conectar el cliente

En `cliente/.env` se cambia una sola línea: `VITE_API_URL=http://localhost:5000/api`. Después se
ejecuta `npm run dev` en la carpeta `cliente`, igual que antes: el código de React no cambia. Para
volver al servidor de Express basta con poner otra vez `http://localhost:3000/api`.

### 5. Probar la API con Postman

1. Ejecutar `02-datos-prueba.sql` y encender la API.
2. En Postman: *Import* → `pruebas/innovation-hub-net.postman_collection.json`.
3. Ejecutar la colección completa en orden (*Run collection*).

Es la misma colección del Avance 2 con la dirección y los identificadores de SQL Server, más la carpeta
«9. Rutas de la entrega final» con las rutas reservadas en la sección 5.9 del contrato. Con Newman:

```bash
npx newman run pruebas/innovation-hub-net.postman_collection.json
```

**Los dos CRUD escogidos para presentación final**:

| Parte | Rutas | Pantallas de React |
|---|---|---|
| Inicio de sesión | `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me` | Registro, Iniciar sesión, Cerrar sesión |
| **CRUD A: Iniciativas** | `GET /api/initiatives` (búsqueda, filtros y páginas), `GET /api/initiatives/{id}`, `POST /api/initiatives`, `PUT /api/initiatives/{id}`, `DELETE /api/initiatives/{id}` (elimina o archiva) | Catálogo, Detalle, Publicar, Editar, Eliminar o archivar |
| **CRUD B: Solicitudes de participación** | `POST /api/requests`, `GET /api/requests/sent`, `GET /api/requests/received`, `GET /api/requests/{id}`, `PUT /api/requests/{id}`, `PATCH /api/requests/{id}/status` (cancelar, aceptar o rechazar) | Solicitar participación, Mis solicitudes, Editar solicitud, Solicitudes recibidas |

Además se migraron las demás rutas del contrato (usuarios, competencias, equipo y proyectos), que usan
las otras pantallas de React, y las cinco rutas reservadas de la sección 5.9
(`docs/rutas-entrega-final.md`).

**Autorización: nivel completo.** Las rutas protegidas responden `401` sin un token válido, y además el
servidor verifica la propiedad y la visibilidad: solo quien es dueño de una iniciativa o de una solicitud
puede modificarla, cada usuario ve solo lo que le corresponde según la visibilidad, y se responde `403`
cuando hay sesión pero no hay permiso.

**Documento de respuestas:** [docs/respuestas.md](docs/respuestas.md).

## Cuentas de prueba

Todas usan la contraseña `Hub12345`.

| Correo | Para probar |
|---|---|
| `cmontero@ucenfotec.ac.cr` | Estudiante: propietaria de una iniciativa pública con solicitudes pendientes y de una privada; miembro de una restringida |
| `svargas@ucenfotec.ac.cr` | Estudiante: propietaria de una iniciativa restringida; tiene una solicitud pendiente |
| `vmorales@ucenfotec.ac.cr` | Estudiante: su iniciativa ya tiene un miembro y se puede convertir en proyecto |
| `lmendez@ucenfotec.ac.cr` | Estudiante: propietaria del proyecto TutorHub (repositorio de GitHub válido) |
| `ecampos@ucenfotec.ac.cr` | Docente: propietaria del proyecto EcoDatos (repositorio inexistente, para ver el manejo de errores de GitHub) |
| `equiros@ucenfotec.ac.cr` | Docente: propietario de una iniciativa institucional |
| `admin.innovationhub@ucenfotec.ac.cr` | La única cuenta de administrador (puede agregar competencias al catálogo) |

## Documentación

- [Contrato de la API](docs/api-contract.md): rutas, verbos, formato de peticiones y respuestas,
  códigos de estado, formato uniforme de errores y reglas de negocio que verifica el servidor.
- [Modelo de datos](docs/modelo-datos.md): colecciones de MongoDB y por qué cada relación se resolvió
  con documentos embebidos o con referencias (primera parte del documento).

### Diseño de la base de datos relacional (Tarea 3)

En la entrega final el servidor pasa a .NET con Entity Framework Core y los datos pasan a SQL Server.
Estos documentos son el diseño de esa base de datos:

- [Diagrama y relaciones](docs/modelo-datos.md#diagrama): diagrama entidad-relación, cómo se resuelve
  cada relación y la tabla «Del documento a la tabla».
- [Descripción de cada tabla](docs/modelo-datos.md#tablas): columnas, tipos, llaves, reglas `UNIQUE` y
  `CHECK`, y qué pasa al borrar.
- [Plan de migración](docs/modelo-datos.md#plan-de-migración): los seis pasos para pasar los datos de
  MongoDB a SQL Server, con la tabla de equivalencias y los datos de prueba.
- [Consultas SQL](docs/consultas.sql): JOIN 1 a muchos y muchos a muchos, conteo con `GROUP BY`,
  `UPDATE`, `DELETE` e instrucciones que la base rechaza, cada una con su resultado esperado.
- [Diseño de dos rutas de lectura](docs/rutas.md): `GET /api/initiatives` y
  `GET /api/initiatives/{id}` sobre las tablas, con sus consultas y el JSON que responderían.
- [Investigación sobre EF Core](docs/investigacion-efcore.md): proyección con `Select`, `Include`,
  `AsNoTracking`, entidad intermedia y paginación con `Skip` y `Take`.

### Entrega final

- [Documento de respuestas](docs/respuestas.md): arquitectura, Entity Framework, DTO, records y la
  comparación de los dos servidores, con extractos del código del proyecto.
- [Rutas de la entrega final](docs/rutas-entrega-final.md): reglas y errores de las cinco rutas
  reservadas en la sección 5.9 del contrato, ya implementadas en la API de .NET.
- Los datos de los ejemplos de la Tarea 3 (plan de migración, consultas y rutas) son una muestra para
  entender cómo funcionan; la carga real es `servidor-net/sql/02-datos-prueba.sql`.

## Decisiones de diseño (Avance 2)

1. **Servidor en capas:** las rutas definen la dirección, el verbo y los middlewares; los
   controladores leen y validan la petición y responden con el código de estado; los servicios
   aplican las reglas de negocio; los modelos de Mongoose son el acceso a datos. Ningún archivo
   mezcla las cuatro responsabilidades.
2. **Contrato pensado para dos implementaciones:** rutas, parámetros y campos en inglés, valores
   controlados como códigos (`public`, `pending`...), identificadores como texto opaco, fechas ISO y un
   único formato de error. Así el servidor de .NET de la entrega final puede responder igual.
3. **Validación en los dos lados:** el cliente valida para dar una respuesta inmediata y el servidor
   vuelve a validar todo (`servidor/src/validaciones`). El servidor solo copia los campos permitidos,
   así que el cliente no puede elegir el propietario, el rol ni el estado.
4. **Autorización en el servidor:** `servicios/visibilidad.js` decide qué iniciativas, equipos y
   proyectos ve cada usuario (cuatro niveles de visibilidad). Ocultar un botón en React nunca
   reemplaza esa verificación.
5. **Sesiones con JSON Web Tokens (JWT):** al iniciar sesión el servidor entrega un JWT firmado con la
   clave `JWT_SECRET`. El token lleva el id del usuario (`sub`), un id propio (`jti`) y la fecha en
   que vence (`exp`); en cada petición el middleware comprueba la firma y la fecha, así que un token
   alterado o vencido se rechaza con `401`. Como un JWT sirve hasta que vence, cerrar sesión guarda
   su `jti` en la colección `revokedTokens` y el middleware rechaza los tokens de esa lista. Un
   índice TTL borra cada registro cuando el token ya habría vencido.
6. **Contraseñas con bcrypt:** se guardan con hash y sal; el campo tiene `select: false` y las
   respuestas se arman campo por campo, así que nunca salen hashes ni secretos.
7. **Listados resueltos en MongoDB:** búsqueda, filtros, orden y paginación con `find`, `sort`, `skip`
   y `limit`; el servidor no descarga colecciones completas para filtrarlas o paginarlas en memoria.
8. **Modelo de datos documentado:** el equipo vive embebido en la iniciativa (acotado y siempre se lee
   con ella), y las solicitudes y los proyectos van en sus propias colecciones con referencias (ver
   `docs/modelo-datos.md`).
9. **Cliente organizado por dominio:** páginas por ruta, componentes reutilizables con props y
   children, estado inmutable, formularios controlados, Context para la sesión y `useEffect` con
   `AbortController` para cancelar las peticiones al desmontar un componente.
10. **GitHub desde el cliente y sin token:** un token en el navegador quedaría expuesto; se usa el
    acceso público y se manejan los casos de repositorio inexistente o privado, límite de consultas,
    servicio no disponible y respuesta inválida.
11. **Diseño del Avance 1:** se trasladaron las mismas variables y parciales de Sass, con Sass 1.100.0
    fijo: desde la 1.101, Sass escribe algunos colores calculados en porcentajes y eso rompe los íconos
    SVG que Bootstrap incrusta en el CSS.

## Decisiones de diseño (Avance final)

1. **Database First:** los scripts de `servidor-net/sql/` crean las
   tablas con sus llaves, restricciones `CHECK` y `UNIQUE` e índices filtrados; Entity Framework Core
   solo las usa. Cada `DbSet` se llama como su tabla y cada propiedad como su columna, así EF encuentra
   todo por convención.
2. **Las mismas capas que en Express:** controladores (capa HTTP), validaciones, servicios (reglas de
   negocio y visibilidad) y el contexto de EF Core (acceso a datos). Cada archivo de Express tiene su
   par en .NET con un nombre parecido.
3. **El contrato no cambia:** las respuestas se arman campo por campo (`Utilidades/Representaciones.cs`)
   y los errores salen siempre con la forma `{ "error": { ... } }` (`Middlewares/ManejoDeErrores.cs`),
   con los mismos códigos y mensajes que Express. El cuerpo JSON se lee aparte
   (`Middlewares/LectorDeJson.cs`) para que un JSON mal escrito o mayor a 1 MB responda igual que antes.
4. **Sesión como el middleware de Express:** los atributos `[RequerirSesion]`, `[SesionOpcional]` y
   `[RequerirAdministrador]` (`Middlewares/Autenticacion.cs`) corren antes del método del controlador,
   como `requerirSesion` en las rutas de Express. Verifican el JWT (firma, vencimiento, `jti` en
   `RevokedTokens` y que la cuenta exista y esté activa). Al cerrar sesión se borran los tokens
   revocados que ya vencieron, porque SQL Server no tiene índices TTL.
5. **Secretos fuera del repositorio:** la cadena de conexión y la clave de los JWT viven en User Secrets.
6. **La base compara sin mayúsculas ni tildes:** la intercalación `Modern_Spanish_CI_AI` hace que
   «lucia» encuentre a «Lucía», que «ANA@…» y «ana@…» sean el mismo correo y que el orden alfabético
   sea el del español.
7. **Reglas que también cuida la base:** además de los servicios, la base impide una segunda solicitud
   pendiente, a una persona repetida en el equipo actual y un segundo proyecto por iniciativa (índices
   únicos). Si dos peticiones llegan a la vez, el error de la base se convierte en el mismo `409`.
8. **Listas que se reemplazan en una transacción:** al modificar un perfil, una iniciativa o un
   proyecto, sus listas (competencias, intereses, etiquetas y tecnologías) se borran y se vuelven a
   insertar dentro de una transacción: si algo falla, no queda nada a medias.
9. **Listados resueltos en SQL Server:** filtros con `Where`, orden con `OrderBy` y páginas con `Skip`
   y `Take`, que EF Core convierte en `OFFSET … FETCH`; el total sale aparte con `CountAsync`.
10. **El servidor de Express se conserva** en `servidor/` como parte del historial: las dos APIs cumplen
    el mismo contrato.
11. **Diferencias con los laboratorios, y por qué:**
    - El cuerpo JSON se lee en `LectorDeJson` y se valida en `Validaciones/`, en lugar de `[FromBody]` y
      `ValidarAsync`: así un JSON mal escrito, un campo con otro tipo o un id inválido responden con el
      mismo error y los mismos mensajes que Express.
    - Los servicios lanzan `ErrorApi` y `ManejoDeErrores` arma la respuesta (como `errores.js` en Express),
      en lugar de devolver una lista de errores: un mismo error puede salir de muchos lugares y siempre
      tiene el formato del contrato.
    - Las contraseñas usan BCrypt (y no `PasswordHasher`) porque los datos de prueba traen los hashes de
      bcrypt del Avance 2. La sesión usa los atributos de `Middlewares/Autenticacion.cs` (y no
      `[Authorize]`) porque el contrato exige el `401` con su cuerpo de error, el `403 ACCOUNT_INACTIVE`
      y la lista de tokens revocados.
    - Las lecturas usan `Include` y `Representaciones` (en lugar de `Select` a un DTO) para armar las
      mismas respuestas en todas las rutas, como `representaciones.js` en Express. Las consultas que
      solo leen usan `AsNoTracking` y las páginas se piden a la base con `Skip` y `Take`.

## Avance 1

### Cómo ejecutar el prototipo

**Nota:** el prototipo usa `fetch` para leer archivos JSON locales, así que abrirlo directamente
desde el disco (`file://`) genera un error de CORS. Para ejecutarlo:

1. Abrir el proyecto en un editor como Visual Studio Code.
2. Utilizar una extensión de servidor local (como Live Server).
3. Abrir `avance1/index.html` con el servidor (clic derecho → *Open with Live Server*).

### Cómo compilar los estilos del prototipo (Sass)

Los estilos se escriben en `avance1/scss/` y se compilan a `avance1/css/`. El CSS compilado ya está
incluido, así que no hace falta compilar para ver el prototipo. Desde la raíz del repositorio:

```bash
npm install
npm run sass
```

### Decisiones de diseño del Avance 1

1. **Diseño Responsive y UI:** Bootstrap 5 junto con Sass para una interfaz responsive (mobile-first),
   accesible y visualmente coherente.
2. **Persistencia simulada:** `localStorage` guardaba las iniciativas nuevas en el navegador. Desde el
   Avance 2 la persistencia está en MongoDB.
3. **Carga asíncrona:** los datos iniciales se leían de archivos `.json` con `fetch` y `async/await`.
4. **Enrutamiento por parámetros:** `URLSearchParams` leía el `?id=X` de la dirección. En el Avance 2
   lo reemplaza React Router (`/iniciativas/:id`).
5. **Delegación de eventos** para los elementos creados dinámicamente.
6. **Validación propia** con `novalidate` y un mensaje por campo, que el Avance 2 conserva en React.
7. **Contenido seguro:** `escaparHTML()` evitaba que los datos se interpretaran como HTML. En React,
   JSX escapa el texto de forma automática.

## Resumen de commits

**Avance 1:** 1-18. Total: 18 commits.
**Avance 2:** 19-58. Total: 40 commits.
**Tarea 3:** 59-63. Total: 5 commits.
**Avance 3:** 64- . Total: .
 
<!-- INICIO TABLA COMMITS -->

| # | Fecha | Hash | Mensaje | Zona | Cambio |
|---|---|---|---|---|---|
| 1 | 2026-09-06 | 5527ee9 | Crear estructura del avance 1 y documentación inicial | Global | Carpetas |
| 2 | 2026-09-06 | 92965c3 | Creación tabla resumen de commits | Global | README.md |
| 3 | 2026-09-06 | f71deb0 | Automatización de la tabla de commits | Global | Script y hook |
| 4 | 2026-09-06 | ed3d29a | Corrección de automatización de tabla de commits y cambios en README | Global | Script y hook |
| 5 | 2026-09-06 | 4d7eb50 | Corrección automatización tabla de commits | Global | Script tabla-commit.sh |
| 6 | 2026-09-06 | 7d6298d | Creación de pantallas mínimas para el avance 1. Modificación de catalogo-de-iniciativas.html y detalle-de-iniciativas.html. | avance1/paginas | Archivos HTML de vistas |
| 7 | 2026-09-08 | 1eefcf8 | Edición de la pantalla de la página principal | avance1/paginas/index.html | Estructura HTML |
| 8 | 2026-09-21 | e2d52b0 | Se desarrolla el contenido y forms de las páginas: detalle-de-iniciativa.html, modificacion-y-eliminacion.html y publicar-iniciativa.html | avance1/paginas | paginas/detalle-de-iniciativa.html, paginas/modificacion-y-eliminacion.html, paginas/registro-de-iniciativa.html |
| 9 | 2026-09-21 | cf81c36 | Se desarrolla el contenido y forms de las páginas: perfil-de-usuario y solicitud-de-participacion HTML. |  |  |
| 10 | 2026-09-25 | d3aaa96 | Configuración inicial de scss y se agregan links de bootstrap a los HTML | avance1/scss, avance1/paginas | Carpetas |
| 11 | 2026-09-25 | 39ec900 | Aplicar cambios de bootstrap y sass a la página principal | avance1/paginas, avance1/scss, avance1/css | index.html |
| 12 | 2026-09-26 | e44b115 | Se modifica la página de catálogo de iniciativas para añadir los estilos de bootstrap y css | avance1/paginas, avance1/css | catalogo-de-iniciativa.html |
| 13 | 2026-09-27 | 15b7cef | Se modifica la página de detalle de iniciativa, añadiendo los estilos | avance1/scss, avance1/paginas, avance1/css | detalle-de-iniciativa.html |
| 14 | 2026-09-27 | 73cab78 | Se modifican las páginas de modificación y elimminación de iniciativas, perfil de usuario, registro de iniciativas y solicitud de perticipación + correcciones de la página catálogo de iniciativas, para añadir los estilos | avance1/paginas, avance1/css, avance1/scss | modificacion-y-eliminacion.html, perfil-de-usuario.html, registro-de-iniciativa.html, solicitud-de-participacion.html |
| 15 | 2026-09-27 | 6163a4e | Se crean archivos js y se modifican archivos json para que las páginas catalogo de iniciativas, detalle de iniciativa y modificacion y eliminacion puedan traer los datos por medio de ellos | avance1/datos, avance1/js, avance1/paginas | catalogo-de-iniciativas.html, detalle-de-iniciativa.html, modificacion-y-eliminacion.html |
| 16 | 2026-09-27 | 70c08a4 | Correcciones js y de archivos json para poder cargar los datos | avance1/datos, avance1/js | iniciativas.json, userprofile.json, api.js, app.js, ui.js |
| 17 | 2026-09-27 | 98ff89f | Se modifican archivos js para implementar la funcionalidad en archivos html: perfil, registro de iniciativa, solicitud de participacion | avance1/js, avance1/paginas | index.html, perfil-de-usuario.html, registro-de-iniciativa.html, solicitud-de-participacion.html |
| 18 | 2026-09-27 | 92f9878 | Se hace la edición final del README | Global | README.md |
| 19 | 2026-11-02 | 15bcdc6 | Correcciones del avance 1 y preparación para avance 2 | /avance1 | /datos, /img, /js, /paginas, /scss/main.scss, index.html, package.json |
| 20 | 2026-11-02 | 75d5b58 | Diseñar el modelo de datos para MongoDB con decisiones de embebido y referencia | docs | modelo-datos.md |
| 21 | 2026-11-02 | 3a04060 | Definir las convenciones del contrato de la API y las rutas de autenticación, usuarios y competencias | docs | api-contract.md |
| 22 | 2026-11-03 | f0b8ccb | Completar el contrato de la API con iniciativas, equipo, solicitudes y proyectos | docs | api-contract.md |
| 23 | 2026-11-03 | ef959dc | Crear el proyecto del servidor con Express y configurar CORS | servidor, Global | package.json, .env.example, app.js, server.js, env.js, .gitignore |
| 24 | 2026-11-03 | 9a3f8c6 | Agregar el manejo uniforme de errores y de rutas inexistentes | servidor/src | ErrorApi.js, errores.js, app.js |
| 25 | 2026-11-03 | 859ce46 | Conectar el servidor con MongoDB mediante Mongoose | servidor | db.js, env.js, server.js, package.json, .env.example |
| 26 | 2026-11-03 | abea8a1 | Crear los modelos de usuarios, competencias y sesiones | servidor/src/modelos | valores.js, Usuario.js, Competencia.js, Sesion.js |
| 27 | 2026-11-03 | fd56598 | Crear los modelos de iniciativas, solicitudes y proyectos | servidor/src/modelos | Iniciativa.js, Solicitud.js, Proyecto.js |
| 28 | 2026-11-03 | d171d03 | Agregar los datos de prueba y el script para cargarlos en MongoDB | servidor | datos-prueba, seed.js, db.js, package.json |
| 29 | 2026-11-03 | ed79c51 | Agregar funciones reutilizables de validación, paginación y búsqueda | servidor/src | reglas.js, paginacion.js, texto.js |
| 30 | 2026-11-03 | 7de12f6 | Implementar la consulta del catálogo de competencias | servidor/src | competencias.rutas.js, competencias.controlador.js, competencias.servicio.js, competencias.validacion.js, representaciones.js |
| 31 | 2026-11-03 | d03db10 | Implementar el registro y el inicio de sesión con contraseñas cifradas | servidor/src | autenticacion.rutas.js, autenticacion.controlador.js, autenticacion.servicio.js, autenticacion.validacion.js, tokens.js |
| 32 | 2026-11-04 | f7c7960 | Proteger rutas con el middleware de sesión y agregar cierre de sesión, usuario actual y alta de competencias | servidor/src | middlewares/autenticacion.js, autenticacion, competencias |
| 33 | 2026-11-04 | 5fab554 | Implementar la búsqueda paginada de usuarios y la consulta y modificación del perfil | servidor/src | usuarios.rutas.js, usuarios.controlador.js, usuarios.servicio.js, usuarios.validacion.js |
| 34 | 2026-11-04 | bed07d5 | Implementar el catálogo de iniciativas con visibilidad, búsqueda, filtros, orden y paginación | servidor/src | iniciativas.rutas.js, iniciativas.controlador.js, iniciativas.servicio.js, iniciativas.validacion.js, visibilidad.js |
| 35 | 2026-11-04 | 9a1f35a | Implementar el detalle de iniciativa según su visibilidad y la relación del usuario | servidor/src | iniciativas.servicio.js, visibilidad.js, representaciones.js, iniciativas.controlador.js, iniciativas.rutas.js |
| 36 | 2026-11-04 | 386dd83 | Implementar el registro y la modificación de iniciativas con validación en el servidor | servidor/src | iniciativas.servicio.js, iniciativas.validacion.js, iniciativas.controlador.js, iniciativas.rutas.js |
| 37 | 2026-11-04 | 5a7a607 | Implementar la eliminación o el archivado de iniciativas según su información relacionada | servidor/src | iniciativas.servicio.js, iniciativas.controlador.js, iniciativas.rutas.js |
| 38 | 2026-11-04 | 7645624 | Implementar la consulta del equipo y el retiro de miembros | servidor/src | iniciativas.rutas.js, equipo.controlador.js, equipo.servicio.js, equipo.validacion.js, visibilidad.js |
| 39 | 2026-11-04 | 9c6c8fc | Implementar el registro, la consulta, los listados y la modificación de solicitudes | servidor/src | solicitudes.rutas.js, solicitudes.controlador.js, solicitudes.servicio.js, solicitudes.validacion.js, representaciones.js |
| 40 | 2026-11-04 | 4768af3 | Implementar la cancelación, la aceptación y el rechazo de solicitudes con incorporación al equipo | servidor/src | solicitudes.servicio.js, solicitudes.validacion.js, solicitudes.controlador.js, solicitudes.rutas.js |
| 41 | 2026-11-04 | 5809895 | Implementar la conversión de iniciativas en proyectos, su listado y su detalle | servidor/src | proyectos.rutas.js, proyectos.controlador.js, proyectos.servicio.js, proyectos.validacion.js, visibilidad.js, representaciones.js |
| 42 | 2026-11-04 | bbc9773 | Agregar la colección de Postman con casos correctos, inválidos, inexistentes y no autorizados. Todas las pruebas pasan | pruebas | innovation-hub.postman_collection.json |
| 43 | 2026-11-05 | 7897fc7 | Crear el proyecto del cliente con React y Vite | cliente | package.json, vite.config.js, index.html, main.jsx, App.jsx, imágenes predeterminadas |
| 44 | 2026-11-05 | 2536269 | Se trasladan los estilos de Bootstrap y Sass del avance 1 al cliente. Además, se agrega el diseño base y las rutas con React Router, incluida la página no encontrada | cliente/src y /src/styles | main.scss, _variables.scss, _tarjetas.scss, _detalle.scss, _estados.scss, _componentes.scss, App.jsx, main.jsx, Encabezado.jsx, PiePagina.jsx, Inicio.jsx, NoEncontrada.jsx |
| 45 | 2026-11-05 | 501fd9d | Crear el cliente HTTP con la dirección del servidor en variables de entorno y los estados de carga, error y vacío. También se implementa el catálogo con búsqueda, filtros, orden y paginación resueltos en el servidor | cliente/src | cliente.js, iniciativas.js, Cargando.jsx, MensajeError.jsx, SinResultados.jsx, TarjetaIniciativa.jsx, Inicio.jsx, Catalogo.jsx, FiltrosIniciativas.jsx, Paginacion.jsx, OpcionesCompetencias.jsx, competencias.js, App.jsx, .env.example |
| 46 | 2026-11-05 | ad3ca66 | Implementar el detalle de iniciativa a partir del parámetro de la ruta | cliente/src | DetalleIniciativa.jsx, EquipoIniciativa.jsx, DatoMeta.jsx, Tarjeta.jsx, iniciativas.js, App.jsx |
| 47 | 2026-11-05 | 069b42a | Implementar la sesión con Context: registro, inicio y cierre de sesión con token | cliente/src | SesionContexto.jsx, autenticacion.js, cliente.js, IniciarSesion.jsx, Registro.jsx, Encabezado.jsx, Campo.jsx, CampoImagen.jsx, validaciones.js, imagenes.js |
| 48 | 2026-11-05 | 12138d0 | Mostrar en el detalle las acciones según la sesión y la relación con la iniciativa | cliente/src | AccionesIniciativa.jsx, Aviso.jsx, DetalleIniciativa.jsx, Catalogo.jsx |
| 49 | 2026-11-05 | c8a0a8d | Proteger las rutas con sesión e implementar el formulario para publicar y modificar iniciativas | cliente/src | RutaProtegida.jsx, FormularioIniciativa.jsx, SelectorCompetencias.jsx, CampoEtiquetas.jsx, NuevaIniciativa.jsx, EditarIniciativa.jsx, validaciones.js, iniciativas.js, App.jsx |
| 50 | 2026-11-05 | 5c4bd60 | Implementar la eliminación o el archivado de iniciativas y el retiro de miembros con confirmación | cliente/src | ModalConfirmacion.jsx, DetalleIniciativa.jsx, AccionesIniciativa.jsx, EquipoIniciativa.jsx, Catalogo.jsx, iniciativas.js |
| 51 | 2026-11-06 | 34f4e6f | Implementar la solicitud de participación y Mis solicitudes con edición y cancelación | cliente/src | SolicitarParticipacion.jsx, EditarSolicitud.jsx, MisSolicitudes.jsx, FormularioSolicitud.jsx, TarjetaSolicitud.jsx, solicitudes.js, validaciones.js, App.jsx |
| 52 | 2026-11-06 | 5a6097d | Implementar las solicitudes recibidas con filtros, aceptación y rechazo | cliente/src | SolicitudesRecibidas.jsx, PestanasSolicitudes.jsx, MisSolicitudes.jsx, AccionesIniciativa.jsx, solicitudes.js, App.jsx |
| 53 | 2026-11-06 | 58c5b00 | Implementar el perfil: consulta y modificación con competencias por nivel, intereses y foto | cliente/src | MiPerfil.jsx, PerfilUsuario.jsx, VistaPerfil.jsx, FormularioPerfil.jsx, CompetenciasConNivel.jsx, IniciativasDelUsuario.jsx, usuarios.js, SesionContexto.jsx, validaciones.js, App.jsx |
| 54 | 2026-11-06 | 2134a46 | Implementar la búsqueda y el filtrado de usuarios | cliente/src | Usuarios.jsx, FiltrosUsuarios.jsx, TarjetaUsuario.jsx, usuarios.js, App.jsx |
| 55 | 2026-11-06 | e4a95cf | Implementar la conversión en proyecto, el listado y el detalle de proyectos | cliente/src | ConvertirEnProyecto.jsx, Proyectos.jsx, DetalleProyecto.jsx, FormularioProyecto.jsx, TarjetaProyecto.jsx, proyectos.js, AccionesIniciativa.jsx, DetalleIniciativa.jsx, validaciones.js, App.jsx |
| 56 | 2026-11-06 | 438c817 | Mostrar la información del repositorio con la API de GitHub y manejar sus errores | cliente | github.js, InfoRepositorio.jsx, DetalleProyecto.jsx, .env.example |
| 57 | 2026-11-06 | 970c7b9 | Correcciones: puerto ocupado, versión de Node, repositorio sin nombre y textos | servidor, cliente, docs | server.js, package.json, proyectos.validacion.js, iniciativas.servicio.js, DetalleIniciativa.jsx, Inicio.jsx, api-contract.md |
| 58 | 2026-11-08 | 55dbd99 | entrega-2. Correcciones finales. | cliente, Global | package.json, DetalleIniciativa.jsx, Inicio.jsx, README.md |
| 59 | 2026-11-12 | d75c184 | Cambios de comentarios en representaciones.js y github.js |  |  |
| 60 | 2026-11-22 | 344b685 | Cambiar la sesión a JSON Web Tokens con lista de tokens revocados para que cerrar sesión invalide el acceso; se incluyen los ajustes de textos y la imagen de inicio | servidor, cliente, docs, pruebas | tokens.js, autenticacion.js, autenticacion.servicio.js, autenticacion.controlador.js, TokenRevocado.js, Sesion.js (se borra), env.js, seed.js, package.json, .env.example, SesionContexto.jsx, Inicio.jsx, github.js, visibilidad.js, EquipoTrabajando.jpg, api-contract.md, modelo-datos.md, innovation-hub.postman_collection.json, README.md |
| 61 | 2026-11-22 | 202e225 | Diseñar el modelo relacional: diagrama entidad-relación, cómo se resuelve cada relación y la tabla del documento a la tabla | docs | modelo-datos.md |
| 62 | 2026-11-22 | 9635ee6 | Describir cada tabla del modelo relacional con tipos, llaves, restricciones y qué pasa al borrar. Escribir el plan de migración de MongoDB a SQL Server con la tabla de equivalencias y los datos de prueba. Y escribir las consultas SQL sobre el modelo relacional con su resultado esperado. | docs | modelo-datos.md, consultas.sql |
| 63 | 2026-11-22 | 6d71600 | Diseño de las rutas GET del catálogo y del detalle de iniciativas sobre las tablas, Investigación sobre EF Core y enlazar los documentos del diseño de la base de datos en el README | docs, Global | rutas.md, investigacion-efcore.md, README.md |
| 64 | 2026-11-30 | fec3382 | Crear el script de la base de datos en SQL Server con las tablas, llaves, restricciones e índices del diseño relacional | servidor-net/basedatos | 01-crear-base.sql |
| 65 | 2026-11-30 | 65664fd | Agregar el script que carga todos los datos de prueba del avance 2 en SQL Server | servidor-net/basedatos | 02-datos-prueba.sql |
| 66 | 2026-12-01 | 912d8e9 | Crear la API en ASP.NET Core con CORS, manejo uniforme de errores, rutas inexistentes y ruta de salud | servidor-net, Global | Program.cs, InnovationHub.csproj, appsettings.json, ManejoDeErrores.cs, SaludController.cs, .gitignore |
| 67 | 2026-12-01 | b95ef97 | Agregar los modelos y el contexto de Entity Framework Core para las tablas de SQL Server, con la cadena de conexión en User Secrets | servidor-net | Modelos, InnovationHubContext.cs, Program.cs, Configuracion.cs, InnovationHub.csproj, appsettings.json |
| 68 | 2026-12-01 | 5f486c3 | Agregar las reglas de validación, la lectura del cuerpo JSON, la paginación, las fechas y los valores del contrato | servidor-net | Reglas.cs, CuerpoJson.cs, LectorDeJson.cs, Paginacion.cs, Fechas.cs, Valores.cs, ComunesDtos.cs, Program.cs |
| 69 | 2026-12-01 | 87933b4 | Implementar el registro, el inicio y el cierre de sesión con JWT y el catálogo de competencias | servidor-net | AutenticacionController.cs, CompetenciasController.cs, Autenticacion.cs, Tokens.cs, Representaciones.cs, AutenticacionServicio.cs, CompetenciaServicio.cs, Program.cs |
| 70 | 2026-12-01 | 984bfdb | Implementar la búsqueda de usuarios, la consulta y modificación del perfil y la desactivación de la propia cuenta | servidor-net | UsuariosController.cs, UsuarioServicio.cs, UsuariosValidacion.cs, UsuarioDtos.cs, Program.cs |
| 71 | 2026-12-01 | 3e36bab | Implementar el catálogo de iniciativas con búsqueda, filtros y paginación, el detalle según la visibilidad, el registro, la modificación y la eliminación o archivado | servidor-net | IniciativasController.cs, IniciativaServicio.cs, Visibilidad.cs, IniciativasValidacion.cs, IniciativaDtos.cs, Representaciones.cs, Program.cs |
| 72 | 2026-12-01 | 73b89c2 | Implementar la consulta del equipo con filtros, el retiro de miembros con historial y el cambio de rol de un integrante. E implementar las solicitudes de participación: registro, enviadas, recibidas, consulta, modificación, cancelación, aceptación y rechazo | servidor-net | EquipoController.cs, SolicitudesController.cs, EquipoServicio.cs, SolicitudServicio.cs, EquipoValidacion.cs, SolicitudesValidacion.cs, IniciativaDtos.cs, SolicitudDtos.cs, Representaciones.cs, Reglas.cs, Program.cs |
| 73 | 2026-12-01 | 5cdc856 | Implementar los proyectos: conversión de una iniciativa, listado con búsqueda y filtros, detalle, modificación y archivado. Además, se agrega la colección de Postman para la API de .NET, documentar las rutas de la entrega final y explicar cómo ejecutar la API en el README; el cliente apunta al puerto 5000 | servidor-net, pruebas, docs, cliente, Global | ProyectosController.cs, ProyectoServicio.cs, ProyectosValidacion.cs, ProyectoDtos.cs, Representaciones.cs, Program.cs, innovation-hub-net.postman_collection.json, rutas-entrega-final.md, consultas.sql, rutas.md, modelo-datos.md, .env.example, README.md |
| 74 | 2026-12-02 | 1f7c1d7 | Completar documento de respuestas, los dos CRUD escogidos y la autorización en el README, los DTO de salida como records y la carpeta sql en las referencias | docs, servidor-net, pruebas, Global | respuestas.md, README.md, IniciativaDtos.cs, ProyectoDtos.cs, Program.cs, InnovationHubContext.cs, consultas.sql, modelo-datos.md, rutas.md, innovation-hub-net.postman_collection.json |

<!-- FIN TABLA COMMITS -->
