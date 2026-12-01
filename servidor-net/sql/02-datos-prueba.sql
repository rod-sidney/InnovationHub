-- 02-datos-prueba.sql
-- Carga los datos de prueba: los mismos del Avance 2 (servidor/datos-prueba), completos.
-- Antes borra todos los datos, así deja la base en un estado conocido (como npm run seed en Express).
-- Se puede ejecutar todas las veces que haga falta, por ejemplo antes de la defensa o de Postman.
--
-- Los Id se escriben a mano (IDENTITY_INSERT) en el orden de los _id de MongoDB:
--   usuarios     650…001 -> 1 ... 650…017 -> 17 y el administrador 650…100 -> 18
--   competencias 660…001 -> 1 ... 660…040 -> 40
--   iniciativas  670…001 -> 1 ... 670…012 -> 12
--   solicitudes  680…001 -> 1 ... 680…010 -> 10
--   proyectos    690…001 -> 1 y 690…002 -> 2
-- Todas las cuentas usan la contraseña Hub12345: aquí se guarda su hash de bcrypt, no la contraseña.

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

USE InnovationHub;
GO

SET NOCOUNT ON;


-- ── 1. Vaciar las tablas (en el orden contrario al de creación) ─────────────

DELETE FROM ProjectTechnologies;
DELETE FROM Projects;
DELETE FROM Requests;
DELETE FROM InitiativeMembers;
DELETE FROM InitiativeTags;
DELETE FROM InitiativeSkills;
DELETE FROM RevokedTokens;
DELETE FROM Initiatives;
DELETE FROM UserInterests;
DELETE FROM UserSkills;
DELETE FROM Skills;
DELETE FROM Users;
GO


-- ── 2. Competencias (40) ───────────────────────────────────────────────

SET IDENTITY_INSERT Skills ON;
INSERT INTO Skills (Id, Name, Category) VALUES
(1, N'JavaScript', N'Desarrollo de software'),
(2, N'React', N'Desarrollo de software'),
(3, N'Node.js', N'Desarrollo de software'),
(4, N'Express', N'Desarrollo de software'),
(5, N'APIs REST', N'Desarrollo de software'),
(6, N'HTML semántico', N'Desarrollo de software'),
(7, N'CSS', N'Desarrollo de software'),
(8, N'Accesibilidad Web', N'Desarrollo de software'),
(9, N'Python', N'Desarrollo de software'),
(10, N'Java', N'Desarrollo de software'),
(11, N'C#', N'Desarrollo de software'),
(12, N'Geolocalización', N'Desarrollo de software'),
(13, N'Leaflet', N'Desarrollo de software'),
(14, N'Bases de datos', N'Datos e inteligencia artificial'),
(15, N'SQL', N'Datos e inteligencia artificial'),
(16, N'MongoDB', N'Datos e inteligencia artificial'),
(17, N'Modelado de datos', N'Datos e inteligencia artificial'),
(18, N'Pandas', N'Datos e inteligencia artificial'),
(19, N'Estadística', N'Datos e inteligencia artificial'),
(20, N'Machine Learning', N'Datos e inteligencia artificial'),
(21, N'Visualización de datos', N'Datos e inteligencia artificial'),
(22, N'Power BI', N'Datos e inteligencia artificial'),
(23, N'UI/UX', N'Diseño'),
(24, N'Figma', N'Diseño'),
(25, N'Investigación de usuarios', N'Diseño'),
(26, N'Diseño gráfico', N'Diseño'),
(27, N'Internet de las Cosas (IoT)', N'Hardware e infraestructura'),
(28, N'Electrónica', N'Hardware e infraestructura'),
(29, N'Arduino', N'Hardware e infraestructura'),
(30, N'Linux', N'Hardware e infraestructura'),
(31, N'Gestión de proyectos', N'Gestión y comunicación'),
(32, N'Liderazgo', N'Gestión y comunicación'),
(33, N'Comunicación', N'Gestión y comunicación'),
(34, N'Gestión de comunidades', N'Gestión y comunicación'),
(35, N'Moderación de contenido', N'Gestión y comunicación'),
(36, N'Redacción de contenido', N'Gestión y comunicación'),
(37, N'Marketing digital', N'Negocios'),
(38, N'E-commerce', N'Negocios'),
(39, N'Ventas', N'Negocios'),
(40, N'Finanzas', N'Negocios');
SET IDENTITY_INSERT Skills OFF;
DBCC CHECKIDENT ('Skills', RESEED, 40) WITH NO_INFOMSGS;
GO


-- ── 3. Usuarios (18), sus competencias y sus intereses ─────────────────────

SET IDENTITY_INSERT Users ON;
INSERT INTO Users (Id, FirstName, LastName, SecondLastName, Email, PasswordHash, MemberType, Role, Career,
                   Description, Availability, Portfolio, Photo, Status, CreatedAt, UpdatedAt) VALUES
(1, N'Carla', N'Montero', N'Ruiz', N'cmontero@ucenfotec.ac.cr', N'$2b$10$7.nQo4KHP5kIuBAwqPkdG.lmuzlx5XnYCBGb9lK.CGZVoZdi7kxkK', N'student', N'user', N'Desarrollo de Software',
    N'Me gusta unir la programación con proyectos ambientales. Disfruto prototipar con sensores y construir interfaces sencillas.',
    N'medium', N'https://example.com/portafolio/cmontero', N'https://picsum.photos/id/64/150/150', N'active', '2026-08-01T12:00:00.000', '2026-08-01T12:00:00.000'),
(2, N'Valeria', N'Morales', N'Castro', N'vmorales@ucenfotec.ac.cr', N'$2b$10$09vHNxMJZzKu5Lciqsa6C.FRe/d.a.OBiS6/J3Yz9HqSLz4xiwX1a', N'student', N'user', N'Diseño y Desarrollo Web',
    N'Diseño experiencias móviles centradas en las personas que las usan.',
    N'high', NULL, NULL, N'active', '2026-08-02T12:00:00.000', '2026-08-02T12:00:00.000'),
(3, N'Andrés', N'Soto', N'Jiménez', N'asoto@ucenfotec.ac.cr', N'$2b$10$sFXCsRQyD5H2NhnJj9IGdOXS6DONpo8TKp2i.eu9A.hYYZiHh6i4q', N'student', N'user', N'Ingeniería del Software',
    N'Desarrollo frontend y me interesan los mapas interactivos.',
    N'medium', NULL, NULL, N'active', '2026-08-03T12:00:00.000', '2026-08-03T12:00:00.000'),
(4, N'Sofía', N'Vargas', N'Solano', N'svargas@ucenfotec.ac.cr', N'$2b$10$Ra29lBwHUsL8rke9i6urpOo58QonK9foViRrWYQTp2TPH.yQHf45u', N'student', N'user', N'Desarrollo de Software',
    N'Me interesa resolver problemas de organización con software.',
    N'medium', NULL, NULL, N'active', '2026-08-03T12:00:00.000', '2026-08-03T12:00:00.000'),
(5, N'Elena', N'Rojas', N'Mora', N'erojas@ucenfotec.ac.cr', N'$2b$10$Ej6JUxJznaBV7exsYQd6lO.DMuVmnMcBiap3O5UQTNt.lu65Hacx6', N'student', N'user', N'Ingeniería del Software',
    N'Me especializo en el modelado de bases de datos relacionales.',
    N'low', NULL, NULL, N'active', '2026-08-05T12:00:00.000', '2026-08-05T12:00:00.000'),
(6, N'Marcos', N'Salazar', N'Vega', N'msalazar@ucenfotec.ac.cr', N'$2b$10$dtpCjgTVj4ic2X3GemaNPOMtlgr66nfyttPpArDQ8GHObMz8kFQR.', N'student', N'user', N'Administración de Negocios',
    N'Busco acercar la tecnología a los emprendimientos locales.',
    N'high', NULL, NULL, N'active', '2026-08-06T12:00:00.000', '2026-08-06T12:00:00.000'),
(7, N'Elena', N'Campos', N'Arias', N'ecampos@ucenfotec.ac.cr', N'$2b$10$4tpS7hrJX4vqIGYn1xC60eKQkOTyJprqTnkd1nKTwywZeFXnWYLrq', N'teacher', N'user', N'Ciencia de Datos',
    N'Docente de estadística aplicada e investigación con datos abiertos.',
    N'medium', NULL, NULL, N'active', '2026-08-01T12:00:00.000', '2026-08-01T12:00:00.000'),
(8, N'Javier', N'Soto', N'Brenes', N'jsoto@ucenfotec.ac.cr', N'$2b$10$R1/nc40nUyDbgzDzp32nK.jRmqXXHhCJRlpYj1VWJ51JR93HQ/qIe', N'student', N'user', N'Ciencia de Datos',
    N'Me apasiona encontrar patrones en los datos.',
    N'medium', NULL, NULL, N'active', '2026-08-08T12:00:00.000', '2026-08-08T12:00:00.000'),
(9, N'María', N'Jiménez', N'Rojas', N'mjimenez@ucenfotec.ac.cr', N'$2b$10$1NAEI0KI6WoenSd7jRFPeO5868z1jcXr5dg6Qg8u6tvtQ.C6azCVW', N'student', N'user', N'Ingeniería del Software',
    N'Me interesa aplicar inteligencia artificial a problemas reales.',
    N'low', NULL, NULL, N'active', '2026-08-09T12:00:00.000', '2026-08-09T12:00:00.000'),
(10, N'Roberto', N'Brenes', N'Calvo', N'rbrenes@ucenfotec.ac.cr', N'$2b$10$jp6hXwi4BGch4bWYcMwWMOrA2Y1BJ3.6bWvt/WxzG9D.SM7b37Qb2', N'student', N'user', N'Ciencia de Datos',
    N'Visualización de datos y tableros de control.',
    N'medium', NULL, NULL, N'active', '2026-08-10T12:00:00.000', '2026-08-10T12:00:00.000'),
(11, N'Esteban', N'Quirós', N'Méndez', N'equiros@ucenfotec.ac.cr', N'$2b$10$YbDRQv60ahS07bAiLsJaOeyrqquKz3Q3A/jgZ0t5710LTaq1/pd16', N'teacher', N'user', N'Desarrollo Web',
    N'Docente de desarrollo web e impulsor de la accesibilidad digital.',
    N'medium', NULL, NULL, N'active', '2026-08-01T12:00:00.000', '2026-08-01T12:00:00.000'),
(12, N'Ana Luisa', N'Gómez', N'Pérez', N'agomez@ucenfotec.ac.cr', N'$2b$10$5Zcg30gxkXidoQOychJSoOswrL7QnO0rL4wjrz7Iqc6fs//BETB9K', N'student', N'user', N'Diseño de Experiencia de Usuario',
    N'Investigo cómo hacer interfaces usables para todas las personas.',
    N'high', NULL, NULL, N'active', '2026-08-11T12:00:00.000', '2026-08-11T12:00:00.000'),
(13, N'Lucía', N'Méndez', N'Araya', N'lmendez@ucenfotec.ac.cr', N'$2b$10$XgwWlCBJ6SjM5b1gBfSvB.HwDOCjdU7q3RyxirWzXGh5awTKTZ3Me', N'student', N'user', N'Desarrollo de Software',
    N'Fui tutora de programación y quiero que más estudiantes reciban apoyo.',
    N'medium', NULL, NULL, N'active', '2026-08-12T12:00:00.000', '2026-08-12T12:00:00.000'),
(14, N'Felipe', N'Arce', N'Navarro', N'farce@ucenfotec.ac.cr', N'$2b$10$CA.ECcOzTuTpWbMtKA0iUepanYbEhEloKveE7oB0vXrZsRsiKEE6W', N'student', N'user', N'Desarrollo de Software',
    N'Desarrollo frontend con React.',
    N'medium', NULL, NULL, N'active', '2026-08-12T12:00:00.000', '2026-08-12T12:00:00.000'),
(15, N'Daniela', N'Vega', N'Chaves', N'dvega@ucenfotec.ac.cr', N'$2b$10$.nv6BuP2e5C/AA3Y2nzbWexzljGGlTgGRMQR5GaCZXmpwpYXL2ytm', N'student', N'user', N'Ingeniería del Software',
    N'Me gusta construir APIs y servicios del lado del servidor.',
    N'low', NULL, NULL, N'active', '2026-08-13T12:00:00.000', '2026-08-13T12:00:00.000'),
(16, N'Andrés', N'Castro', N'Fallas', N'acastro@ucenfotec.ac.cr', N'$2b$10$j.3MXzL5dvC7yLLlFMv61e/iL4cgxtf.rEpuSNzIwjgmvSWPe5YYC', N'student', N'user', N'Tecnologías de Información',
    N'Administración de bases de datos y servidores.',
    N'medium', NULL, NULL, N'active', '2026-08-14T12:00:00.000', '2026-08-14T12:00:00.000'),
(17, N'Gerardo', N'Ruiz', N'Alfaro', N'gruiz@ucenfotec.ac.cr', N'$2b$10$2C2F13pvCxib4XSSocsuj.fYIA3vXPc65CFJ95PhUr0gFTxb6LZmS', N'staff', N'user', N'Tecnologías de Información',
    N'Coordino proyectos de infraestructura tecnológica en la universidad.',
    N'low', NULL, NULL, N'active', '2026-08-01T12:00:00.000', '2026-08-01T12:00:00.000'),
(18, N'Laura', N'Chacón', N'Rojas', N'admin.innovationhub@ucenfotec.ac.cr', N'$2b$10$bbUujtLk8bpBOZeR3tiXwO7qx56zqwYX6jPU3qdDCEsK9B.ethJ0.', N'staff', N'admin', N'Coordinación de Innovation Hub',
    N'Administro la información general de la plataforma y modero el contenido publicado.',
    N'high', NULL, NULL, N'active', '2026-08-01T12:00:00.000', '2026-08-01T12:00:00.000');
SET IDENTITY_INSERT Users OFF;
DBCC CHECKIDENT ('Users', RESEED, 18) WITH NO_INFOMSGS;
GO

INSERT INTO UserSkills (UserId, SkillId, Level) VALUES
(1, 27, N'advanced'),
(1, 9, N'intermediate'),
(1, 2, N'basic'),
(1, 3, N'advanced'),
(2, 23, N'advanced'),
(2, 24, N'intermediate'),
(2, 12, N'basic'),
(3, 1, N'advanced'),
(3, 13, N'intermediate'),
(3, 12, N'basic'),
(4, 3, N'advanced'),
(4, 14, N'intermediate'),
(4, 5, N'basic'),
(5, 15, N'advanced'),
(5, 14, N'intermediate'),
(5, 17, N'basic'),
(6, 37, N'advanced'),
(6, 38, N'intermediate'),
(6, 39, N'basic'),
(7, 20, N'advanced'),
(7, 19, N'intermediate'),
(7, 9, N'basic'),
(8, 9, N'advanced'),
(8, 18, N'intermediate'),
(8, 19, N'basic'),
(9, 20, N'advanced'),
(9, 9, N'intermediate'),
(10, 21, N'advanced'),
(10, 22, N'intermediate'),
(10, 15, N'basic'),
(11, 8, N'advanced'),
(11, 6, N'intermediate'),
(11, 7, N'basic'),
(12, 8, N'advanced'),
(12, 23, N'intermediate'),
(12, 25, N'basic'),
(13, 1, N'advanced'),
(13, 2, N'intermediate'),
(13, 15, N'basic'),
(14, 2, N'advanced'),
(14, 1, N'intermediate'),
(14, 7, N'basic'),
(15, 3, N'advanced'),
(15, 4, N'intermediate'),
(15, 16, N'basic'),
(16, 15, N'advanced'),
(16, 14, N'intermediate'),
(16, 30, N'basic'),
(17, 31, N'advanced'),
(17, 33, N'intermediate'),
(17, 32, N'basic'),
(18, 34, N'advanced'),
(18, 35, N'intermediate');

INSERT INTO UserInterests (UserId, Interest) VALUES
(1, N'Sostenibilidad'),
(1, N'Medio ambiente'),
(1, N'Automatización'),
(2, N'Vida estudiantil'),
(2, N'Mapas'),
(2, N'Diseño'),
(3, N'Mapas'),
(3, N'Movilidad'),
(4, N'Asociaciones estudiantiles'),
(4, N'Automatización'),
(5, N'Datos'),
(5, N'Gestión'),
(6, N'Emprendimiento'),
(6, N'Comercio local'),
(7, N'Sostenibilidad'),
(7, N'Datos abiertos'),
(8, N'Datos'),
(8, N'Medio ambiente'),
(9, N'Inteligencia artificial'),
(9, N'Sostenibilidad'),
(10, N'Datos'),
(10, N'Logística'),
(11, N'Inclusión'),
(11, N'Educación'),
(12, N'Inclusión'),
(12, N'Diseño'),
(13, N'Educación'),
(13, N'Mentoría'),
(14, N'Educación'),
(14, N'Videojuegos'),
(15, N'Educación'),
(15, N'Backend'),
(16, N'Infraestructura'),
(16, N'Educación'),
(17, N'Sostenibilidad'),
(17, N'Gestión del cambio'),
(18, N'Innovación'),
(18, N'Emprendimiento');
GO


-- ── 4. Iniciativas (12), sus competencias, etiquetas y equipos ──────────────

SET IDENTITY_INSERT Initiatives ON;
INSERT INTO Initiatives (Id, Title, Type, Category, Summary, Description, Problem, Beneficiaries, Visibility,
                         Status, OwnerId, MemberLimit, Image, CreatedAt, UpdatedAt) VALUES
(1, N'Mapa interactivo de espacios de estudio colaborativo', N'idea', N'technology',
    N'Aplicación de mapas que muestra en tiempo real la disponibilidad de aulas libres y cubículos de estudio en las diferentes sedes del campus.',
    N'Para muchos estudiantes, encontrar un lugar tranquilo para estudiar o reunirse en grupo puede ser un desafío diario, especialmente durante las semanas de exámenes. A menudo, los alumnos recorren varios edificios buscando un aula vacía o un cubículo disponible en la biblioteca, lo que resulta en una pérdida de tiempo valioso.

Esta idea propone el desarrollo de un mapa interactivo accesible desde cualquier dispositivo móvil o computadora. El sistema se integraría con los horarios oficiales de la universidad y, potencialmente, con sensores de movimiento o sistemas de reserva existentes para mostrar en tiempo real qué espacios están libres, ocupados o reservados por otros grupos.

El impacto esperado es mejorar sustancialmente la experiencia estudiantil, optimizar el uso de las instalaciones del campus y fomentar el trabajo colaborativo sin fricciones. Buscamos estudiantes apasionados por el diseño de interfaces limpias y el desarrollo de sistemas de geolocalización o mapas interactivos para hacer realidad esta herramienta.',
    N'Los estudiantes pierden tiempo recorriendo edificios para encontrar un aula o un cubículo libre, sobre todo en semanas de exámenes.',
    N'Estudiantes de todas las sedes del campus', N'public', N'team_building', 2, 4, N'https://picsum.photos/id/11/800/450', '2026-08-07T15:00:00.000', '2026-08-07T15:00:00.000'),
(2, N'Red de huertas hidropónicas urbanas', N'idea', N'sustainability',
    N'Sistema IoT de monitoreo automático de nutrientes y humedad para huertas sostenibles en espacios reducidos del campus.',
    N'La falta de espacios verdes y la creciente necesidad de promover la sostenibilidad en entornos urbanos han inspirado la creación de este proyecto. Se busca implementar una serie de huertas hidropónicas compactas que puedan ubicarse en balcones, azoteas o espacios reducidos dentro de las instalaciones universitarias, optimizando así el uso del suelo.

Para asegurar el éxito y la escalabilidad del cultivo, el proyecto integrará un sistema basado en el Internet de las Cosas (IoT). Mediante sensores conectados a placas programables, se monitorearán en tiempo real variables críticas como los niveles de nutrientes, el pH del agua y la humedad ambiente. Estos datos se enviarán a un servidor central donde podrán visualizarse y gestionarse a través de un panel de control.

Este esfuerzo no solo fomenta la conciencia ambiental, sino que sirve como un laboratorio vivo para que estudiantes de tecnología y ciencias apliquen sus conocimientos en un entorno real. El objetivo final es crear un modelo de agricultura urbana automatizada que sea replicable y pueda extenderse a la comunidad local.',
    N'El campus no cuenta con suficientes espacios verdes y no existe un modelo de cultivo urbano que se pueda medir y replicar.',
    N'Comunidad universitaria y vecinos del campus', N'public', N'published', 1, 4, N'https://picsum.photos/id/12/800/450', '2026-08-18T15:00:00.000', '2026-08-18T15:00:00.000'),
(3, N'Automatización de inventario para asociaciones', N'need', N'social_impact',
    N'Las asociaciones estudiantiles manejan sus préstamos de equipos en hojas de cálculo desordenadas; se requiere un sistema centralizado.',
    N'Actualmente, las distintas asociaciones estudiantiles manejan un inventario considerable de equipos, desde proyectores y herramientas pesadas hasta juegos de mesa y suministros para eventos. Sin embargo, la gestión de estos activos se realiza mediante hojas de cálculo individuales que suelen desactualizarse, borrarse accidentalmente o ser inaccesibles para los nuevos miembros de las juntas directivas al inicio de cada año.

Esta situación genera pérdida de equipos, compras duplicadas innecesarias por falta de visibilidad y retrasos burocráticos cuando otras asociaciones necesitan solicitar préstamos de material. La necesidad principal y más urgente es desarrollar un sistema centralizado, seguro y fácil de usar que permita a todas las asociaciones registrar sus equipos de forma estandarizada.

La solución ideal debe ser una aplicación web intuitiva, capaz de gestionar préstamos mediante el escaneo de códigos QR, enviar alertas automáticas de devolución y generar reportes de uso trimestrales. Necesitamos estudiantes con experiencia en el diseño de bases de datos relacionales y desarrollo de APIs en Node.js para estructurar el núcleo de esta plataforma que beneficiará a toda la comunidad estudiantil.',
    N'Los inventarios están en hojas de cálculo que se pierden o se desactualizan, lo que provoca pérdidas de equipo y compras duplicadas.',
    N'Asociaciones estudiantiles y sus juntas directivas', N'restricted', N'team_building', 4, 3, N'https://picsum.photos/id/13/800/450', '2026-08-20T15:00:00.000', '2026-08-20T15:00:00.000'),
(4, N'Asesoría digital para pequeñas empresas locales', N'need', N'business',
    N'Comerciantes de la zona aledaña carecen de presencialidad digital y e-commerce básico para ofertar sus productos artesanales.',
    N'Los comercios aledaños al campus universitario, muchos de ellos enfocados en la venta de productos artesanales y servicios de alimentación local, se han quedado rezagados en la transición hacia la economía digital. Esta brecha tecnológica limita severamente sus oportunidades de crecimiento y su capacidad de llegar a un público más allá del tráfico peatonal de la zona.

El proyecto propone la formación de un equipo de asesores voluntarios que trabajen mano a mano con estos pequeños empresarios. La labor consistirá en realizar un diagnóstico inicial de sus necesidades digitales, crear perfiles estructurados en plataformas de redes sociales, y montar tiendas de e-commerce básicas utilizando herramientas accesibles y de bajo costo que ellos mismos puedan administrar en el futuro.

Además de la implementación técnica, se brindarán talleres de capacitación sobre fundamentos de marketing digital y atención al cliente en línea. Esta iniciativa representa una excelente oportunidad de extensión universitaria, permitiendo a los estudiantes aplicar sus habilidades y generar un impacto económico directo y positivo en la comunidad vecina.',
    N'Los comercios vecinos no tienen presencia digital ni tienda en línea, por lo que dependen solo de quienes pasan frente al local.',
    N'Pequeños comercios y emprendimientos alrededor del campus', N'public', N'published', 6, 5, N'https://picsum.photos/id/14/800/450', '2026-08-22T15:00:00.000', '2026-08-22T15:00:00.000'),
(5, N'Analítica de datos para el reciclaje', N'challenge', N'sustainability',
    N'Optimizar las rutas de recolección de residuos sólidos en el campus mediante modelos predictivos basados en los pesos históricos.',
    N'La gestión actual de los residuos sólidos en la institución presenta ineficiencias significativas, ya que las rutas de recolección interna se realizan siguiendo un cronograma estático sin considerar el volumen real de desechos acumulados en cada punto. Esto genera viajes innecesarios a contenedores casi vacíos y, de manera opuesta, desbordamiento de basura en zonas de alta afluencia.

Este reto busca aprovechar la base de datos histórica de los pesajes de residuos, proveniente de los centros de acopio institucionales, para entrenar modelos predictivos utilizando técnicas de Machine Learning. El sistema deberá analizar patrones de generación de desechos correlacionados con el calendario académico, eventos especiales en el campus y condiciones climáticas, logrando pronosticar los picos de acumulación.

El entregable final será un algoritmo de optimización que genere rutas de recolección dinámicas y diarias, minimizando el tiempo de traslado y el esfuerzo del personal de mantenimiento. Este proyecto es una oportunidad ideal para que los estudiantes apasionados por la estadística aplicada y la ciencia de datos resuelvan un problema logístico real y contribuyan a un campus más limpio.',
    N'Las rutas de recolección siguen un horario fijo: hay viajes a contenedores casi vacíos y desbordes en las zonas con más afluencia.',
    N'Personal de mantenimiento y comunidad del campus', N'institutional', N'converted', 7, 8, N'https://picsum.photos/id/15/800/450', '2026-08-23T15:00:00.000', '2026-08-23T15:00:00.000'),
(6, N'Accesibilidad web institucional', N'challenge', N'technology',
    N'Auditar y rediseñar los portales de cursos para garantizar cumplimiento estricto de pautas WCAG 2.1 AA para estudiantes con discapacidad visual.',
    N'A pesar de los avances tecnológicos, los portales web utilizados por la institución para la matriculación y la gestión de cursos aún presentan importantes barreras de accesibilidad. Los estudiantes con discapacidad visual o con limitaciones motoras enfrentan dificultades constantes al utilizar estas plataformas debido a la falta de compatibilidad con lectores de pantalla y a una navegación por teclado altamente ineficiente.

El propósito de este reto es llevar a cabo una auditoría exhaustiva de la interfaz actual, identificando los puntos de fricción y las violaciones a los estándares internacionales de accesibilidad. Posteriormente, el equipo deberá proponer e implementar refactorizaciones directas en el código base, asegurando el uso adecuado de HTML semántico, atributos ARIA, y la configuración de contrastes de color óptimos.

Alcanzar el nivel de conformidad WCAG 2.1 AA no solo responde a un requerimiento ético y de derechos estudiantiles, sino que mejora la usabilidad general del sistema para todos los usuarios. Los participantes de este proyecto adquirirán una experiencia invaluable en la creación de interfaces inclusivas, una competencia altamente demandada y prioritaria en la industria del desarrollo de software.',
    N'Los portales de matrícula y de cursos no funcionan bien con lectores de pantalla ni con la navegación por teclado.',
    N'Estudiantes con discapacidad visual o motora y, en general, todas las personas que usan los portales', N'institutional', N'team_building', 11, 4, N'https://picsum.photos/id/16/800/450', '2026-08-28T15:00:00.000', '2026-08-28T15:00:00.000'),
(7, N'Plataforma de tutorías cruzadas entre pares', N'idea', N'education',
    N'Espacio virtual donde estudiantes avanzados ofrecen acompañamiento académico a compañeros de primeros ingresos en materias de programación.',
    N'La curva de aprendizaje en las materias introductorias de programación y tecnología suele ser muy pronunciada, ocasionando episodios de frustración y altas tasas de deserción durante los primeros ciclos universitarios. Aunque existen profesores y asistentes, a menudo la explicación recibida de un par, quien comparte un lenguaje más cercano a las vivencias del estudiante, resulta ser el recurso didáctico más empático y efectivo.

La propuesta consiste en construir una plataforma web que conecte proactivamente a estudiantes experimentados, dispuestos a compartir sus conocimientos, con aquellos que requieren apoyo académico puntual. El sistema permitirá agendar sesiones de tutoría virtuales o presenciales en tiempo real, filtrar mentores por áreas de dominio (como lógica de programación, bases de datos o desarrollo web) y contará con un sistema de calificación y retroalimentación bidireccional.

El desarrollo implicará la creación de una aplicación robusta utilizando React para el frontend y SQL para la gestión de usuarios, horarios y el almacenamiento del progreso. A largo plazo, se espera que esta plataforma logre institucionalizarse como el sistema oficial de acompañamiento estudiantil, fortaleciendo la retención y el tejido de apoyo mutuo dentro de la comunidad.',
    N'Muchos estudiantes de primer ingreso abandonan los cursos de programación por falta de un acompañamiento cercano.',
    N'Estudiantes de primeros cuatrimestres y tutores voluntarios', N'public', N'converted', 13, 5, N'https://picsum.photos/id/17/800/450', '2026-08-31T15:00:00.000', '2026-08-31T15:00:00.000'),
(8, N'Campaña de reducción de huella de carbono digital', N'need', N'sustainability',
    N'Los servidores institucionales almacenan gigabytes de archivos obsoletos; se precisa una estrategia de concientización y limpieza de datos.',
    N'Con frecuencia, la sostenibilidad ambiental se asocia únicamente con el mundo físico, ignorando por completo el grave impacto ecológico que conlleva mantener la infraestructura tecnológica de la universidad. Los servidores institucionales, los sistemas de correo electrónico y las plataformas en la nube consumen enormes cantidades de energía eléctrica ininterrumpida para mantener en línea gigabytes de información duplicada, versiones antiguas de documentos y correos totalmente irrelevantes.

Esta necesidad puntual requiere la estructuración de una campaña integral de concientización dirigida a estudiantes, cuerpo docente y personal administrativo. Se deberán redactar y distribuir guías de buenas prácticas para la depuración de archivos digitales, y organizar jornadas institucionales de ''limpieza de datos'', estableciendo metas medibles y transparentes en cuanto al espacio de almacenamiento liberado.

A diferencia de otras iniciativas, este proyecto no demanda desarrollo de software, sino fuertes habilidades de gestión de proyectos, diseño de material comunicativo y un alto nivel de liderazgo. El éxito de esta campaña sentará un precedente sobre la responsabilidad digital y podría integrarse como una política anual permanente para reducir la huella de carbono institucional.',
    N'Los servidores guardan gigabytes de archivos duplicados u obsoletos que consumen energía sin necesidad.',
    N'Comunidad universitaria y el área de Tecnologías de Información', N'institutional', N'published', 17, 3, N'https://picsum.photos/id/18/800/450', '2026-09-05T15:00:00.000', '2026-09-05T15:00:00.000'),
(9, N'Asistente de recordatorios para entregas de cursos', N'idea', N'education',
    N'Bot que envía recordatorios de tareas y exámenes a partir del calendario de cada curso matriculado.',
    N'Durante el cuatrimestre, las fechas de entrega están repartidas entre el campus virtual, los programas de curso y los mensajes de cada docente. Es común que un estudiante con varias materias olvide una tarea o se entere tarde de un cambio de fecha.

La idea es construir un asistente que reúna esas fechas en un solo lugar y envíe recordatorios por correo con algunos días de anticipación. Cada estudiante podría elegir qué cursos seguir y con cuánta antelación recibir los avisos.

Por ahora la iniciativa es privada mientras se define el alcance con el equipo inicial. Se necesitan personas con experiencia en JavaScript, Node.js y consumo de APIs de calendario.',
    N'Las fechas de entrega están dispersas entre varias plataformas y quienes llevan muchas materias las olvidan o se enteran tarde de los cambios.',
    N'Estudiantes con cargas académicas altas', N'private', N'published', 1, 3, N'https://picsum.photos/id/19/800/450', '2026-09-10T15:00:00.000', '2026-09-10T15:00:00.000'),
(10, N'Sensores de calidad del aire en laboratorios', N'challenge', N'health',
    N'Medir CO2, temperatura y humedad en los laboratorios para decidir cuándo ventilar y reducir el consumo del aire acondicionado.',
    N'Los laboratorios de cómputo pasan muchas horas con grupos llenos y puertas cerradas. Hoy la ventilación y el aire acondicionado funcionan con un horario fijo, sin saber si la calidad del aire realmente lo requiere.

El reto consiste en instalar un conjunto pequeño de sensores de CO2, temperatura y humedad, enviar las lecturas a un servidor y mostrarlas en un tablero sencillo. Con esos datos, el personal de mantenimiento podría ventilar cuando haga falta y apagar equipos cuando no.

La ubicación de los sensores y el plan de instalación se mantienen restringidos al equipo por la seguridad de los laboratorios.',
    N'La ventilación de los laboratorios se maneja por horario fijo y no existen datos para saber cuándo empeora la calidad del aire.',
    N'Estudiantes, docentes y personal de mantenimiento que usan los laboratorios', N'restricted', N'team_building', 7, 4, N'https://picsum.photos/id/20/800/450', '2026-09-12T15:00:00.000', '2026-09-12T15:00:00.000'),
(11, N'Festival de cortometrajes universitarios', N'idea', N'culture',
    N'Festival anual donde estudiantes de todas las carreras presentan cortometrajes sobre la vida universitaria.',
    N'Muchos estudiantes producen videos en sus cursos o por pasatiempo, pero ese trabajo casi nunca sale del aula. Esta idea propone organizar un festival anual de cortometrajes con una convocatoria abierta, un jurado de docentes y una muestra final en el auditorio.

El equipo se encargaría de definir las bases del concurso, diseñar la identidad gráfica, coordinar la difusión en redes y preparar la logística del evento. Buscamos personas con interés en comunicación, diseño gráfico y gestión de eventos.',
    N'Los estudiantes con intereses audiovisuales no tienen un espacio para mostrar su trabajo ni para formar equipos con otras carreras.',
    N'Estudiantes interesados en la producción audiovisual', N'public', N'published', 12, 6, N'https://picsum.photos/id/21/800/450', '2026-10-05T15:00:00.000', '2026-10-05T15:00:00.000'),
(12, N'Pausas activas guiadas para el personal administrativo', N'need', N'health',
    N'Programa de pausas activas de cinco minutos con recordatorios y rutinas guiadas para quienes trabajan muchas horas sentados.',
    N'El personal administrativo pasa la mayor parte de la jornada frente a la computadora y reporta molestias de espalda y cansancio visual. Se necesita un programa sencillo de pausas activas que no interrumpa el trabajo.

La propuesta incluye una página con rutinas cortas, recordatorios durante el día y una pequeña campaña de comunicación interna. Buscamos apoyo en comunicación, gestión de comunidades y desarrollo web.',
    N'El personal administrativo no realiza pausas durante la jornada y presenta molestias físicas por la postura.',
    N'Personal administrativo de la universidad', N'institutional', N'published', 17, 4, N'https://picsum.photos/id/22/800/450', '2026-10-12T15:00:00.000', '2026-10-12T15:00:00.000');
SET IDENTITY_INSERT Initiatives OFF;
DBCC CHECKIDENT ('Initiatives', RESEED, 12) WITH NO_INFOMSGS;
GO

INSERT INTO InitiativeSkills (InitiativeId, SkillId) VALUES
(1, 12),
(1, 23),
(2, 27),
(2, 9),
(3, 14),
(3, 3),
(4, 37),
(4, 38),
(5, 20),
(5, 19),
(6, 8),
(6, 6),
(7, 1),
(7, 2),
(7, 15),
(8, 31),
(8, 33),
(9, 1),
(9, 3),
(9, 5),
(10, 27),
(10, 28),
(10, 21),
(11, 26),
(11, 33),
(11, 31),
(12, 33),
(12, 34),
(12, 1);

INSERT INTO InitiativeTags (InitiativeId, Tag) VALUES
(1, N'Mapas'),
(1, N'Campus'),
(1, N'Móvil'),
(2, N'IoT'),
(2, N'Sostenibilidad'),
(2, N'Agricultura urbana'),
(3, N'Inventario'),
(3, N'Códigos QR'),
(3, N'APIs'),
(4, N'E-commerce'),
(4, N'Marketing'),
(4, N'Extensión universitaria'),
(5, N'Datos'),
(5, N'Reciclaje'),
(5, N'Optimización'),
(6, N'WCAG'),
(6, N'Accesibilidad'),
(6, N'Frontend'),
(7, N'Tutorías'),
(7, N'React'),
(7, N'Retención estudiantil'),
(8, N'Huella de carbono'),
(8, N'Concientización'),
(8, N'Datos'),
(9, N'Bot'),
(9, N'Productividad'),
(9, N'Calendario'),
(10, N'Sensores'),
(10, N'Calidad del aire'),
(10, N'IoT'),
(11, N'Cine'),
(11, N'Cultura'),
(11, N'Eventos'),
(12, N'Salud'),
(12, N'Bienestar'),
(12, N'Personal');

-- El equipo: una fila por integrante (RemovedAt vacío = sigue en el equipo)
SET IDENTITY_INSERT InitiativeMembers ON;
INSERT INTO InitiativeMembers (Id, InitiativeId, UserId, Role, JoinedAt, RemovedAt, RemovalReason) VALUES
(1, 1, 2, N'Propietario', '2026-08-07T15:00:00.000', NULL, NULL),
(2, 1, 3, N'Desarrollo de mapas', '2026-08-10T15:00:00.000', NULL, NULL),
(3, 2, 1, N'Propietario', '2026-08-18T15:00:00.000', NULL, NULL),
(4, 3, 4, N'Propietario', '2026-08-20T15:00:00.000', NULL, NULL),
(5, 3, 5, N'Bases de datos', '2026-08-23T15:00:00.000', NULL, NULL),
(6, 4, 6, N'Propietario', '2026-08-22T15:00:00.000', NULL, NULL),
(7, 5, 7, N'Propietario', '2026-08-23T15:00:00.000', NULL, NULL),
(8, 5, 8, N'Análisis de datos', '2026-08-26T15:00:00.000', NULL, NULL),
(9, 5, 9, N'Modelos predictivos', '2026-08-27T15:00:00.000', NULL, NULL),
(10, 5, 10, N'Visualización de datos', '2026-08-28T15:00:00.000', NULL, NULL),
(11, 6, 11, N'Propietario', '2026-08-28T15:00:00.000', NULL, NULL),
(12, 6, 12, N'Auditoría de accesibilidad', '2026-08-28T15:00:00.000', NULL, NULL),
(13, 7, 13, N'Propietario', '2026-08-31T15:00:00.000', NULL, NULL),
(14, 7, 14, N'Frontend', '2026-08-28T15:00:00.000', NULL, NULL),
(15, 7, 15, N'Backend', '2026-08-28T15:00:00.000', NULL, NULL),
(16, 7, 16, N'Base de datos', '2026-08-28T15:00:00.000', NULL, NULL),
(17, 8, 17, N'Propietario', '2026-09-05T15:00:00.000', NULL, NULL),
(18, 9, 1, N'Propietario', '2026-09-10T15:00:00.000', NULL, NULL),
(19, 10, 7, N'Propietario', '2026-09-12T15:00:00.000', NULL, NULL),
(20, 10, 1, N'Sensores IoT', '2026-09-15T15:00:00.000', NULL, NULL),
(21, 11, 12, N'Propietario', '2026-10-05T15:00:00.000', NULL, NULL),
(22, 12, 17, N'Propietario', '2026-10-12T15:00:00.000', NULL, NULL);
SET IDENTITY_INSERT InitiativeMembers OFF;
DBCC CHECKIDENT ('InitiativeMembers', RESEED, 22) WITH NO_INFOMSGS;
GO


-- ── 5. Solicitudes de participación (10) ─────────────────────────────────

SET IDENTITY_INSERT Requests ON;
INSERT INTO Requests (Id, InitiativeId, RequesterId, SkillId, Role, Availability, Message, Status,
                      ResponseComment, DecidedAt, CreatedAt, UpdatedAt) VALUES
(1, 1, 4, 23, N'Diseño de la interfaz', N'medium',
    N'Me gustaría aportar en el diseño de las pantallas del mapa y en las pruebas con estudiantes.',
    N'pending', NULL, NULL, '2026-10-20T14:00:00.000', '2026-10-20T16:00:00.000'),
(2, 1, 3, 12, N'Desarrollo de mapas', N'high',
    N'He trabajado con Leaflet y me interesa mucho el proyecto.',
    N'accepted', N'¡Bienvenido al equipo!', '2026-08-10T16:00:00.000', '2026-08-08T14:00:00.000', '2026-08-10T16:00:00.000'),
(3, 2, 13, 9, N'Programación de sensores', N'medium',
    N'Tengo experiencia con Python y Raspberry Pi; puedo ayudar con la lectura de los sensores.',
    N'pending', NULL, NULL, '2026-10-22T14:00:00.000', '2026-10-22T16:00:00.000'),
(4, 2, 14, 27, N'Montaje de prototipos', N'low',
    N'Puedo apoyar con el armado de los primeros prototipos.',
    N'pending', NULL, NULL, '2026-10-24T14:00:00.000', '2026-10-24T16:00:00.000'),
(5, 2, 6, 27, N'Difusión del proyecto', N'low',
    N'Me interesa apoyar con la difusión en la comunidad.',
    N'rejected', N'Gracias por tu interés. Por ahora buscamos perfiles técnicos para el prototipo.', '2026-10-15T16:00:00.000', '2026-10-12T14:00:00.000', '2026-10-15T16:00:00.000'),
(6, 3, 1, 3, N'Desarrollo del backend', N'medium',
    N'Puedo desarrollar la API del inventario con Node.js.',
    N'pending', NULL, NULL, '2026-10-21T14:00:00.000', '2026-10-21T16:00:00.000'),
(7, 4, 1, 38, N'Tienda en línea', N'low',
    N'Me gustaría ayudar a montar las tiendas en línea.',
    N'cancelled', NULL, NULL, '2026-09-30T14:00:00.000', '2026-10-02T16:00:00.000'),
(8, 3, 5, 14, N'Bases de datos', N'medium',
    N'Puedo diseñar la base de datos del inventario.',
    N'accepted', N'Justo lo que necesitábamos.', '2026-09-05T16:00:00.000', '2026-09-01T14:00:00.000', '2026-09-05T16:00:00.000'),
(9, 10, 1, 27, N'Sensores IoT', N'medium',
    N'Tengo experiencia con sensores ambientales.',
    N'accepted', N'¡Bienvenida!', '2026-09-20T16:00:00.000', '2026-09-18T14:00:00.000', '2026-09-20T16:00:00.000'),
(10, 5, 8, 19, N'Análisis de datos', N'high',
    N'Me interesa aplicar estadística al problema del reciclaje.',
    N'accepted', N'¡Bienvenido!', '2026-09-10T16:00:00.000', '2026-09-08T14:00:00.000', '2026-09-10T16:00:00.000');
SET IDENTITY_INSERT Requests OFF;
DBCC CHECKIDENT ('Requests', RESEED, 10) WITH NO_INFOMSGS;
GO


-- ── 6. Proyectos (2) y sus tecnologías ─────────────────────────────────────

SET IDENTITY_INSERT Projects ON;
INSERT INTO Projects (Id, InitiativeId, OwnerId, Name, Objective, Description, StartDate, EstimatedEndDate,
                      Status, RepositoryOwner, RepositoryName, CreatedAt, UpdatedAt) VALUES
(1, 7, 13, N'TutorHub',
    N'Conectar a estudiantes que necesitan apoyo con compañeros que dominan el tema.',
    N'Plataforma web donde los estudiantes publican los temas en los que necesitan ayuda y otros estudiantes ofrecen sesiones de tutoría. Incluye un calendario de sesiones y una valoración al final de cada tutoría.',
    '2026-10-05', '2027-02-26', N'in_progress', N'expressjs', N'express', '2026-10-05T17:00:00.000', '2026-10-05T17:00:00.000'),
(2, 5, 7, N'EcoDatos',
    N'Predecir los volúmenes de reciclaje del campus para planificar la recolección.',
    N'Proyecto de analítica que reúne los registros de reciclaje de cada edificio, los limpia y genera un tablero con predicciones semanales para el equipo de mantenimiento.',
    '2026-10-12', NULL, N'planning', N'innovation-hub-cenfotec', N'ecodatos', '2026-10-12T17:00:00.000', '2026-10-12T17:00:00.000');
SET IDENTITY_INSERT Projects OFF;
DBCC CHECKIDENT ('Projects', RESEED, 2) WITH NO_INFOMSGS;
GO

INSERT INTO ProjectTechnologies (ProjectId, Technology) VALUES
(1, N'React'),
(1, N'Node.js'),
(1, N'Express'),
(1, N'MongoDB'),
(2, N'Python'),
(2, N'Pandas'),
(2, N'Power BI');
GO


-- ── 7. Resumen ───────────────────────────────────────────────────────────────

-- PRINT no acepta subconsultas: el texto se arma primero en una variable
DECLARE @resumen NVARCHAR(200) = CONCAT('Datos cargados: ',
    (SELECT COUNT(*) FROM Skills), ' competencias, ',
    (SELECT COUNT(*) FROM Users), ' usuarios, ',
    (SELECT COUNT(*) FROM Initiatives), ' iniciativas, ',
    (SELECT COUNT(*) FROM Requests), ' solicitudes y ',
    (SELECT COUNT(*) FROM Projects), ' proyectos.');
PRINT @resumen;
PRINT 'Todas las cuentas de prueba usan la contraseña Hub12345.';
GO
