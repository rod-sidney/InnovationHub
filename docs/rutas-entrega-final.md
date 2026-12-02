# Rutas de la entrega final

La sección 5.9 del contrato (`docs/api-contract.md`) reservó cinco rutas para la entrega final. El
contrato está congelado, así que sus reglas detalladas se documentan aquí. Las cinco están
implementadas en la API de .NET (`servidor-net/`) y se prueban con la carpeta
«9. Rutas de la entrega final» de `pruebas/innovation-hub-net.postman_collection.json`. El cliente de
React no las usa (no cambió).

Todas siguen las convenciones del contrato: identificadores como texto, errores con el formato
uniforme de la sección 1.6 y validación con los mismos mensajes que las demás rutas.

## `GET /api/projects` — Búsqueda y filtros

Acceso: Opcional. Sigue devolviendo solo los proyectos cuya iniciativa de origen el usuario puede ver
completa (sección 3). Además de `sort`, `page` y `size`, ahora aplica estos parámetros:

| Parámetro | Qué filtra |
|---|---|
| `q` | Texto en el nombre, el objetivo o la descripción (máximo 100 caracteres) |
| `status` | Un estado de proyecto de la sección 2. Sin `status`, los archivados no aparecen |
| `category` | La categoría de la iniciativa de origen |
| `skill` | Identificador de una competencia que requiere la iniciativa de origen |
| `technology` | Una tecnología del proyecto (máximo 40 caracteres) |
| `owner` | Identificador del propietario del proyecto |

Las búsquedas no distinguen mayúsculas ni tildes. Respuesta `200`: `Page<ProjectSummary>`.
Errores: `400 VALIDATION_ERROR`.

## `PUT /api/projects/{id}` — Modificar un proyecto

Acceso: Sesión; solo el propietario del proyecto. Es un reemplazo completo de los campos editables:
los mismos de `POST /api/projects` (sin `initiativeId`, porque la iniciativa de origen no cambia) y
el estado.

| Campo | Regla |
|---|---|
| `name`, `objective`, `description`, `technologies`, `startDate`, `estimatedEndDate`, `repositoryUrl` | Las mismas reglas de `POST /api/projects` |
| `status` | Obligatorio: `planning`, `in_progress`, `paused` o `finished` (`archived` solo con `DELETE`) |

Respuesta `200`: `Project`.

Errores, en este orden: `401 UNAUTHENTICATED`, `400 VALIDATION_ERROR`, `404 NOT_FOUND` («El proyecto
no existe.»), `403 FORBIDDEN` («Solo el propietario puede modificar este proyecto.»),
`409 PROJECT_ARCHIVED` («El proyecto está archivado y no se puede modificar.»).

## `DELETE /api/projects/{id}` — Archivar un proyecto

Acceso: Sesión; solo el propietario. El proyecto nunca se borra: `status` pasa a `archived`.

Respuesta `200`: `Project` (ya archivado).

Errores: `401 UNAUTHENTICATED`, `404 NOT_FOUND`, `403 FORBIDDEN` («Solo el propietario puede archivar
este proyecto.»), `409 ALREADY_ARCHIVED` («El proyecto ya está archivado.»).

## `PATCH /api/initiatives/{id}/members/{userId}` — Cambiar el rol de un integrante

Acceso: Sesión; solo el propietario de la iniciativa. Cuerpo: `{ "role": "..." }` (obligatorio,
máximo 60 caracteres). También sirve para cambiar el rol del propio propietario.

Respuesta `200`: `Member` (sección 4.8) con el rol nuevo.

Errores, en este orden: `401 UNAUTHENTICATED`, `400 VALIDATION_ERROR`, `404 NOT_FOUND` («La iniciativa
no existe.»), `403 FORBIDDEN` («Solo el propietario puede cambiar el rol de los integrantes.»),
`409 INITIATIVE_ARCHIVED` («La iniciativa está archivada y no admite cambios.»), `404 NOT_FOUND`
(«Esa persona no forma parte del equipo.»).

## `DELETE /api/users/{id}` — Desactivar la propia cuenta

Acceso: Sesión; solo la propia cuenta. La fila no se borra, así que se conserva el historial
(iniciativas, equipos, solicitudes y proyectos): `status` pasa a `inactive` y el token de la petición
queda revocado, como al cerrar sesión.

Respuesta `204` sin cuerpo.

Errores: `401 UNAUTHENTICATED`, `404 NOT_FOUND` («El usuario no existe.»), `403 FORBIDDEN` («Solo puedes
desactivar tu propia cuenta.»).

Después de desactivarla, cualquier otro token de esa cuenta responde `403 ACCOUNT_INACTIVE`, el inicio
de sesión también, y la cuenta deja de aparecer en `GET /api/users`.
