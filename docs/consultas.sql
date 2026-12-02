-- consultas.sql
-- Consultas sobre el modelo relacional de Innovation Hub (docs/modelo-datos.md).
-- Los resultados esperados usan los datos de prueba del «Plan de migración», paso 5.
--
-- Nota (entrega final): los datos del paso 5 son una muestra para entender cómo funcionan las
-- consultas. La base de la entrega final carga TODOS los datos del Avance 2 con
-- servidor-net/basedatos/02-datos-prueba.sql, y ahí cada Id sigue el orden de los _id
-- (650…001 -> 1, 650…007 -> 7...): los Id y los resultados de estos ejemplos no coinciden con esa carga.
--
-- Las consultas 1 a 4 solo leen datos.
-- Las 5 y 6 cambian datos: van dentro de una transacción que termina con ROLLBACK, así se ve el
-- cambio y al final se deshace, y los datos de prueba quedan igual para las consultas siguientes.
-- Las 7 a 10 son instrucciones que la base de datos rechaza a propósito.


-- Base de datos: InnovationHub
-- Cuando la base de datos exista, seleccionar su contexto con:
-- USE InnovationHub;
-- GO


-- 1. JOIN de una relación 1 a muchos: cada iniciativa con el nombre de su propietario.
--    Initiatives.OwnerId apunta a Users.Id: un usuario puede ser dueño de muchas iniciativas.
--    CONCAT_WS une nombre y apellidos con un espacio y se salta el segundo apellido si está vacío (NULL).
--    Resultado esperado (4 filas):
--      Id | Title                                              | Visibility | Propietario
--      1  | Red de huertas hidropónicas urbanas                | public     | Carla Montero Ruiz
--      2  | Plataforma de tutorías cruzadas entre pares        | public     | Lucía Méndez Araya
--      3  | Asistente de recordatorios para entregas de cursos | private    | Carla Montero Ruiz
--      4  | Sensores de calidad del aire en laboratorios       | restricted | Elena Campos Arias
SELECT   i.Id,
         i.Title,
         i.Visibility,
         CONCAT_WS(' ', u.FirstName, u.LastName, u.SecondLastName) AS Propietario
FROM     Initiatives AS i
         INNER JOIN
         Users AS u
         ON u.Id = i.OwnerId
ORDER BY i.Id;

-- 2. JOIN de una relación muchos a muchos: las competencias que requiere cada iniciativa.
--    El camino pasa por la tabla intermedia: Initiatives -> InitiativeSkills -> Skills.
--    Resultado esperado (11 filas):
--      Iniciativa                                         | Competencia
--      Red de huertas hidropónicas urbanas                | Internet de las Cosas (IoT)
--      Red de huertas hidropónicas urbanas                | Python
--      Plataforma de tutorías cruzadas entre pares        | JavaScript
--      Plataforma de tutorías cruzadas entre pares        | React
--      Plataforma de tutorías cruzadas entre pares        | SQL
--      Asistente de recordatorios para entregas de cursos | APIs REST
--      Asistente de recordatorios para entregas de cursos | JavaScript
--      Asistente de recordatorios para entregas de cursos | Node.js
--      Sensores de calidad del aire en laboratorios       | Electrónica
--      Sensores de calidad del aire en laboratorios       | Internet de las Cosas (IoT)
--      Sensores de calidad del aire en laboratorios       | Visualización de datos
SELECT   i.Title AS Iniciativa,
         s.Name AS Competencia
FROM     Initiatives AS i
         INNER JOIN
         InitiativeSkills AS ic
         ON ic.InitiativeId = i.Id
         INNER JOIN
         Skills AS s
         ON s.Id = ic.SkillId
ORDER BY i.Id, s.Name;

-- 3. Muchos a muchos con datos propios: el equipo actual de la iniciativa 2 con el rol de cada persona.
--    InitiativeMembers une Users con Initiatives y además guarda Role y JoinedAt.
--    RemovedAt IS NULL deja solo a quienes siguen en el equipo (los retirados tienen fecha de retiro).
--    Resultado esperado (4 filas):
--      Integrante           | Role          | JoinedAt
--      Lucía Méndez Araya   | Propietario   | 2026-08-31 15:00:00
--      Felipe Arce Navarro  | Frontend      | 2026-08-28 15:00:00
--      Daniela Vega Chaves  | Backend       | 2026-08-28 15:00:00
--      Andrés Castro Fallas | Base de datos | 2026-08-28 15:00:00
SELECT   CONCAT_WS(' ', u.FirstName, u.LastName, u.SecondLastName) AS Integrante,
         m.Role,
         m.JoinedAt
FROM     InitiativeMembers AS m
         INNER JOIN
         Users AS u
         ON u.Id = m.UserId
WHERE    m.InitiativeId = 2
         AND m.RemovedAt IS NULL
ORDER BY m.Id;

-- 4. Conteo con GROUP BY: cuántas solicitudes tiene cada iniciativa, también las que no tienen ninguna.
--    LEFT JOIN conserva las iniciativas sin solicitudes y COUNT(r.Id) no cuenta los NULL, así que dan 0.
--    Resultado esperado (4 filas):
--      Id | Title                                              | Solicitudes
--      1  | Red de huertas hidropónicas urbanas                | 2
--      4  | Sensores de calidad del aire en laboratorios       | 1
--      2  | Plataforma de tutorías cruzadas entre pares        | 0
--      3  | Asistente de recordatorios para entregas de cursos | 0
SELECT   i.Id,
         i.Title,
         COUNT(r.Id) AS Solicitudes
FROM     Initiatives AS i
         LEFT OUTER JOIN
         Requests AS r
         ON r.InitiativeId = i.Id
GROUP BY i.Id, i.Title
ORDER BY Solicitudes DESC, i.Id;

-- 5. UPDATE con WHERE: Carla, propietaria de la iniciativa 1, rechaza la solicitud 2 de Felipe.
--    El WHERE pide Status = 'pending' porque una solicitud ya resuelta no se vuelve a cambiar:
--    si la solicitud ya no estuviera pendiente, el UPDATE no cambiaría ninguna fila.
--    Resultado esperado: (1 fila afectada) y el SELECT muestra
--      Id | Status   | ResponseComment
--      2  | rejected | Por ahora el equipo ya cubre esa parte.
BEGIN TRANSACTION;

UPDATE Requests
SET    Status          = 'rejected',
       ResponseComment = N'Por ahora el equipo ya cubre esa parte.',
       DecidedAt       = SYSUTCDATETIME(),
       UpdatedAt       = SYSUTCDATETIME()
WHERE  Id = 2
       AND Status = 'pending';

SELECT Id,
       Status,
       ResponseComment
FROM   Requests
WHERE  Id = 2;

ROLLBACK; -- se deshace el cambio: la solicitud 2 vuelve a quedar pendiente

-- 6. DELETE con WHERE: Carla elimina su iniciativa privada 3.
--    Se puede borrar porque no tiene solicitudes, ni miembros además de ella, ni proyecto.
--    OwnerId = 1 en el WHERE: solo la propietaria la elimina.
--    ON DELETE CASCADE borra también sus filas hijas: 3 en InitiativeSkills, 3 en InitiativeTags y 1 en InitiativeMembers.
--    Resultado esperado: (1 fila afectada) y el SELECT muestra 0 | 0 | 0
BEGIN TRANSACTION;

DELETE Initiatives
WHERE  Id = 3
       AND OwnerId = 1;

SELECT (SELECT COUNT(*)
        FROM   InitiativeSkills
        WHERE  InitiativeId = 3) AS Competencias,
       (SELECT COUNT(*)
        FROM   InitiativeTags
        WHERE  InitiativeId = 3) AS Etiquetas,
       (SELECT COUNT(*)
        FROM   InitiativeMembers
        WHERE  InitiativeId = 3) AS Integrantes;

ROLLBACK; -- se deshace

-- 7. INSERT que la base rechaza por el índice único filtrado: Lucía intenta una segunda solicitud
--    pendiente en la iniciativa 1, donde ya tiene la solicitud 1 pendiente.
--    UX_Requests_Pendiente es único en (InitiativeId, RequesterId) solo para las filas con Status = 'pending'.
--    Resultado esperado: error 2601, fila duplicada en el índice único 'UX_Requests_Pendiente'.
INSERT  INTO Requests (
    InitiativeId,
    RequesterId,
    SkillId,
    Role,
    Availability
)
VALUES                (1, 3, 7, N'Programación de sensores', 'medium');

-- 8. INSERT que la base rechaza por UNIQUE: un correo que ya existe, escrito con mayúsculas.
--    La intercalación de la base (SQL_Latin1_General_CP1_CI_AS, "CI" = no distingue mayúsculas)
--    hace que CMONTERO@... y cmontero@... cuenten como el mismo correo.
--    Resultado esperado: error 2627, infracción de la restricción UNIQUE 'UQ_Users_Email'.
INSERT  INTO Users (
    FirstName,
    LastName,
    Email,
    PasswordHash,
    MemberType,
    Career
)
VALUES             (N'Carla', N'Copia', N'CMONTERO@ucenfotec.ac.cr', N'$2b$10$...', 'student', N'Desarrollo de Software');

-- 9. INSERT que la base rechaza por una llave foránea: la competencia 99 no existe en Skills.
--    Resultado esperado: error 547, conflicto con la restricción FOREIGN KEY 'FK_InitiativeSkills_Skills'.
INSERT  INTO InitiativeSkills (
    InitiativeId,
    SkillId
)
VALUES                        (1, 99);

-- 10. DELETE que la base rechaza: la iniciativa 1 tiene solicitudes y la llave FK_Requests_Initiatives
--     no tiene cascada, así que la base impide borrarla. Con información relacionada no se borra:
--     el servidor la archiva.
--     Resultado esperado: error 547, conflicto con la restricción REFERENCE 'FK_Requests_Initiatives'.
DELETE Initiatives
WHERE  Id = 1;