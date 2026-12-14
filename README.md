# Comedor escolar — raciones disponibles (P-13)

**Asignatura:** SIS-0321 Sistemas de Información II · **Autor:** Andrés Israel Cavero Aruquipa
**Proyecto asignado:** P-13 · **Avance 1:** corte vertical H1–H4 · **Fecha:** 14/12/2026
**Tag del entregable:** `v0.1-avance1-borrador`

> **Pregunta base:** ¿Qué servicios necesitan HOY producir más raciones?

---

## 1. Título y descripción

**Comedor escolar — raciones disponibles (P-13)** es un sistema de información que apoya al
responsable del comedor en la decisión de qué servicios necesitan producir más raciones. El
sistema registra servicios, producción y entregas, y calcula el saldo disponible a partir de
los eventos; el saldo **no se almacena ni se edita a mano**.

- **Dominio:** comedor escolar con servicios identificados como `s1`, `s2` y `s3`.
- **Datos ficticios:** el dataset dorado usa fechas fijas (07/12/2026 y 08/12/2026) para que el
  resultado sea siempre reproducible:
  - `s1`: 20 producidas − 14 entregadas = **6** disponibles; reserva 10 → alerta, brecha 4.
  - `s2`: 30 producidas − 20 entregadas = **10** disponibles; reserva 10 → sin alerta (igualdad).
  - `s3`: 40 producidas − 15 entregadas = **25** disponibles; reserva `NULL` → sin alerta.
- **Stack:** .NET 10 (ASP.NET Core minimal APIs), PostgreSQL 18, Npgsql 11, Dapper 2.1 y una
  pantalla web estática servida por la propia API.
- **Alcance del Avance 1:** H1 (registrar servicio), H2 (registrar producción), H3 (registrar
  entrega con rechazo) y H4 (consultar saldo derivado). H5–H8 pertenecen al Sprint 2.
- **Patrón de negocio:** Saldo–Umbral–Alerta (SUA). El saldo se deriva de los eventos, el umbral
  es `reserva_minima`, la alerta es estricta y la brecha es la magnitud del desvío.

## 2. Datos generales del proyecto

| Campo | Valor |
|---|---|
| Nombre del proyecto | Comedor escolar — raciones disponibles |
| Código de asignatura | SIS-0321 Sistemas de Información II |
| Tipo | Proyecto individual con Scrum personal (ABP) |
| Caso de negocio | P-13, asignado a Andrés Israel Cavero Aruquipa |
| Estudiante | Andrés Israel Cavero Aruquipa |
| Solución | `Comedor.sln` con 4 proyectos |
| Arquitectura | Clean Architecture: Domain, Application, Infrastructure, Api |
| Backend | .NET 10 / ASP.NET Core minimal APIs |
| Base de datos | PostgreSQL 18 (18.6 en el equipo de desarrollo), puerto 5433 |
| Acceso a datos | Npgsql 11.0.0 + Dapper 2.1.100 con SQL explícito |
| Contenedores | No se usan en el Avance 1; arranque local equivalente documentado (Docker no está instalado en el equipo) |
| Documentación | Este README, `docs/models-uml/` (fuentes), `docs/uml/` (PNG), `docs/scrum/` y los scripts de `database/` |
| Repositorio | `sis0321-cavero-comedor-escolar` (GitHub pendiente de publicar) |
| Licencia | MIT (ver sección 12) |

## 3. Objetivo general

Permitir que el responsable del comedor identifique qué servicios necesitan producir más
raciones, mediante un saldo derivado de la producción y de las entregas, una regla de rechazo
que impide entregar más de lo disponible y un modelo relacional único y reproducible.

## 4. Objetivos específicos

1. Modelar el maestro `servicio` y los eventos `produccion` y `entrega` con restricciones de
   integridad, unicidad y cantidades positivas.
2. Implementar el corte vertical H1–H4 de punta a punta: base de datos → lógica → API → pantalla.
3. Calcular el saldo con la vista `v_saldo_servicio`, sin columna `saldo` en ninguna tabla.
4. Rechazar entregas que superen lo disponible con HTTP **409** `application/problem+json`, sin
   modificar el saldo, y aceptar el caso límite igual al saldo.
5. Proteger la entrega con una transacción y `SELECT ... FOR UPDATE` para evitar saldos negativos
   ante operaciones concurrentes.
6. Reproducir el dataset dorado con los tres casos: alerta, igualdad y umbral `NULL`.
7. Documentar el modelo con 9 diagramas UML, fuentes PlantUML versionadas y exportaciones PNG.
8. Aplicar Scrum personal con Product Backlog, Sprint Backlog, DoD, burndown, bitácora y acta de
   revisión cruzada.

## 5. Desarrollo por proyecto

### 5.1 Estructura del repositorio

```text
sis0321-cavero-comedor-escolar/
├── Comedor.sln
├── README.md
├── LICENSE
├── .gitignore
├── .env.example
├── database/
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
    └── Comedor.Api/
```

### 5.2 Comedor.Domain

Contiene las entidades `Servicio`, `Produccion` y `Entrega`, y las excepciones de dominio
`ValidacionException`, `NoEncontradoException`, `ConflictoException` y
`SaldoInsuficienteException` (con `Disponibles` y `Solicitadas`). No depende de ASP.NET Core ni
de PostgreSQL.

### 5.3 Comedor.Application

Contiene los casos de uso y los contratos:

- `ServicioService`: valida el nombre (obligatorio, máximo 80 caracteres) y la reserva mínima
  (`>= 0` o `NULL`), crea el servicio y devuelve su saldo inicial.
- `ProduccionService`: valida el evento y verifica que el servicio exista.
- `EntregaService`: valida el evento, abre la unidad de trabajo y aplica RN-02.
- `SaldoService`: lista o consulta el saldo derivado.
- `EventoValidator`: RN-03 (raciones `> 0`, fecha no futura).
- Interfaces `IServicioRepository`, `IProduccionRepository`, `ISaldoQuery` e
  `IEntregaUnitOfWork`.
- DTOs `ServicioRequest`, `EventoRequest`, `ServicioSaldoResponse` y `CreadoResponse`.

La decisión de rechazo vive en la capa de aplicación, no en la base de datos:

```csharp
// src/Comedor.Application/Services/EntregaService.cs, línea 28
if (request.Raciones > disponibles)
    throw new SaldoInsuficienteException(disponibles, request.Raciones);
```

Un `CHECK` de tabla no puede expresar esta regla porque `disponibles` es la resta de agregados
de varias filas (`produccion` y `entrega`). Por eso RN-02 se evalúa en una transacción.

### 5.4 Comedor.Infrastructure

Implementa los contratos con Npgsql y Dapper:

- `ServicioRepository`: `INSERT ... RETURNING id`, captura de `UniqueViolation` → 409.
- `ProduccionRepository`: `INSERT ... RETURNING id`, captura de `ForeignKeyViolation` → 404.
- `SaldoQuery`: lee `v_saldo_servicio` con Dapper; es la única fuente del saldo.
- `EntregaUnitOfWork`: abre la transacción, bloquea la fila del servicio con
  `SELECT id FROM servicio WHERE id = @id FOR UPDATE`, lee `disponibles` de la vista, inserta
  la entrega y confirma; ante cualquier fallo hace `ROLLBACK`.

```csharp
// src/Comedor.Infrastructure/Repositories/EntregaUnitOfWork.cs, línea 33
const string lockSql = "SELECT id FROM servicio WHERE id = @id FOR UPDATE;";
// ...
// línea 42: el saldo se lee de la vista, dentro de la misma transacción
const string saldoSql = "SELECT disponibles FROM v_saldo_servicio WHERE id = @id;";
```

### 5.5 Comedor.Api

Expone la API REST, sirve la pantalla estática de `wwwroot/` y traduce las excepciones a Problem
Details (RFC 7807). Los errores esperados del dominio se capturan en un middleware y no se
registran como fallos; el manejador de excepciones queda como red de seguridad para el 500.

| Método | Ruta | Historia | Éxito | Errores posibles |
|---|---|---|---|---|
| `POST` | `/api/servicios` | H1 | `201` con saldo 0 | `400`, `409` |
| `GET` | `/api/servicios` | H4 | `200` con la lista | — |
| `GET` | `/api/servicios/{id}/saldo` | H4 | `200` | `404` |
| `POST` | `/api/servicios/{id}/producciones` | H2 | `201` | `400`, `404` |
| `POST` | `/api/servicios/{id}/entregas` | H3 | `201` | `400`, `404`, `409` |

| Situación | HTTP | `Content-Type` | Extras |
|---|---:|---|---|
| Validación RN-03 o cuerpo inválido | 400 | `application/problem+json; charset=utf-8` | `title`, `detail`, `type`, `instance` |
| Servicio inexistente | 404 | `application/problem+json; charset=utf-8` | `detail` con el id |
| Nombre duplicado | 409 | `application/problem+json; charset=utf-8` | `detail` explica el conflicto |
| Saldo insuficiente | 409 | `application/problem+json; charset=utf-8` | `disponibles` y `solicitadas` |
| Fallo inesperado | 500 | `application/problem+json; charset=utf-8` | mensaje genérico, sin detalles internos |

La pantalla `src/Comedor.Api/wwwroot/index.html` tiene cuatro bloques: registrar servicio,
registrar producción, registrar entrega y tabla de saldo derivado. Todos los formularios llaman a
la API real y recargan la tabla después de cada operación.

### 5.6 Modelo de datos y scripts (`database/`)

El modelo aplica el patrón Saldo–Umbral–Alerta: un maestro (`servicio`) y dos eventos
(`produccion` y `entrega`). El saldo es derivado y no existe como columna (RN-01).

| Script | Propósito | Se conecta a |
|---|---|---|
| `00_reset.sql` | Elimina y recrea la base `comedor` si existe. | `postgres` |
| `01_schema.sql` | Crea tablas, restricciones, índices y comentarios. | `comedor` |
| `02_seed.sql` | Carga el dataset dorado con fechas fijas. | `comedor` |
| `03_vistas.sql` | Crea `v_saldo_servicio` y `v_alerta_servicio`. | `comedor` |

Orden de ejecución: `00_reset.sql` → `01_schema.sql` → `02_seed.sql` → `03_vistas.sql`.
`01_schema.sql` y `02_seed.sql` son los dos scripts centrales del modelado; `00_reset.sql` y
`03_vistas.sql` son apoyo para recrear y consultar la base. `01_schema.sql` se ejecuta dentro de
una transacción y es reejecutable: elimina las vistas y las tres tablas del proyecto antes de
crearlas.

#### 5.6.1 Tablas

| Tabla | Columnas | Rol |
|---|---|---|
| `servicio` | `id BIGSERIAL`, `nombre VARCHAR(80)`, `reserva_minima INTEGER NULL` | Maestro |
| `produccion` | `id BIGSERIAL`, `servicio_id BIGINT`, `fecha DATE`, `raciones INTEGER` | Evento que suma |
| `entrega` | `id BIGSERIAL`, `servicio_id BIGINT`, `fecha DATE`, `raciones INTEGER` | Evento que resta |

Relaciones: `servicio 1 — N produccion` y `servicio 1 — N entrega`, ambas con
`FOREIGN KEY ... ON DELETE CASCADE`.

#### 5.6.2 Restricciones e índices

- `servicio.nombre`: `UNIQUE NOT NULL`, `VARCHAR(80)` y `CHECK (btrim(nombre) <> '')`.
- `servicio.reserva_minima`: `NULL` o `>= 0` (`CHECK`); `NULL` significa sin umbral (RN-05).
- `produccion.raciones` y `entrega.raciones`: `> 0` (`CHECK`, RN-03).
- `produccion.fecha` y `entrega.fecha`: `>= DATE '2000-01-01'` (`CHECK`); la fecha futura se
  valida en la aplicación porque `CURRENT_DATE` no es inmutable.
- Claves foráneas a `servicio(id)` con `ON DELETE CASCADE`.
- Índices: `idx_produccion_servicio`, `idx_entrega_servicio`, `idx_produccion_fecha` e
  `idx_entrega_fecha`.
- **No existe una columna `saldo`** en ninguna tabla (RN-01).

RN-02 (rechazo por saldo insuficiente) no puede expresarse como un `CHECK` de tabla porque
depende de la suma de varias filas; se evalúa en una transacción de la capa de aplicación.

#### 5.6.3 Vistas

`v_saldo_servicio` calcula `disponibles = producción − entregas` por servicio, con `COALESCE`
para que un servicio sin eventos aparezca en 0. `v_alerta_servicio` aplica la alerta estricta
(`disponibles < reserva_minima`) y calcula `brecha = reserva_minima − disponibles`; queda
preparada para el Sprint 2.

```sql
-- database/03_vistas.sql (extracto)
CREATE OR REPLACE VIEW v_saldo_servicio AS
SELECT
    s.id,
    s.nombre,
    s.reserva_minima,
    COALESCE(p.total_produccion, 0) - COALESCE(e.total_entrega, 0) AS disponibles
FROM servicio s
LEFT JOIN (
    SELECT servicio_id, SUM(raciones) AS total_produccion
    FROM produccion
    GROUP BY servicio_id
) p ON p.servicio_id = s.id
LEFT JOIN (
    SELECT servicio_id, SUM(raciones) AS total_entrega
    FROM entrega
    GROUP BY servicio_id
) e ON e.servicio_id = s.id;

CREATE OR REPLACE VIEW v_alerta_servicio AS
SELECT id, nombre, reserva_minima, disponibles,
       (reserva_minima - disponibles) AS brecha
FROM v_saldo_servicio
WHERE reserva_minima IS NOT NULL
  AND disponibles < reserva_minima;
```

#### 5.6.4 Semilla reproducible

`02_seed.sql` es reejecutable: hace `TRUNCATE ... RESTART IDENTITY CASCADE` y vuelve a insertar
los tres servicios con fechas fijas (07/12/2026 y 08/12/2026). No usa `CURRENT_DATE`, por lo que
el resultado siempre es `s1 = 6`, `s2 = 10` y `s3 = 25`; los ids quedan estables en 1, 2 y 3.

### 5.7 Modelado UML

El modelado se documenta con 9 diagramas UML. Las fuentes `.puml` están versionadas en
`docs/models-uml/` y las exportaciones PNG en `docs/uml/`. El modelo de datos y los scripts
asociados se describen en la sección 5.6.

Se generan con PlantUML:

```powershell
$jar = 'C:\ruta\a\plantuml.jar'   # ajuste la ruta local del jar
$out = (Resolve-Path 'docs/uml').Path
java -jar $jar -charset UTF-8 -tpng -o $out (Get-ChildItem docs/models-uml/0*.puml).FullName
```

`-o` debe recibir una ruta absoluta; si se pasa una relativa, PlantUML la resuelve respecto de
`docs/models-uml/` y crea una carpeta anidada.

#### 5.7.1 Casos de uso

Fuente: [`01-casos-uso.puml`](docs/models-uml/01-casos-uso.puml). «Calcular brecha» no es un caso
de uso: es un paso interno de CU-06, CU-07 y CU-08. CU-09 está incluido en CU-03.

![Diagrama de casos de uso](docs/uml/01-casos-uso.png)

#### 5.7.2 Clases

Fuente: [`02-clases.puml`](docs/models-uml/02-clases.puml). `Servicio` es el maestro;
`Produccion` y `Entrega` son eventos. El saldo, la alerta y la brecha son derivados.

![Diagrama de clases](docs/uml/02-clases.png)

#### 5.7.3 Objetos

Fuente: [`03-objetos.puml`](docs/models-uml/03-objetos.puml). Instancia del dataset dorado:
s1=6 (alerta, brecha 4), s2=10 (igualdad, sin alerta), s3=25 (`NULL`, sin alerta).

![Diagrama de objetos](docs/uml/03-objetos.png)

#### 5.7.4 Estados

Fuente: [`04-estados.puml`](docs/models-uml/04-estados.puml). Estados derivados del servicio:
sin umbral, normal y en alerta.

![Diagrama de estados](docs/uml/04-estados.png)

#### 5.7.5 Secuencia de registrar entrega

Fuente: [`05-secuencia-registrar-entrega.puml`](docs/models-uml/05-secuencia-registrar-entrega.puml).
Flujo con rechazo 409 y camino alternativo 201, con `FOR UPDATE` y cálculo desde la vista.

![Diagrama de secuencia](docs/uml/05-secuencia-registrar-entrega.png)

#### 5.7.6 Actividades de registrar entrega

Fuente: [`06-actividades-registrar-entrega.puml`](docs/models-uml/06-actividades-registrar-entrega.puml).
Decisión de cantidad inválida (400) y de saldo insuficiente (409) sin alterar el saldo.

![Diagrama de actividades](docs/uml/06-actividades-registrar-entrega.png)

#### 5.7.7 Paquetes

Fuente: [`07-paquetes.puml`](docs/models-uml/07-paquetes.puml). Clean Architecture con cuatro
proyectos y dependencias hacia el dominio.

![Diagrama de paquetes](docs/uml/07-paquetes.png)

#### 5.7.8 Componentes

Fuente: [`08-componentes.puml`](docs/models-uml/08-componentes.puml). Contratos de aplicación,
repositorios Npgsql/Dapper y unidad de trabajo.

![Diagrama de componentes](docs/uml/08-componentes.png)

#### 5.7.9 Despliegue

Fuente: [`09-despliegue.puml`](docs/models-uml/09-despliegue.puml). Navegador → API .NET 10 en
el puerto 5080 → PostgreSQL 18 en el puerto 5433. En desarrollo los tres nodos conviven en el
mismo equipo, separados lógicamente.

![Diagrama de despliegue](docs/uml/09-despliegue.png)

### 5.8 Trazabilidad H1–H4

| Historia | CU | Tabla / vista | Clases principales | Endpoint y pantalla | Regla | Evidencia |
|---|---|---|---|---|---|---|
| H1 | CU-01 | `servicio` | `ServicioService`, `ServicioRepository` | `POST /api/servicios` · bloque 1 | Nombre único, reserva `>= 0` | Verificación local 14/12/2026; `119203c` |
| H2 | CU-02 | `produccion` | `ProduccionService`, `ProduccionRepository` | `POST /api/servicios/{id}/producciones` · bloque 2 | RN-03 | Verificación local 14/12/2026; `119203c` |
| H3 | CU-03 (incluye CU-09) | `entrega`, `servicio` | `EntregaService`, `EntregaUnitOfWork` | `POST /api/servicios/{id}/entregas` · bloque 3 | RN-02, RN-03 | Verificación local: 409 y saldo intacto; `119203c` |
| H4 | CU-04 | `v_saldo_servicio`, `servicio` | `SaldoService`, `SaldoQuery` | `GET /api/servicios`, `GET /api/servicios/{id}/saldo` · bloque 4 | RN-01 | Verificación local: 6/10/25; `8705ef3` y `119203c` |

### 5.9 Contenedores y documentos operativos

Docker no está instalado en el equipo de desarrollo, por lo que el Avance 1 se ejecuta con el
arranque local equivalente: PostgreSQL 18 instalado, `psql` para los scripts y `dotnet run` para
la API. No se versiona un `compose.yaml` sin probar. La pantalla se sirve desde el mismo proceso
de la API, así que no requiere un servidor frontend adicional.

## 6. Arrancar

Requisitos: .NET SDK 10, PostgreSQL 18 con `psql` y una clave para el usuario `postgres`. En
este equipo PostgreSQL escucha en el puerto **5433**; si su instalación usa otro puerto, cambie
`-p 5433` y la cadena de conexión.

### 6.1 Configurar la clave (sin guardarla en el repositorio)

**PowerShell**

```powershell
$env:PGPASSWORD = 'TU_CLAVE'
```

**Bash**

```bash
export PGPASSWORD='TU_CLAVE'
```

### 6.2 Crear la base desde cero

Ejecute los scripts en orden. `00_reset.sql` se conecta a `postgres` y elimina la base `comedor`
si existe; los demás se conectan a `comedor`. Los dos scripts centrales del modelado son
`01_schema.sql` (esquema) y `02_seed.sql` (semilla); `00_reset.sql` y `03_vistas.sql` son apoyo.

**PowerShell**

```powershell
psql -h localhost -p 5433 -U postgres -d postgres -v ON_ERROR_STOP=1 -f database/00_reset.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/01_schema.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/02_seed.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/03_vistas.sql
```

**Bash**

```bash
psql -h localhost -p 5433 -U postgres -d postgres -v ON_ERROR_STOP=1 -f database/00_reset.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/01_schema.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/02_seed.sql
psql -h localhost -p 5433 -U postgres -d comedor -v ON_ERROR_STOP=1 -f database/03_vistas.sql
```

Si `psql` no está en el `PATH` en Windows, agregue
`C:\Program Files\PostgreSQL\18\bin` o invoque `psql.exe` con su ruta completa.

Compruebe el estado dorado:

```sql
SELECT id, nombre, reserva_minima, disponibles
FROM v_saldo_servicio
ORDER BY id;
```

Resultado esperado: `s1 = 6` (reserva 10), `s2 = 10` (reserva 10), `s3 = 25` (reserva `NULL`).

La vista de alertas debe devolver solo `s1`:

```sql
SELECT id, nombre, disponibles, brecha
FROM v_alerta_servicio
ORDER BY brecha DESC, id;
```

Resultado esperado: `s1` con `disponibles = 6` y `brecha = 4`. `s2` no aparece porque la
igualdad no genera alerta (RN-04) y `s3` no aparece porque su umbral es `NULL` (RN-05).

### 6.3 Compilar

```powershell
dotnet restore Comedor.sln
dotnet build Comedor.sln -c Release --nologo
```

El resultado esperado es `0 Advertencia(s)` y `0 Errores`.

### 6.4 Iniciar la API y la pantalla

La cadena de conexión se pasa por variable de entorno. El valor de
`src/Comedor.Api/appsettings.json` es un marcador (`CHANGE_ME`) y no contiene la clave real.

**PowerShell**

```powershell
$env:ConnectionStrings__Comedor = 'Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=TU_CLAVE'
dotnet run --project src/Comedor.Api -c Release --no-build --urls http://localhost:5080
```

**Bash**

```bash
export ConnectionStrings__Comedor='Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=TU_CLAVE'
dotnet run --project src/Comedor.Api -c Release --no-build --urls http://localhost:5080
```

Abra <http://localhost:5080> en el navegador. La API y la pantalla comparten el mismo proceso.

### 6.5 Verificación del modelo

Con la base creada, compruebe que el saldo es derivado y que las restricciones están activas:

```sql
-- No debe existir ninguna columna saldo (0 filas).
SELECT count(*) AS columnas_saldo
FROM information_schema.columns
WHERE table_schema = 'public'
  AND table_name IN ('servicio', 'produccion', 'entrega')
  AND column_name = 'saldo';

-- Restricciones registradas en las tres tablas.
SELECT conname, contype
FROM pg_constraint
WHERE conrelid IN ('servicio'::regclass, 'produccion'::regclass, 'entrega'::regclass)
ORDER BY conname;
```

El esquema rechaza nombres duplicados o vacíos, reservas negativas, raciones menores o iguales a
cero, fechas anteriores al 2000 y claves foráneas inexistentes. La semilla se puede volver a
ejecutar sin duplicar datos.

### 6.6 Volver al estado dorado antes de una demo

Detenga la API con `Ctrl+C`, ejecute de nuevo los cuatro scripts de 6.2 y vuelva a iniciar la API.
Si reinicia la base con la API abierta, el pool de Npgsql puede conservar conexiones a la base
anterior y devolver un 500 en la primera consulta; reiniciar la API lo resuelve.

| Problema | Causa probable | Solución |
|---|---|---|
| El puerto 5080 está ocupado | Otra instancia de la API sigue viva | `Get-NetTCPConnection -LocalPort 5080` y detener el proceso, o usar `--urls http://localhost:5081` |
| `psql` no se reconoce | No está en el `PATH` | Usar la ruta completa o agregar `C:\Program Files\PostgreSQL\18\bin` |
| 500 después de resetear la base | Pool de conexiones inválido | Detener la API, resetear, iniciar de nuevo |
| `dotnet run` usa una URL distinta | `launchSettings.json` o falta `--urls` | Agregar `--urls http://localhost:5080` |
| Docker no está instalado | El equipo no tiene Docker Desktop | Usar el arranque local de esta sección |

## 7. Primer caso funcional

### 7.1 Dataset dorado y cálculo manual

| Servicio | Producción | Entregas | Cálculo | Disponibles | Reserva mínima | Resultado |
|---|---:|---:|---|---:|---:|---|
| s1 | 20 | 14 | 20 − 14 | **6** | 10 | Alerta: `6 < 10`, brecha **4** |
| s2 | 30 | 20 | 30 − 20 | **10** | 10 | Sin alerta: `10 = 10` (RN-04) |
| s3 | 40 | 15 | 40 − 15 | **25** | `NULL` | Sin alerta: sin umbral (RN-05) |

### 7.2 Recorrido en la pantalla

1. **H1:** en «1. Registrar servicio», crear `s4` con reserva `10`. Debe aparecer en la tabla
   con **0 disponibles**. Intentar crear `s1` de nuevo: se rechaza con 409.
2. **H2:** en «2. Registrar producción», elegir `s4`, la fecha de hoy y **10 raciones**. La tabla
   debe mostrar **10 disponibles**.
3. **H3 (rechazo):** en «3. Registrar entrega», elegir `s4`, la fecha de hoy y **11 raciones**.
   Aparece el mensaje de rechazo y el saldo **sigue en 10** (RN-02).
4. **H3 (caso límite):** entregar **10 raciones** a `s4`. Se acepta y el saldo queda en **0**.
5. **H3 (sin negativo):** intentar entregar **1 ración** más. Se rechaza; el saldo sigue en 0.
6. **H4:** la tabla muestra s1=6, s2=10 y s3=25; `s3` aparece con reserva `—` (`NULL`).
7. **H4 sin eventos:** cualquier servicio recién creado aparece con **0**, no con error.

### 7.3 Verificación por API

El rechazo de una entrega de 7 sobre s1 (6 disponibles) debe devolver `409` con
`application/problem+json`:

```bash
curl -i -X POST http://localhost:5080/api/servicios/1/entregas \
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

La misma petición en PowerShell:

```powershell
curl.exe -i -X POST http://localhost:5080/api/servicios/1/entregas `
  -H "Content-Type: application/json" `
  -d "{\"fecha\":\"2026-12-14\",\"raciones\":7}"
```

El caso límite se prueba sobre `s2` (10 disponibles): una entrega de **10** responde `201` y deja
el saldo en 0. Use la fecha del día; una fecha futura responde `400` (RN-03). Después de
cualquier prueba que modifique datos, reinicie la base para demostrar desde 6/10/25.

### 7.4 Verificación de la semilla

La comprobación se hace con las consultas de la sección 6.2: `s1 = 6`, `s2 = 10` y `s3 = 25`.
La vista `v_alerta_servicio` devuelve únicamente `s1` con brecha 4; `s2` no aparece porque la
igualdad no genera alerta (RN-04) y `s3` no aparece porque su umbral es `NULL` (RN-05).

## 8. Pregunta base y Product Goal

**Pregunta base (textual del enunciado P-13):**

> ¿Qué servicios necesitan HOY producir más raciones?

**Objetivo de producto (Product Goal, textual del enunciado P-13):**

> el responsable del comedor sabe qué servicios están por debajo de la reserva mínima, usando
> producción y entregas en una sola base relacional.

El sistema responde la pregunta con el saldo derivado y, en el Sprint 2, con la alerta estricta,
la brecha, el panel ordenado por brecha descendente y el resumen de servicios en alerta y brecha
total. En el Avance 1 se entrega la base verificable de esa decisión: H1–H4.

## 9. Proceso Scrum

Scrum se aplica como **Scrum personal**: el estudiante conmuta los roles de Product Owner,
Scrum Master, Developer y Revisor cruzado, y lo declara. El tablero se llama
`SIS-0321 · Cavero · Comedor escolar`, tiene 4 listas (`Por hacer`, `En curso`, `En revisión`,
`Hecho`), 8 tarjetas H1–H8 con horas en el título y un límite WIP de 3 tarjetas en curso. El
enlace público de Trello se agregará al publicar el tablero; su espejo local es
[`docs/scrum/tablero-trello.md`](docs/scrum/tablero-trello.md).

| Artefacto | Enlace |
|---|---|
| Product Backlog (8 historias con Dado/Cuando/Entonces) | [`docs/scrum/product-backlog.md`](docs/scrum/product-backlog.md) |
| Definition of Done | [`docs/scrum/dod.md`](docs/scrum/dod.md) |
| Planificación del Sprint 1 | [`docs/scrum/sprint-1/planificacion.md`](docs/scrum/sprint-1/planificacion.md) |
| Burndown del Sprint 1 | [`docs/scrum/sprint-1/burndown.md`](docs/scrum/sprint-1/burndown.md) |
| Retrospectiva del Sprint 1 | [`docs/scrum/sprint-1/retrospectiva.md`](docs/scrum/sprint-1/retrospectiva.md) |
| Bitácora e impedimentos | [`docs/scrum/bitacora.md`](docs/scrum/bitacora.md) |
| Acta de revisión cruzada | [`docs/scrum/revisiones/acta-11-12.md`](docs/scrum/revisiones/acta-11-12.md) |
| Tablero Trello (espejo local) | [`docs/scrum/tablero-trello.md`](docs/scrum/tablero-trello.md) |

- **Capacidad:** 24 h disponibles × 0,65 = 15,6 h; compromiso de 15,5 h.
- **Burndown real:** 11/12 restante 11,5 h; 12–13/12 sin sesión (meseta de 11,5 h); 14/12
  restante 0 h.
- **Recorte declarado:** H5–H8 quedan en el Sprint 2; el Avance 1 cierra H1–H4.
- **Revisión cruzada:** el acta está preparada con el guion de verificación, pero **queda
  pendiente la firma de un compañero**. No se declara completa hasta que otra persona reproduzca
  el sistema y firme.
- **Commits:** historial progresivo por incrementos lógicos: `8705ef3` (base), `494dd75`
  (dominio), `f4285a0` (aplicación), `70c5872` (infraestructura), `119203c` (API) y `f6c17d1`
  (UML). El tag del entregable es `v0.1-avance1-borrador`.

## 10. Enlace al video de defensa

**Pendiente de publicación antes del 23/12/2026 en YouTube (no listado) o Drive con acceso
verificado.** El guion cronometrado de 6 minutos se prepara antes de la publicación.

## 11. Declaración de uso de IA

| Campo | Declaración |
|---|---|
| Herramienta | OpenCode con el modelo DeepSeek V4.1 Flash (asistente de IA), usado el 14/12/2026 |
| Propósito | Generar y ajustar el esqueleto .NET 10, los scripts SQL, los diagramas PlantUML y la documentación; revisar errores de compilación, de codificación HTTP y de pruebas |
| Alcance | El estudiante definió el proyecto P-13, las reglas RN-01 a RN-05, el dataset dorado y las decisiones de arquitectura; ejecutó y validó la compilación, la prueba de humo, la concurrencia y la demo. La IA no sustituyó la verificación ni el cálculo manual del indicador, que se explica en la sección 7 |
| Límites | No se copió el proyecto de otro compañero ni se ocultó el uso de la herramienta. El estudiante asume la autoría y debe poder explicar cada línea del código y cada decisión del diseño |

## 12. Licencia

Este proyecto se distribuye bajo la licencia **MIT**. El texto completo está en
[`LICENSE`](LICENSE). Copyright © 2026 Andrés Israel Cavero Aruquipa.
