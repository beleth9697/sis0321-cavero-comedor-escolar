# Comedor escolar: raciones disponibles (P-13)

**Asignatura:** SIS-0321 Sistemas de Información II  
**Estudiante:** Andrés Israel Cavero Aruquipa  
**Docente:** Msc. Lic. Andrés Grover Albino Chambi  
**Avance 1:** 14 de diciembre de 2026

## 1. Problema, pregunta base y visión

El comedor escolar organiza la producción por servicios. Cada servicio tiene una reserva mínima, es decir, una cantidad de raciones que debe quedar disponible para cubrir la demanda prevista. Cuando las entregas consumen más de lo que se produjo, el saldo baja y el servicio puede quedar por debajo de esa reserva. El responsable necesita detectar esa situación a tiempo para decidir en qué servicio conviene producir más.

La pregunta que guía el proyecto es la del enunciado P-13: «¿Qué servicios necesitan HOY producir más raciones?». Para responderla no basta con registrar datos. Hace falta un indicador que se pueda calcular, explicar y repetir. El proyecto usa como indicador el saldo disponible: la suma de las raciones producidas menos la suma de las raciones entregadas. Ese saldo se compara con la reserva mínima de cada servicio. Si es menor, hay una alerta; la diferencia se reporta como brecha.

El sistema sigue el patrón Saldo–Umbral–Alerta (SUA) trabajado en la asignatura. El servicio es el maestro; la producción y la entrega son los eventos; la reserva mínima es el umbral; la alerta es estricta, de modo que la igualdad no genera aviso; y la brecha mide cuánto falta para alcanzar la reserva. El Avance 1 implementa las cuatro primeras historias: registrar un servicio, registrar producción, registrar una entrega con rechazo y consultar el saldo derivado. Las historias H5 a H8, que completan el umbral configurable, la consulta de alertas, el panel ordenado y el resumen, se reservan para el Sprint 2.

La visión del producto es que el responsable del comedor pueda abrir una sola pantalla y saber qué servicios están por debajo de su reserva mínima, sin hojas de cálculo paralelas ni cálculos manuales. En este avance se construye la base verificable de esa decisión: un modelo relacional, un saldo calculado desde los eventos, una regla de rechazo que impide entregar más de lo disponible y una pantalla que muestra el estado de cada servicio.

### 1.1 Alcance del Avance 1

El avance cubre H1 a H4 y deja preparada la estructura para H5 a H8. Para comprobar el comportamiento se usan tres servicios ficticios con fechas fijas: `s1` queda en alerta (6 disponibles frente a una reserva de 10), `s2` queda exactamente en el umbral (10 disponibles, sin alerta) y `s3` no tiene umbral (25 disponibles, sin alerta). Los tres casos se calculan a mano en la sección 7 y se verifican con SQL.

Como requisito adicional, el sistema incorpora la gestión de usuarios con dos roles: el administrador administra las cuentas y el encargado opera el comedor. Esta funcionalidad no altera las reglas RN-01 a RN-05 ni el cálculo del saldo.

### 1.2 Tecnologías utilizadas

La solución se implementó con .NET 10 y ASP.NET Core minimal APIs. La base de datos es PostgreSQL 18. El acceso en tiempo de ejecución se resuelve con Npgsql 10.0.4 y Dapper 2.1.100, con SQL explícito, mientras que el esquema, las vistas y los datos de referencia se versionan con migraciones de Entity Framework Core 10.0.16 (proveedor Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4) en el proyecto `Comedor.Migrations`. La pantalla es un archivo HTML con CSS y JavaScript que la propia API sirve desde `wwwroot`; no hay un proyecto de frontend separado ni un paso de compilación adicional. La autenticación usa la cookie de ASP.NET Core y el hash PBKDF2 del propio framework, sin paquetes externos. La entrega incluye un `Dockerfile` multi-etapa y un `compose.yaml` que levantan la API y PostgreSQL con un solo comando.

La solución sigue una arquitectura por capas: `Comedor.Domain` contiene las entidades y las excepciones; `Comedor.Application` los casos de uso y los contratos; `Comedor.Infrastructure` las implementaciones con PostgreSQL; `Comedor.Migrations` el contexto de EF Core y las migraciones; y `Comedor.Api` la exposición HTTP y la pantalla. Las dependencias apuntan hacia el dominio, de modo que las reglas no dependen de la base de datos ni del framework web.

## 2. Datos generales del proyecto

| Campo | Valor |
|---|---|
| Nombre del proyecto | Comedor escolar: raciones disponibles |
| Código de asignatura | SIS-0321 Sistemas de Información II |
| Tipo | Proyecto individual con Scrum personal (ABP) |
| Caso de negocio | P-13, asignado a Andrés Israel Cavero Aruquipa |
| Estudiante | Andrés Israel Cavero Aruquipa |
| Docente | Msc. Lic. Andrés Grover Albino Chambi |
| Solución | `Comedor.sln` con cinco proyectos |
| Arquitectura | Clean Architecture: Domain, Application, Infrastructure, Migrations y Api |
| Servidor | .NET 10 / ASP.NET Core minimal APIs |
| Base de datos | PostgreSQL 18; puerto 5434 en Docker y 5433 en la instalación local |
| Acceso a datos | Npgsql 10.0.4 y Dapper 2.1.100, con SQL explícito |
| Migraciones | Entity Framework Core 10.0.16 y Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4 (`dotnet-ef` 10.0.16) |
| Interfaz | HTML, CSS y JavaScript estáticos en `wwwroot`, servidos por la API |
| Contenedores | Docker Compose con API .NET 10 y PostgreSQL 18 (sección 6.3) |
| Documentación | Este README, `docs/models-uml/`, `docs/uml/`, `docs/scrum/` y `database/` (scripts de referencia) |
| Repositorio | <https://github.com/beleth9697/sis0321-cavero-comedor-escolar> |
| Licencia | MIT (ver sección 12) |

## 3. Objetivo general

El objetivo general es que el responsable del comedor pueda identificar qué servicios necesitan producir más raciones a partir de un saldo derivado de la producción y de las entregas. La respuesta debe apoyarse en un modelo relacional reproducible, en una regla de rechazo que impida entregar más de lo disponible y en un cálculo que se pueda explicar con lápiz y papel.

## 4. Objetivos específicos

1. Modelar el maestro `servicio` y los eventos `produccion` y `entrega` con restricciones de integridad, unicidad y cantidades positivas.
2. Implementar el flujo H1 a H4 completo: base de datos, lógica de aplicación, API y pantalla.
3. Calcular el saldo con la vista `v_saldo_servicio`, sin una columna `saldo` en las tablas.
4. Rechazar las entregas que superen lo disponible con HTTP 409 y `application/problem+json`, sin modificar el saldo, y aceptar la entrega igual al saldo.
5. Proteger la entrega con una transacción y `SELECT ... FOR UPDATE` para evitar saldos negativos ante solicitudes concurrentes.
6. Reproducir los tres casos del conjunto de datos de referencia: alerta, igualdad y umbral nulo.
7. Documentar el modelo con nueve diagramas UML, fuentes PlantUML y exportaciones PNG.
8. Aplicar Scrum personal con Product Backlog, Sprint Backlog, Definition of Done, burndown, bitácora y acta de revisión cruzada.
9. Separar las responsabilidades con dos roles: administrador para el CRUD de usuarios y encargado para la operación del comedor.
10. Empaquetar la API y PostgreSQL en Docker Compose, con migración automática del esquema al arrancar la API y un volumen persistente para los datos.
11. Versionar el esquema, las vistas y los datos de referencia con migraciones de EF Core, conservando los scripts SQL de `database/` como documentación de referencia.

## 5. Desarrollo de la solución

### 5.1 Estructura del repositorio

```text
sis0321-cavero-comedor-escolar/
├── Comedor.sln
├── README.md
├── LICENSE
├── .env.example
├── .gitignore
├── .dockerignore
├── Dockerfile
├── compose.yaml
├── dotnet-tools.json          # manifiesto local de dotnet-ef 10.0.16
├── database/                  # scripts SQL conservados como referencia
│   ├── 00_reset.sql
│   ├── 01_schema.sql
│   ├── 02_seed.sql
│   └── 03_vistas.sql
├── docs/
│   ├── models-uml/            # fuentes .puml (01 a 09)
│   ├── uml/                   # exportaciones .png (01 a 09)
│   └── scrum/
│       ├── product-backlog.md
│       ├── dod.md
│       ├── bitacora.md
│       ├── tablero-trello.md
│       ├── revisiones/acta-11-12.md
│       └── sprint-1/
│           ├── planificacion.md
│           ├── burndown.md
│           └── retrospectiva.md
└── src/
    ├── Comedor.Domain/
    ├── Comedor.Application/
    ├── Comedor.Infrastructure/
    ├── Comedor.Migrations/
    │   ├── Persistence/        # DbContext, configuraciones y factory de diseño
    │   ├── Migrations/         # tres migraciones versionadas
    │   └── MigradorBaseDatos.cs
    └── Comedor.Api/
        └── wwwroot/            # login, administración y pantalla del encargado
```

### 5.2 Comedor.Domain

Contiene las entidades `Servicio`, `Produccion`, `Entrega` y `Usuario`, la clase de constantes `Roles` y las excepciones de dominio `ValidacionException`, `NoEncontradoException`, `ConflictoException`, `NoAutorizadoException` y `SaldoInsuficienteException`. Esta última conserva `Disponibles` y `Solicitadas` para que la API pueda devolver ambos valores en el error. `Roles` fija los valores `administrador` y `encargado`, que se usan tanto en la base de datos como en las políticas de autorización. El dominio no conoce ASP.NET Core ni PostgreSQL, y esa separación permite probar las reglas sin levantar la API.

### 5.3 Comedor.Application

Aquí viven los casos de uso y los contratos. `ServicioService` valida el nombre (obligatorio, de hasta 80 caracteres) y la reserva mínima (mayor o igual a cero, o `NULL`). `ProduccionService` valida el evento y comprueba que el servicio exista. `EntregaService` valida el evento, abre la unidad de trabajo y aplica la regla de rechazo. `SaldoService` lista o consulta el saldo derivado. `EventoValidator` concentra la validación de la fecha y de las raciones. `UsuarioService` valida el nombre de usuario, el nombre completo, el rol y la contraseña; autentica contra el hash y aplica la invariante de que siempre exista al menos un administrador activo.

Las interfaces `IServicioRepository`, `IProduccionRepository`, `ISaldoQuery`, `IEntregaUnitOfWork`, `IUsuarioRepository` e `IPasswordHasher` separan la aplicación de la persistencia y del algoritmo de hash. Los DTO `ServicioRequest`, `EventoRequest`, `ServicioSaldoResponse`, `CreadoResponse`, `LoginRequest`, `SesionResponse`, `CrearUsuarioRequest`, `ActualizarUsuarioRequest` y `UsuarioResponse` definen el contrato de entrada y salida.

La decisión de rechazo se tomó en la capa de aplicación y no en la base de datos:

```csharp
// EntregaService.RegistrarAsync
if (request.Raciones > disponibles)
    throw new SaldoInsuficienteException(disponibles, request.Raciones);
```

Un `CHECK` de tabla no puede expresar esta regla porque `disponibles` es el resultado de sumar y restar filas de dos tablas. Por eso la validación se hace dentro de una transacción, después de bloquear el servicio.

### 5.4 Comedor.Infrastructure

Implementa los contratos con Npgsql y Dapper. `ServicioRepository` usa `INSERT ... RETURNING id` y convierte una violación de unicidad en un conflicto. `ProduccionRepository` hace lo mismo con la clave foránea y devuelve un error de recurso no encontrado. `SaldoQuery` lee `v_saldo_servicio` y es la única fuente del saldo.

`UsuarioRepository` usa Dapper para las consultas y Npgsql para las escrituras; también convierte la violación de unicidad del nombre de usuario en un conflicto. `Pbkdf2PasswordHasher` deriva el hash con PBKDF2-HMAC-SHA256, una sal aleatoria de 16 bytes y 210 000 iteraciones. El formato almacenado es `pbkdf2-sha256$iteraciones$sal$hash`, con sal y hash en Base64; la contraseña nunca se guarda en claro.

`EntregaUnitOfWork` abre la transacción, bloquea la fila del servicio y lee el saldo dentro de la misma transacción:

```sql
SELECT id FROM servicio WHERE id = @id FOR UPDATE;
SELECT disponibles FROM v_saldo_servicio WHERE id = @id;
```

Si la cantidad supera lo disponible, la transacción se revierte y no se inserta nada. Si la cantidad es válida, se inserta la entrega, se confirma y se devuelve el id. El bloqueo evita que dos entregas concurrentes lean el mismo saldo y lo dejen negativo.

### 5.5 Comedor.Api

Expone la API REST, sirve las pantallas de `wwwroot` y traduce las excepciones a Problem Details (RFC 7807). Los errores esperados del dominio se capturan en un middleware y no se registran como fallos; el manejador de excepciones queda como último recurso para el error 500. La autenticación usa una cookie de ASP.NET Core y la autorización se aplica con las políticas `AdminOnly` y `EncargadoOnly`.

| Método | Ruta | Historia | Rol | Respuesta correcta | Errores posibles |
|---|---|---|---|---|---|
| `POST` | `/api/auth/login` | — | público | `200` con la sesión | `400`, `401` |
| `POST` | `/api/auth/logout` | — | autenticado | `204` | `401` |
| `GET` | `/api/auth/me` | — | autenticado | `200` con la sesión | `401` |
| `GET` | `/api/usuarios` | — | administrador | `200` con la lista | `401`, `403` |
| `GET` | `/api/usuarios/{id}` | — | administrador | `200` con el usuario | `401`, `403`, `404` |
| `POST` | `/api/usuarios` | — | administrador | `201` con el usuario | `400`, `401`, `403`, `409` |
| `PUT` | `/api/usuarios/{id}` | — | administrador | `200` con el usuario | `400`, `401`, `403`, `404`, `409` |
| `DELETE` | `/api/usuarios/{id}` | — | administrador | `204` | `401`, `403`, `404`, `409` |
| `POST` | `/api/servicios` | H1 | encargado | `201` con el servicio y saldo 0 | `400`, `401`, `403`, `409` |
| `GET` | `/api/servicios` | H4 | encargado | `200` con la lista | `401`, `403` |
| `GET` | `/api/servicios/{id}/saldo` | H4 | encargado | `200` con el saldo | `401`, `403`, `404` |
| `POST` | `/api/servicios/{id}/producciones` | H2 | encargado | `201` con el id | `400`, `401`, `403`, `404` |
| `POST` | `/api/servicios/{id}/entregas` | H3 | encargado | `201` con el id | `400`, `401`, `403`, `404`, `409` |

| Situación | HTTP | Formato | Datos adicionales |
|---|---|---|---|
| Validación de la regla RN-03 o cuerpo inválido | `400` | `application/problem+json` | `title`, `detail`, `type`, `instance` |
| Credenciales inválidas | `401` | `application/problem+json` | `detail` genérico, sin revelar si el usuario existe |
| Sin sesión | `401` | sin cuerpo | — |
| Rol sin permiso | `403` | sin cuerpo | — |
| Servicio o usuario inexistente | `404` | `application/problem+json` | `detail` con el id |
| Nombre duplicado | `409` | `application/problem+json` | `detail` con el conflicto |
| Saldo insuficiente | `409` | `application/problem+json` | `disponibles` y `solicitadas` |
| Último administrador activo | `409` | `application/problem+json` | `detail` con la invariante |
| Error inesperado | `500` | `application/problem+json` | mensaje genérico, sin detalles internos |

El `Content-Type` de los errores incluye `charset=utf-8`. `login.html` inicia la sesión y redirige según el rol. `admin.html` contiene el CRUD de usuarios; `index.html` conserva los cuatro bloques del encargado: registrar servicio, registrar producción, registrar entrega y tabla de saldo derivado. Las tres pantallas comparten `styles.css` y `app.js`, y llaman a la API real.

### 5.6 Modelo de datos, migraciones y scripts de referencia

El modelo aplica el patrón SUA con un maestro (`servicio`) y dos eventos (`produccion` y `entrega`). El saldo es derivado y no existe como columna. La tabla `usuario` es independiente de ese modelo: guarda las credenciales, el rol y el estado de las cuentas.

El esquema se versiona con migraciones de EF Core en `src/Comedor.Migrations`. `ComedorDbContext` replica las tablas, columnas, restricciones, índices y comentarios de los scripts; `ContrasenaHash` se mapea como propiedad oculta (*shadow property*) para que la entidad de dominio `Usuario` no exponga el hash. La API aplica las migraciones al arrancar mediante `MigradorBaseDatos.MigrarAsync`, antes de crear el administrador inicial. `ComedorDbContextFactory` permite ejecutar `dotnet ef` sin levantar la API ni conectarse a la base.

| Migración | Función |
|---|---|
| `20261218210728_Inicial` | Crea las cuatro tablas con `bigserial`, claves, restricciones `CHECK`, unicidad, claves foráneas en cascada, índices y comentarios. |
| `20261218210753_VistasSaldoAlerta` | Crea las vistas `v_saldo_servicio` y `v_alerta_servicio`. |
| `20261218210801_DatosReferencia` | Carga la semilla de referencia con `ON CONFLICT ... DO NOTHING`, inserciones condicionales y ajuste de secuencias con `setval`. |

Los scripts SQL de `database/` se conservan como referencia legible del mismo modelo. No se montan en Docker ni se ejecutan al arrancar la API:

| Script de referencia | Función | Base a la que se conecta |
|---|---|---|
| `00_reset.sql` | Elimina y recrea la base `comedor` si existe. | `postgres` |
| `01_schema.sql` | Crea tablas, restricciones, índices y comentarios. | `comedor` |
| `02_seed.sql` | Carga el conjunto de datos de referencia. | `comedor` |
| `03_vistas.sql` | Crea `v_saldo_servicio` y `v_alerta_servicio`. | `comedor` |

El orden de referencia es `00_reset.sql`, `01_schema.sql`, `02_seed.sql` y `03_vistas.sql`. `01_schema.sql` se ejecuta dentro de una transacción y es reejecutable: elimina las vistas y las cuatro tablas antes de crearlas. `02_seed.sql` también es reejecutable y no modifica la tabla `usuario`. No conviene mezclar ambos caminos sobre una misma base: una base creada con los scripts no tiene `__EFMigrationsHistory` y EF Core intentaría crear tablas ya existentes. Para pasar a migraciones hay que recrear la base o aplicar un *baseline* (sección 6.4).

| Tabla | Columnas principales | Papel |
|---|---|---|
| `servicio` | `id BIGSERIAL`, `nombre VARCHAR(80)`, `reserva_minima INTEGER NULL` | Maestro |
| `produccion` | `id BIGSERIAL`, `servicio_id BIGINT`, `fecha DATE`, `raciones INTEGER` | Evento que suma |
| `entrega` | `id BIGSERIAL`, `servicio_id BIGINT`, `fecha DATE`, `raciones INTEGER` | Evento que resta |
| `usuario` | `id BIGSERIAL`, `nombre_usuario VARCHAR(50)`, `nombre_completo VARCHAR(120)`, `contrasena_hash TEXT`, `rol VARCHAR(20)`, `activo BOOLEAN`, `creado_en TIMESTAMPTZ` | Cuentas y roles |

Las relaciones son `servicio 1 a N produccion` y `servicio 1 a N entrega`, ambas con `FOREIGN KEY ... ON DELETE CASCADE`. La tabla `usuario` no tiene relaciones con las tablas del SUA. Las restricciones principales son las siguientes:

| Restricción | Regla |
|---|---|
| `uq_servicio_nombre` | El nombre del servicio es único. |
| `ck_servicio_nombre_no_vacio` | El nombre no puede quedar vacío después de recortar espacios. |
| `ck_servicio_reserva_minima` | La reserva es `NULL` o mayor o igual a cero. |
| `ck_produccion_raciones`, `ck_entrega_raciones` | Las raciones deben ser mayores que cero. |
| `ck_produccion_fecha`, `ck_entrega_fecha` | La fecha no puede ser anterior al 1/1/2000. |
| `fk_produccion_servicio`, `fk_entrega_servicio` | La clave foránea apunta a `servicio(id)` y elimina en cascada. |
| `uq_usuario_nombre_usuario` | El nombre de usuario es único. |
| `ck_usuario_nombre_usuario`, `ck_usuario_nombre_completo` | Ninguno de los dos nombres puede quedar vacío. |
| `ck_usuario_rol` | El rol solo admite `administrador` o `encargado`. |

La fecha futura se valida en la aplicación porque `CURRENT_DATE` no es inmutable y rompería la reproducibilidad del conjunto de datos. La regla de rechazo por saldo insuficiente tampoco se puede expresar como un `CHECK`, porque depende de la suma de varias filas.

`v_saldo_servicio` calcula `disponibles` por servicio y usa `COALESCE` para que un servicio sin eventos aparezca con 0. `v_alerta_servicio` filtra los servicios con reserva no nula y saldo menor que la reserva, y calcula la brecha:

```sql
-- v_saldo_servicio
COALESCE(p.total_produccion, 0) - COALESCE(e.total_entrega, 0) AS disponibles

-- v_alerta_servicio
WHERE reserva_minima IS NOT NULL
  AND disponibles < reserva_minima
```

La segunda vista queda preparada para H6 a H8. En el Avance 1 se usa para verificar el conjunto de datos.

No guardar el saldo tiene un costo: cada consulta suma las filas de dos tablas. Para el volumen de un comedor escolar ese costo es bajo, y los índices por `servicio_id` mantienen la consulta liviana. Si el volumen creciera, se podría materializar la vista, pero eso reintroduciría el problema de sincronización que se quiso evitar.

La migración `DatosReferencia` inserta los tres servicios con fechas fijas (07/12/2026 y 08/12/2026) y las raciones del conjunto de referencia (20/30/40 producidas y 14/20/15 entregadas). No usa `CURRENT_DATE`, por lo que en una base nueva el resultado es siempre `s1 = 6`, `s2 = 10` y `s3 = 25`, con ids 1, 2 y 3. A diferencia de `02_seed.sql`, no hace `TRUNCATE`: usa `ON CONFLICT (nombre) DO NOTHING`, `WHERE NOT EXISTS` para los eventos de esas fechas y `setval` con `GREATEST(MAX(id), 1)` para dejar las secuencias al día. No toca la tabla `usuario`; el administrador inicial se crea en la API. EF Core registra las migraciones aplicadas en `__EFMigrationsHistory` y no las vuelve a ejecutar al reiniciar.

### 5.7 Modelado UML

El modelo se documenta con nueve diagramas. Las fuentes `.puml` están versionadas en `docs/models-uml/` y las exportaciones PNG en `docs/uml/`. Se generan con PlantUML:

```powershell
$jar = 'C:\ruta\a\plantuml.jar'
$out = (Resolve-Path 'docs/uml').Path
java -jar $jar -charset UTF-8 -tpng -o $out (Get-ChildItem docs/models-uml/0*.puml).FullName
```

El parámetro `-o` debe recibir una ruta absoluta. Si se pasa una ruta relativa, PlantUML la resuelve respecto de `docs/models-uml/` y crea una carpeta anidada.

#### 5.7.1 Casos de uso

El diagrama de casos de uso (fuente [`01-casos-uso.puml`](docs/models-uml/01-casos-uso.puml)) muestra los ocho casos del responsable del comedor. CU-09, «Validar disponibilidad», se incluye en CU-03. «Calcular brecha» no se modela como caso de uso porque es un paso interno de CU-06, CU-07 y CU-08. La gestión de usuarios del administrador se describe en la sección 5.10 y no forma parte del flujo SUA.

![Diagrama de casos de uso](docs/uml/01-casos_de_uso.png)

#### 5.7.2 Clases

El diagrama de clases (fuente [`02-clases.puml`](docs/models-uml/02-clases.puml)) presenta el maestro `Servicio` y los eventos `Produccion` y `Entrega`. El saldo, la alerta y la brecha no son atributos almacenados: se derivan de la reserva mínima y de los eventos. La entidad `Usuario` pertenece a la capa de seguridad y se describe en la sección 5.10.

![Diagrama de clases](docs/uml/02-clases.png)

#### 5.7.3 Objetos

El diagrama de objetos (fuente [`03-objetos.puml`](docs/models-uml/03-objetos.puml)) instancia el conjunto de datos de referencia. `s1` tiene 6 disponibles y una brecha de 4; `s2` queda en 10, exactamente en el umbral; `s3` tiene 25 y no tiene reserva mínima.

![Diagrama de objetos](docs/uml/03-objetos.png)

#### 5.7.4 Estados

El diagrama de estados (fuente [`04-estados.puml`](docs/models-uml/04-estados.puml)) resume las tres situaciones de un servicio: sin umbral, normal y en alerta. Los estados se derivan de `reserva_minima` y `disponibles`; no se guardan en una columna.

![Diagrama de estados](docs/uml/04-estados.png)

#### 5.7.5 Secuencia de registrar entrega

El diagrama de secuencia (fuente [`05-secuencia-registrar-entrega.puml`](docs/models-uml/05-secuencia-registrar-entrega.puml)) sigue el registro de una entrega de 7 raciones sobre `s1`, que tiene 6 disponibles. El flujo muestra el rechazo con 409 y el camino alternativo con 201, con la transacción y el bloqueo `FOR UPDATE`.

![Diagrama de secuencia](docs/uml/05-secuencia-registrar-entrega.png)

#### 5.7.6 Actividades de registrar entrega

El diagrama de actividades (fuente [`06-actividades-registrar-entrega.puml`](docs/models-uml/06-actividades-registrar-entrega.puml)) separa la validación de cantidad (400) de la validación de disponibilidad (409). En ninguno de los dos rechazos se inserta la entrega ni se altera el saldo.

![Diagrama de actividades](docs/uml/06-actividades.png)

#### 5.7.7 Paquetes

El diagrama de paquetes (fuente [`07-paquetes.puml`](docs/models-uml/07-paquetes.puml)) muestra los cuatro proyectos de la arquitectura por capas y las dependencias hacia el dominio. La API conoce la aplicación y la infraestructura; la infraestructura implementa los contratos de la aplicación; el dominio no depende de nadie. El proyecto `Comedor.Migrations` se añadió como soporte de persistencia para versionar el esquema con EF Core; depende del dominio y la API lo invoca al arrancar.

![Diagrama de paquetes](docs/uml/07-paquetes.png)

#### 5.7.8 Componentes

El diagrama de componentes (fuente [`08-componentes.puml`](docs/models-uml/08-componentes.puml)) relaciona la pantalla, los servicios de aplicación, los contratos de repositorio y la base de datos. La pantalla se sirve desde el mismo proceso de la API.

![Diagrama de componentes](docs/uml/08-componentes.png)

#### 5.7.9 Despliegue

El diagrama de despliegue (fuente [`09-despliegue.puml`](docs/models-uml/09-despliegue.puml)) muestra el navegador, la API en el puerto 5080 y PostgreSQL en el puerto 5433. En el equipo de desarrollo los tres nodos conviven en la misma máquina, separados lógicamente.

![Diagrama de despliegue](docs/uml/09-despliegue.png)

### 5.8 Trazabilidad de H1 a H4

| Historia | Caso de uso | Tabla o vista | Clases principales | Ruta y pantalla | Regla |
|---|---|---|---|---|---|
| H1 | CU-01 | `servicio` | `ServicioService`, `ServicioRepository` | `POST /api/servicios`, bloque 1 | Nombre único y reserva mayor o igual a cero |
| H2 | CU-02 | `produccion` | `ProduccionService`, `ProduccionRepository` | `POST /api/servicios/{id}/producciones`, bloque 2 | RN-03 |
| H3 | CU-03, incluye CU-09 | `entrega`, `servicio` | `EntregaService`, `EntregaUnitOfWork` | `POST /api/servicios/{id}/entregas`, bloque 3 | RN-02 y RN-03 |
| H4 | CU-04 | `v_saldo_servicio`, `servicio` | `SaldoService`, `SaldoQuery` | `GET /api/servicios` y `GET /api/servicios/{id}/saldo`, bloque 4 | RN-01 |

La verificación funcional de cada historia se describe en la sección 7. La comprobación del esquema y del conjunto de datos se describe en la sección 6.

### 5.9 Contenedores y ejecución local

La entrega se ejecuta con Docker Compose. `compose.yaml` define dos servicios: `db`, con la imagen oficial `postgres:18-alpine`, y `api`, construida desde el `Dockerfile` multi-etapa. La API se publica en `http://localhost:5080` y PostgreSQL solo en `127.0.0.1:5434`, para no chocar con la instalación local que usa el puerto 5433 y para no exponer la base en la red.

El `Dockerfile` usa `mcr.microsoft.com/dotnet/sdk:10.0` para restaurar y publicar en Release y `mcr.microsoft.com/dotnet/aspnet:10.0` para ejecutar. Copia primero los cinco archivos `.csproj` para aprovechar la caché de restauración y corre con el usuario sin privilegios de la imagen (`APP_UID`). La imagen final no incluye el SDK ni el código fuente, solo la aplicación publicada; tampoco incluye `database/`, porque `MigradorBaseDatos` y las migraciones ya van compiladas en el ensamblado.

`compose.yaml` no monta scripts SQL. PostgreSQL crea la base vacía `comedor` con `POSTGRES_DB` y el healthcheck usa TCP (`-h 127.0.0.1`) para esperar a que termine la inicialización del contenedor. Cuando `db` está sana, la API arranca y aplica las tres migraciones antes de crear el administrador inicial. El volumen `comedor_datos` se monta en `/var/lib/postgresql`, que es la ruta que usa PostgreSQL 18 y posteriores; en versiones anteriores era `/var/lib/postgresql/data`. Las migraciones pendientes se aplican en cada arranque sin borrar el volumen. Si el volumen se creó con la versión anterior que ejecutaba los scripts SQL, no existe `__EFMigrationsHistory` y hay que recrearlo con `docker compose down -v` o aplicar un *baseline*.

La ejecución local sin Docker se conserva como alternativa para depurar con `dotnet run`; usa PostgreSQL 18.6 en el puerto 5433 y las migraciones descritas en la sección 6.4.

### 5.10 Usuarios, autenticación y autorización

El sistema distingue dos roles. El `administrador` solo puede crear, listar, editar y eliminar usuarios; el `encargado` opera servicios, producción, entregas y consulta de saldos. La separación se aplica en el servidor con políticas de autorización, no solo en la interfaz.

La autenticación usa una cookie de ASP.NET Core. Al iniciar sesión, la API valida la contraseña contra el hash PBKDF2 y emite una cookie `HttpOnly` con los claims de identidad y rol. Cada solicitud autenticada vuelve a consultar el usuario: si fue desactivado, eliminado o cambió de rol, la cookie se rechaza y la API responde `401`. Las políticas `AdminOnly` y `EncargadoOnly` traducen los roles a permisos sobre los endpoints.

| Rol | Puede | No puede |
|---|---|---|
| `administrador` | CRUD de `/api/usuarios`, consultar su sesión | Servicios, producción, entregas y saldos |
| `encargado` | Servicios, producción, entregas, saldos y su sesión | CRUD de usuarios |

La contraseña nunca se almacena en claro. `Pbkdf2PasswordHasher` usa PBKDF2-HMAC-SHA256 con una sal aleatoria de 16 bytes y 210 000 iteraciones; el hash se guarda en `usuario.contrasena_hash`. La aplicación exige al menos 8 caracteres y normaliza el nombre de usuario a minúsculas.

Al arrancar, si la tabla `usuario` está vacía, la API crea la cuenta `admin` con la contraseña de la variable `SEED_ADMIN_PASSWORD` o, si no está definida, con `Admin123!`. Esa clave debe cambiarse en el primer ingreso. El servicio impide eliminar, desactivar o degradar al último administrador activo, de modo que el sistema no quede sin quien gestione las cuentas.

## 6. Puesta en marcha

### 6.1 Requisitos

La forma recomendada es Docker Desktop o Docker Engine con el plugin Compose v2. No hace falta instalar .NET ni PostgreSQL en el equipo: la API se compila dentro de la imagen y, al arrancar, aplica las migraciones sobre la base `comedor` que crea PostgreSQL en el contenedor.

La ejecución local sin Docker es una alternativa y necesita .NET SDK 10 (el repositorio fija 10.0.401 en `global.json`), PostgreSQL 18 y `dotnet tool restore` para habilitar `dotnet-ef` 10.0.16 desde `dotnet-tools.json`. `psql` es opcional y solo hace falta para inspeccionar la base o consultar los scripts de referencia. En el equipo de desarrollo PostgreSQL escucha en el puerto 5433. Si la instalación usa otro puerto, hay que ajustar los comandos y la cadena de conexión.

### 6.2 Variables de entorno

Docker Compose lee automáticamente el archivo `.env` de la raíz. Se copia la plantilla y se reemplazan los marcadores:

```powershell
Copy-Item .env.example .env
```

```bash
cp .env.example .env
```

`.env` está ignorado por Git. Las variables de la plantilla son las siguientes:

| Variable | Uso |
|---|---|
| `POSTGRES_PASSWORD` | Clave del usuario `postgres` del contenedor. También se usa en la cadena de conexión que recibe la API. |
| `SEED_ADMIN_PASSWORD` | Clave del administrador `admin` en el primer arranque. Si se omite, la API usa `Admin123!` y lo advierte. |
| `PGPASSWORD` | Clave para `psql` en la ejecución local o en consultas de verificación. |
| `ConnectionStrings__Comedor` | Cadena de conexión para `dotnet run` y `dotnet ef` en local; el contenedor la recibe desde `compose.yaml` y no lee esta variable. |

Use una clave sin `;`, `$`, `"` ni comillas para no romper la cadena de conexión ni la interpolación de Compose. La contraseña del administrador inicial solo se aplica cuando la tabla `usuario` está vacía, es decir, en el primer arranque.

En la ejecución local sin Docker, .NET, `dotnet ef` y `psql` no leen `.env` automáticamente; hay que exportar las variables en la terminal (secciones 6.4 y 6.6).

### 6.3 Inicio con Docker

Con Docker en ejecución y `.env` configurado, levante los servicios:

```powershell
docker compose up --build -d
docker compose ps
```

La primera vez se descargan las imágenes, se compila la API, PostgreSQL crea la base `comedor` vacía y la API aplica las tres migraciones y crea el administrador. Puede tardar unos minutos. Para seguir el arranque de la API, incluido el registro del migrador:

```powershell
docker compose logs -f api
```

Cuando `comedor-db` figure como `healthy` y `comedor-api` esté en ejecución, abra <http://localhost:5080/login.html> e ingrese como `admin` con la clave de `SEED_ADMIN_PASSWORD`. Cambie esa clave y cree las cuentas de los encargados desde la pantalla de administración.

| Contenedor | Imagen | Puerto en el host | Función |
|---|---|---|---|
| `comedor-db` | `postgres:18-alpine` | `127.0.0.1:5434` | PostgreSQL 18 con el volumen `comedor_datos` |
| `comedor-api` | `comedor-api:local` | `127.0.0.1:5080` | API y pantallas de `wwwroot` |

Comandos habituales:

```powershell
# Detener los contenedores sin borrar los datos
docker compose down

# Consultar la base desde el contenedor
docker compose exec db psql -U postgres -d comedor -c 'SELECT id, nombre, reserva_minima, disponibles FROM v_saldo_servicio ORDER BY id;'

# Ver las migraciones aplicadas
docker compose exec db psql -U postgres -d comedor -c 'SELECT "MigrationId", "ProductVersion" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";'

# Recrear la base desde cero: borra usuarios, eventos y el volumen
docker compose down -v
docker compose up --build -d

# Reconstruir la API después de cambiar el código o agregar una migración
docker compose up --build -d
```

El volumen `comedor_datos` conserva los datos entre reinicios. `docker compose down -v` lo elimina: en el siguiente arranque la base se crea vacía, la API aplica de nuevo las tres migraciones y vuelve a crear `admin` con la clave vigente de `SEED_ADMIN_PASSWORD`. Si esa variable cambia después del primer arranque, la clave del administrador existente no se actualiza.

Si el volumen se creó con una versión anterior que inicializaba la base con los scripts SQL, no existe `__EFMigrationsHistory` y las migraciones fallarán al encontrar tablas ya creadas. Recree el volumen con `docker compose down -v` (borra los datos) o aplique un *baseline* de las migraciones (sección 6.4) antes de levantar la API.

Para verificar el estado por API con los contenedores en marcha, use los mismos comandos de la sección 7.3 contra `http://localhost:5080`.

### 6.4 Creación y migración de la base local (sin Docker)

Este apartado solo aplica si se ejecuta la API directamente con `dotnet run`. Si usa Docker, omita las secciones 6.4, 6.5 y 6.6: la API del contenedor ya aplica las migraciones al arrancar.

Con PostgreSQL 18 en marcha en el puerto 5433 (o el configurado), restaure la herramienta local una vez desde la raíz del repositorio:

```powershell
dotnet tool restore
dotnet ef --version
```

`dotnet ef --version` debe mostrar `10.0.16`. La cadena de conexión se pasa con la misma variable que usa la API; `ComedorDbContextFactory` la lee del entorno y, si no está definida, usa un valor de diseño en `localhost:5433`. Para crear la base `comedor` si no existe y aplicar las tres migraciones:

```powershell
$env:ConnectionStrings__Comedor = 'Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=TU_CLAVE'
dotnet ef database update --project src/Comedor.Migrations --startup-project src/Comedor.Migrations
```

EF Core crea la base, aplica `Inicial`, `VistasSaldoAlerta` y `DatosReferencia`, y las registra en `__EFMigrationsHistory`. Este paso es opcional en el uso normal: si solo inicia la API (sección 6.6), ella misma ejecuta las migraciones pendientes antes de crear el administrador.

Los scripts `database/*.sql` se conservan como referencia y no se ejecutan en este flujo. No mezcle ambos caminos sobre una misma base: una base creada con `00_reset.sql` y `01_schema.sql` no tiene `__EFMigrationsHistory`, y EF Core intentaría crear tablas existentes. Para una base de desarrollo conviene recrearla (`DROP DATABASE comedor;` y volver a ejecutar `dotnet ef database update`); en una base con datos que deba conservarse, cree primero `__EFMigrationsHistory` y registre como aplicadas las migraciones que ya corresponden al esquema (*baseline*).

Para inspeccionar la base con `psql`, exporte `PGPASSWORD`:

```powershell
$env:PGPASSWORD = 'TU_CLAVE'
```

```bash
export PGPASSWORD='TU_CLAVE'
```

Si `psql` no está en el `PATH` de Windows, use la ruta completa o agregue `C:\Program Files\PostgreSQL\18\bin`. Verifique el historial de migraciones:

```sql
SELECT "MigrationId", "ProductVersion"
FROM "__EFMigrationsHistory"
ORDER BY "MigrationId";
```

Deben aparecer tres filas: `20261218210728_Inicial`, `20261218210753_VistasSaldoAlerta` y `20261218210801_DatosReferencia`. Luego compruebe que el saldo devuelve los tres casos del conjunto de datos:

```sql
SELECT id, nombre, reserva_minima, disponibles
FROM v_saldo_servicio
ORDER BY id;
```

El resultado esperado es `s1 = 6` con reserva 10, `s2 = 10` con reserva 10 y `s3 = 25` con reserva `NULL`. La vista de alertas debe devolver solo `s1`:

```sql
SELECT id, nombre, disponibles, brecha
FROM v_alerta_servicio
ORDER BY brecha DESC, id;
```

`s2` no aparece porque la igualdad no genera alerta (RN-04) y `s3` no aparece porque su umbral es `NULL` (RN-05).

La tabla `usuario` se crea con la migración `Inicial` y queda vacía. El administrador inicial no lo carga la semilla: lo crea la API en el primer arranque (sección 6.6).

### 6.5 Compilación local y comandos de migraciones (sin Docker)

```powershell
dotnet tool restore
dotnet restore Comedor.sln
dotnet build Comedor.sln -c Release --nologo
```

La compilación en Release debe terminar sin advertencias ni errores.

Las migraciones viven en `src/Comedor.Migrations/Migrations` y el modelo en `src/Comedor.Migrations/Persistence`. Al cambiar el modelo, genere una migración y compruebe que no queden cambios pendientes:

```powershell
dotnet ef migrations add NombreDescriptivo --project src/Comedor.Migrations --startup-project src/Comedor.Migrations --output-dir Migrations
dotnet ef migrations has-pending-model-changes --project src/Comedor.Migrations --startup-project src/Comedor.Migrations
```

El segundo comando debe responder que no hay cambios pendientes en el modelo. Para revisar el SQL que EF Core generaría sin aplicarlo:

```powershell
dotnet ef migrations script --project src/Comedor.Migrations --startup-project src/Comedor.Migrations
```

Al reiniciar la API, en Docker o en local, se aplican las migraciones nuevas. Para quitar la última migración creada y aún no aplicada, use `dotnet ef migrations remove --project src/Comedor.Migrations --startup-project src/Comedor.Migrations`.

### 6.6 Inicio local de la API (sin Docker)

La cadena de conexión se pasa por variable de entorno. El valor de `src/Comedor.Api/appsettings.json` es un marcador (`CHANGE_ME`) y no contiene la clave real.

```powershell
$env:ConnectionStrings__Comedor = 'Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=TU_CLAVE'
$env:SEED_ADMIN_PASSWORD = 'TU_CLAVE_ADMIN'
dotnet run --project src/Comedor.Api -c Release --no-build --urls http://localhost:5080
```

En Bash:

```bash
export ConnectionStrings__Comedor='Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=TU_CLAVE'
export SEED_ADMIN_PASSWORD='TU_CLAVE_ADMIN'
dotnet run --project src/Comedor.Api -c Release --no-build --urls http://localhost:5080
```

Al iniciar, la API aplica las migraciones pendientes (con el registro `Comedor.Migraciones` en la salida) y después crea el administrador `admin` si la tabla `usuario` está vacía, con la clave de `SEED_ADMIN_PASSWORD` o `Admin123!` si no se definió. Abra <http://localhost:5080>. La API y la pantalla comparten el mismo proceso. Ingrese por <http://localhost:5080/login.html>, cambie la clave inicial y cree las cuentas de los encargados desde la pantalla de administración.

### 6.7 Verificación del modelo

Con la base creada, por Docker o en local, compruebe que el saldo es derivado y que las restricciones están activas. En Docker, ejecute las consultas dentro del contenedor con `docker compose exec db psql -U postgres -d comedor`; en local, use `psql -h localhost -p 5433 -U postgres -d comedor`.

```sql
-- Deben aparecer las tres migraciones aplicadas.
SELECT "MigrationId", "ProductVersion"
FROM "__EFMigrationsHistory"
ORDER BY "MigrationId";

-- No debe existir ninguna columna saldo (0 filas).
SELECT count(*) AS columnas_saldo
FROM information_schema.columns
WHERE table_schema = 'public'
  AND table_name IN ('servicio', 'produccion', 'entrega', 'usuario')
  AND column_name = 'saldo';

-- Restricciones registradas en las cuatro tablas.
SELECT conname, contype
FROM pg_constraint
WHERE conrelid IN ('servicio'::regclass, 'produccion'::regclass, 'entrega'::regclass, 'usuario'::regclass)
ORDER BY conname;
```

El esquema rechaza nombres duplicados o vacíos, reservas negativas, raciones menores o iguales a cero, fechas anteriores al 2000, roles fuera de la lista y claves foráneas inexistentes. La semilla `DatosReferencia` usa inserciones condicionales para no duplicar datos. EF Core no vuelve a aplicar una migración registrada en `__EFMigrationsHistory`; para volver al estado inicial (6/10/25) hay que recrear la base (sección 7.4).

### 6.8 Problemas frecuentes

| Problema | Causa probable | Solución |
|---|---|---|
| `docker` no se reconoce | Docker no está instalado o no está en el `PATH` | Instalar Docker Desktop, iniciarlo y abrir una terminal nueva |
| `docker compose up` pide `POSTGRES_PASSWORD` | Falta `.env` o la variable está vacía | Copiar `.env.example` a `.env` y definir la clave |
| El puerto 5080 o 5434 está ocupado | Otra instancia o el PostgreSQL local | `docker compose down`; si persiste, cambiar el puerto del host en `compose.yaml` |
| La API se reinicia y la base no responde | El healthcheck no pasa | `docker compose logs db` y revisar `POSTGRES_PASSWORD` |
| Los cambios de esquema no aparecen | La migración no se creó o la API no se reinició | Crear la migración (sección 6.5), reconstruir con `docker compose up --build -d` o reiniciar `dotnet run`, y revisar el log `Comedor.Migraciones` |
| `dotnet ef` no se reconoce | Falta restaurar la herramienta local | Ejecutar `dotnet tool restore` en la raíz |
| Las migraciones fallan con «relation already exists» | La base se creó con los scripts SQL antiguos y no tiene `__EFMigrationsHistory` | Recrear la base (`docker compose down -v` o `DROP DATABASE comedor`) o aplicar un *baseline* |
| La sesión se pierde al recrear la API | Las claves de Data Protection son efímeras | Volver a iniciar sesión; es el comportamiento esperado en este despliegue |
| El puerto 5080 está ocupado en local | Otra instancia de la API sigue viva | `Get-NetTCPConnection -LocalPort 5080` y detener el proceso, o usar `--urls http://localhost:5081` |
| `psql` no se reconoce | No está en el `PATH` | Usar la ruta completa o agregar `C:\Program Files\PostgreSQL\18\bin` |
| Error 500 después de resetear la base | El pool de conexiones de Npgsql conserva conexiones a la base anterior | Detener la API, resetear la base e iniciar de nuevo |
| `dotnet run` usa una URL distinta | `launchSettings.json` o falta `--urls` | Agregar `--urls http://localhost:5080` |
| La base local no existe | La API no ha arrancado o la cadena apunta a otra base | Revisar `ConnectionStrings__Comedor` y que PostgreSQL escuche en 5433; la API crea la base y aplica las migraciones al arrancar |

## 7. Primer caso funcional

### 7.1 Cálculo manual del conjunto de datos

| Servicio | Producción | Entregas | Cálculo | Disponibles | Reserva mínima | Resultado |
|---|---:|---:|---|---:|---:|---|
| `s1` | 20 | 14 | 20 − 14 | **6** | 10 | Alerta: `6 < 10`, brecha **4** |
| `s2` | 30 | 20 | 30 − 20 | **10** | 10 | Sin alerta: `10 = 10` (RN-04) |
| `s3` | 40 | 15 | 40 − 15 | **25** | `NULL` | Sin alerta: sin umbral (RN-05) |

### 7.2 Recorrido en la pantalla

0. Abrir <http://localhost:5080/login.html> e ingresar como `admin` con la clave configurada. En la pantalla de administración, crear un encargado, cerrar sesión e ingresar con esa cuenta para continuar el recorrido.
1. En «1. Registrar servicio», crear `s4` con reserva 10. Debe aparecer en la tabla con 0 disponibles. Intentar crear `s1` de nuevo debe devolver un conflicto 409.
2. En «2. Registrar producción», elegir `s4`, la fecha de hoy y 10 raciones. La tabla debe mostrar 10 disponibles.
3. En «3. Registrar entrega», elegir `s4`, la fecha de hoy y 11 raciones. La operación se rechaza y el saldo sigue en 10 (RN-02).
4. Entregar 10 raciones a `s4`. La operación se acepta y el saldo queda en 0. Este es el caso límite: la entrega igual al saldo se permite.
5. Intentar entregar 1 ración más. Se rechaza y el saldo sigue en 0.
6. En «4. Saldo derivado», comprobar que `s1 = 6`, `s2 = 10` y `s3 = 25`. El servicio `s3` muestra la reserva como `—` porque es `NULL`.
7. Crear un servicio sin eventos y comprobar que aparece con 0, no con un error.

### 7.3 Verificación por API

El rechazo de una entrega de 7 sobre `s1` (6 disponibles) debe devolver `409` con `application/problem+json`. Primero hay que iniciar sesión con un encargado y guardar la cookie:

```bash
curl -i -c cookies.txt -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"nombreUsuario":"encargado1","contrasena":"TU_CLAVE"}'

curl -i -b cookies.txt -X POST http://localhost:5080/api/servicios/1/entregas \
  -H "Content-Type: application/json" \
  -d '{"fecha":"2026-12-14","raciones":7}'
```

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json; charset=utf-8

{
  "type": "https://comedor.local/errors/disponibilidad-insuficiente",
  "title": "Disponibilidad insuficiente",
  "status": 409,
  "detail": "Disponibles: 6; solicitadas: 7",
  "instance": "/api/servicios/1/entregas",
  "disponibles": 6,
  "solicitadas": 7
}
```

Sin la cookie, la API responde `401`; si la sesión pertenece a un administrador, responde `403` porque ese rol no opera servicios.

La misma secuencia en PowerShell:

```powershell
curl.exe -i -c cookies.txt -X POST http://localhost:5080/api/auth/login `
  -H "Content-Type: application/json" `
  -d "{\"nombreUsuario\":\"encargado1\",\"contrasena\":\"TU_CLAVE\"}"

curl.exe -i -b cookies.txt -X POST http://localhost:5080/api/servicios/1/entregas `
  -H "Content-Type: application/json" `
  -d "{\"fecha\":\"2026-12-14\",\"raciones\":7}"
```

### 7.4 Caso límite y reproducibilidad

El caso límite se prueba sobre `s2`, que tiene 10 disponibles. Una entrega de 10 responde `201` y deja el saldo en 0. Una fecha futura responde `400` (RN-03). Después de cualquier prueba que modifique datos, conviene reiniciar la base para demostrar desde 6/10/25: con Docker, `docker compose down -v` y `docker compose up --build -d`. En local, exporte `ConnectionStrings__Comedor` (sección 6.4), elimine la base y deje que la API la recree con las migraciones:

```powershell
dotnet ef database drop --force --project src/Comedor.Migrations --startup-project src/Comedor.Migrations
dotnet run --project src/Comedor.Api -c Release --no-build --urls http://localhost:5080
```

La comprobación de la semilla se hace con las consultas de la sección 6.4. La vista `v_alerta_servicio` devuelve únicamente `s1` con brecha 4; `s2` no aparece porque la igualdad no genera alerta (RN-04) y `s3` no aparece porque su umbral es `NULL` (RN-05).

## 8. Pregunta base, matriz de decisión y Product Goal

La pregunta base del enunciado P-13 es:

> ¿Qué servicios necesitan HOY producir más raciones?

La respuesta del sistema no es una lista de todos los servicios, sino de aquellos cuyo saldo disponible quedó por debajo de la reserva mínima. Para llegar a esa respuesta se usan cuatro indicadores, todos calculados desde los eventos.

### 8.1 Matriz de decisión

| Decisión | Indicador | Cálculo | Fuente | Uso |
|---|---|---|---|---|
| ¿Qué servicio necesita producir más? | Brecha | `reserva_minima − disponibles` | `v_alerta_servicio` | Ordenar el panel de H7 |
| ¿Hay que emitir una alerta? | Comparación estricta | `disponibles < reserva_minima` | `v_alerta_servicio` | Activar la alerta de H6 |
| ¿Cuánto hay disponible? | Saldo derivado | `Σ producción − Σ entregas` | `v_saldo_servicio` | Consulta y pantalla de H4 |
| ¿Cuántos servicios están en alerta? | Conteo y suma | `COUNT(*)` y `SUM(brecha)` | `v_alerta_servicio` | Resumen de H8 |

La matriz conecta cada decisión con su indicador y con la fuente que lo produce. Ningún indicador se guarda como columna: todos se calculan desde las tablas de eventos.

### 8.2 Product Goal

El objetivo de producto del enunciado P-13 es:

> El responsable del comedor sabe qué servicios están por debajo de la reserva mínima, usando producción y entregas en una sola base relacional.

El Avance 1 entrega la base verificable de ese objetivo: H1 a H4, el saldo derivado y la regla de rechazo. El Sprint 2 completa la capa de decisión con el umbral configurable, la alerta estricta, el panel ordenado por brecha y el resumen.

## 9. Proceso Scrum

Scrum se aplicó como Scrum personal. El estudiante asumió los roles de Product Owner, Scrum Master, Developer y Revisor cruzado, y lo declara. El tablero se llama `SIS-0321 · Cavero · Comedor escolar`, tiene cuatro listas (`Por hacer`, `En curso`, `En revisión`, `Hecho`), ocho tarjetas H1 a H8 con horas en el título y un límite de tres tarjetas en curso. El tablero está disponible en <https://trello.com/b/j9hcDFgb/sis0321-cavero-comedor-escolar>; su respaldo local es [`docs/scrum/tablero-trello.md`](docs/scrum/tablero-trello.md).

### 9.1 Artefactos

| Artefacto | Contenido | Enlace |
|---|---|---|
| Product Backlog | Ocho historias con criterios Dado/Cuando/Entonces | [`docs/scrum/product-backlog.md`](docs/scrum/product-backlog.md) |
| Definition of Done | Criterios de cierre por historia y por incremento | [`docs/scrum/dod.md`](docs/scrum/dod.md) |
| Planificación del Sprint 1 | Capacidad, Sprint Goal y Sprint Backlog | [`docs/scrum/sprint-1/planificacion.md`](docs/scrum/sprint-1/planificacion.md) |
| Burndown del Sprint 1 | Trabajo restante al cierre de cada sesión | [`docs/scrum/sprint-1/burndown.md`](docs/scrum/sprint-1/burndown.md) |
| Retrospectiva del Sprint 1 | Qué funcionó, qué no y mejora accionable | [`docs/scrum/sprint-1/retrospectiva.md`](docs/scrum/sprint-1/retrospectiva.md) |
| Bitácora e impedimentos | Registro de decisiones y bloqueos | [`docs/scrum/bitacora.md`](docs/scrum/bitacora.md) |
| Acta de revisión cruzada | Guion y campos de firma | [`docs/scrum/revisiones/acta-11-12.md`](docs/scrum/revisiones/acta-11-12.md) |
| Tablero Trello | Respaldo local del estado | [`docs/scrum/tablero-trello.md`](docs/scrum/tablero-trello.md) |

### 9.2 Capacidad y burndown

La capacidad se calculó con 24 horas reales disponibles y un factor de 0,65, lo que da 15,6 horas. El compromiso fue de 15,5 horas: 12 horas de historia y 3,5 horas de base, UML, pruebas y documentación.

| Fecha | Sesión | Trabajo restante | Nota |
|---|---|---:|---|
| 11/12 | Planificación y base | 11,5 h | Sprint Goal, modelo, scripts SQL, esqueleto .NET y UML base |
| 12/12 | Sin sesión | 11,5 h | Fin de semana; el trabajo se concentra el 14/12 |
| 13/12 | Sin sesión | 11,5 h | Se mantiene el trabajo restante |
| 14/12 | Implementación y cierre | 0 h | H1 a H4, pantalla, Problem Details, pruebas, UML y documentos |

La meseta del 12 y 13 de diciembre es deliberada: no hubo sesión de trabajo. El 14 se completaron las 11,5 horas restantes.

### 9.3 Cierre del sprint

El alcance entregado es H1 a H4, la base de datos, los nueve diagramas UML y los documentos de Scrum. H5 a H8 quedan en el Sprint 2 por decisión del Product Owner, porque el Avance 1 exige el flujo H1 a H4 y agregar el panel sin la alerta estricta probada habría inflado el alcance.

La revisión cruzada quedó pendiente de firma. El acta está preparada con el guion de verificación, pero no se declara completa hasta que un compañero reproduzca el sistema y firme. El repositorio está publicado en GitHub y el tablero en Trello; el enlace del video se agregará en la sección 10.

## 10. Video de defensa

El video se publicará antes del 23/12/2026 en YouTube como no listado o en Drive con acceso verificado. El guion previsto dura seis minutos y cubre el problema, la pregunta base, los modelos, la demo del saldo y del rechazo, el proceso Scrum y las conclusiones. El enlace se agregará a este README cuando esté publicado.

## 11. Uso de IA

De acuerdo con el enunciado del proyecto, se declara el uso de herramientas de IA.

| Aspecto | Declaración |
|---|---|
| Herramienta | OpenCode con el modelo DeepSeek V4.1 Flash, usado el 14/12/2026, el 17/12/2026 y el 18/12/2026 |
| Propósito | Generar y ajustar el esqueleto de la solución .NET 10, los scripts SQL, los diagramas PlantUML y la documentación; incorporar la gestión de usuarios con roles, autenticación por cookie y hash PBKDF2; contenerizar la API y PostgreSQL con Docker Compose; migrar el esquema, las vistas y la semilla a migraciones de Entity Framework Core conservando los scripts SQL como referencia; revisar errores de compilación, de codificación HTTP y de pruebas |
| Alcance | El estudiante definió el proyecto P-13, las reglas RN-01 a RN-05, el conjunto de datos de referencia, los dos roles y sus permisos, y las decisiones de arquitectura; ejecutó y validó la compilación, la prueba de humo, la concurrencia y la demo. La IA no sustituyó la verificación ni el cálculo manual del indicador, que se explica en la sección 7 |
| Límites | El uso de la herramienta se declara aquí y no reemplaza la autoría del estudiante. El proyecto no se copió de otro compañero. El estudiante asume la responsabilidad de explicar cada línea del código y cada decisión de diseño |

## 12. Licencia

Este proyecto se distribuye bajo la licencia MIT. El texto completo está en [`LICENSE`](LICENSE). Copyright © 2026 Andrés Israel Cavero Aruquipa.

## Referencias

- Albino Chambi, A. G. (2026). *Instrucciones generales del proyecto individual SIS-0321*. Documento de cátedra.
- Microsoft. (2026). *ASP.NET Core minimal APIs*. <https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis>
- Microsoft. (2026). *EF Core migrations overview*. <https://learn.microsoft.com/ef/core/managing-schemas/migrations/>
- Nottingham, M., y Wilde, E. (2016). *RFC 7807: Problem Details for HTTP APIs*. IETF. <https://www.rfc-editor.org/rfc/rfc7807>
- PlantUML. (2026). *PlantUML Language Reference Guide*. <https://plantuml.com/guide>
- PostgreSQL Global Development Group. (2026). *PostgreSQL 18 Documentation*. <https://www.postgresql.org/docs/18/>
- Schwaber, K., y Sutherland, J. (2020). *The Scrum Guide*. <https://scrumguides.org/scrum-guide.html>
