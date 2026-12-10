# Comercial Nova — API REST (prototipo académico)

API REST en ASP.NET Core 8 para administrar productos, clientes, pedidos, reservas de inventario, pagos simulados, facturas internas y entregas. Reutiliza la base PostgreSQL existente (esquema `nova`) y sus funciones transaccionales; no crea ni migra la base.

> Los pagos son simulados y las facturas son documentos internos de demostración, no comprobantes electrónicos autorizados por el SRI. Este prototipo no está listo para producción (ver [Limitaciones](#limitaciones-del-prototipo)).

Antes de usarla, lea el análisis del modelo: [`docs/ANALISIS_MODELO.md`](docs/ANALISIS_MODELO.md). Allí están las 14 inconsistencias detectadas, entre ellas un defecto confirmado: un pedido en `RESERVA_VENCIDA` no se puede volver a reservar.

## Requisitos

| Componente | Versión |
|---|---|
| .NET SDK | 8.0.100 o superior (ver `global.json`) |
| PostgreSQL | 15 o superior (verificado con 16) |
| Visual Studio | 2022 17.8+ o Rider / VS Code con C# Dev Kit |
| Paquetes NuGet | Dapper 2.1.35, Npgsql 8.0.5, Swashbuckle.AspNetCore 6.6.2, Microsoft.AspNetCore.Authentication.JwtBearer 8.0.8, xUnit 2.9.0 |

No se usa Entity Framework Core ni migraciones.

## Arquitectura N-Tier

```mermaid
flowchart TB
    Cliente[Cliente HTTP / Swagger UI]

    subgraph API["ComercialNova.Api (Presentación)"]
        MW[ManejoErroresMiddleware<br/>ProblemDetails]
        SEC[JWT Bearer + políticas por rol]
        CTRL[Controllers]
        WRK[VencimientoReservasWorker<br/>BackgroundService]
    end

    subgraph APP["ComercialNova.Application (Lógica de aplicación)"]
        SRV[Services]
        VAL[Validators]
        DTO[DTOs]
        INT[Interfaces / contratos]
    end

    subgraph DOM["ComercialNova.Domain"]
        ENT[Entities: 17 tablas]
        ENU[Enums + códigos de BD]
    end

    subgraph INF["ComercialNova.Infrastructure (Datos)"]
        DB[BaseDatos<br/>transacciones READ COMMITTED]
        TRAD[TraductorErroresPostgres]
        REPO[Repositories Dapper]
    end

    PG[(PostgreSQL<br/>esquema nova<br/>funciones transaccionales)]

    Cliente --> MW --> SEC --> CTRL --> SRV
    WRK --> SRV
    SRV --> VAL
    SRV --> INT
    SRV --> DOM
    REPO -. implementa .-> INT
    REPO --> DB --> PG
    DB --> TRAD
```

Dependencias entre proyectos:

- `Api` → `Application`, `Infrastructure`
- `Infrastructure` → `Application` (implementa sus interfaces)
- `Application` → `Domain`
- `Domain` → ninguna

| Proyecto | Responsabilidad |
|---|---|
| `ComercialNova.Domain` | Entidades que reflejan las 17 tablas con sus nombres reales, enums de estados y su conversión exacta a los códigos de los `CHECK` de PostgreSQL. Reglas de transición del pedido (`PermiteReservar`, `PermitePagar`, etc.). |
| `ComercialNova.Application` | Casos de uso (`PedidoService`, `CatalogoService`, `InventarioService`, `FacturaService`, `VencimientoReservasService`), validadores, DTO de entrada y salida, contratos de repositorio y excepciones de aplicación con códigos estables. No conoce SQL ni HTTP. |
| `ComercialNova.Infrastructure` | Dapper + Npgsql. `BaseDatos` centraliza conexiones, transacciones explícitas, `lock_timeout` y la traducción de errores de PostgreSQL. Los repositorios solo leen tablas o invocan las funciones existentes; ninguno actualiza `existencia`. |
| `ComercialNova.Api` | Controladores sin SQL ni reglas de negocio, middleware de errores, autenticación JWT y autorización por rol, Swagger, health check y el servicio de vencimiento de reservas. |
| `ComercialNova.Tests` | Pruebas unitarias (sin base) y de integración contra una base PostgreSQL temporal y aislada. |

Organización interna: monolito modular. Cada módulo (catálogo, inventario, pedidos, facturas) tiene su controlador, servicio y repositorio, y comparte la infraestructura de acceso a datos.

## Instalación

### 1. Base de datos

La base ya existe con datos. **La API no la crea ni la modifica.** Para un ambiente nuevo de pruebas:

```bash
createdb comercial_nova
psql -d comercial_nova -v ON_ERROR_STOP=1 -f database/Comercial_Nova_PostgreSQL.sql
psql -d comercial_nova -v ON_ERROR_STOP=1 -f database/Comercial_Nova_Datos_Prueba.sql
```

Se recomienda un usuario de aplicación con permisos mínimos en lugar de `postgres`. El archivo [`docs/permisos_usuario_aplicacion.sql`](docs/permisos_usuario_aplicacion.sql) contiene una propuesta de `GRANT` para que la ejecute un DBA; la API no lo ejecuta. Se probó sobre PostgreSQL 16: con esos permisos el usuario completa el flujo registro → reserva → pago → entrega → cancelación → vencimiento y no puede leer `clave_hash`. Las funciones son `SECURITY INVOKER`, así que el usuario necesita permisos sobre todas las tablas que ellas modifican.

### 2. Cadena de conexión

Nunca escriba la contraseña en `appsettings.json`. En desarrollo use user-secrets:

```bash
cd ComercialNova.Api
dotnet user-secrets set "ConnectionStrings:ComercialNova" "Host=localhost;Port=5432;Database=comercial_nova;Username=comercial_nova_app;Password=<su-clave>"
```

En servidores use la variable de entorno:

```bash
export ConnectionStrings__ComercialNova="Host=...;Database=comercial_nova;Username=...;Password=..."
```

Otras opciones (`appsettings.json`):

| Clave | Por defecto | Uso |
|---|---|---|
| `BaseDatos:LockTimeoutSegundos` | 5 | Espera máxima por un bloqueo de fila; si se supera, 409 `CONCURRENCIA`. |
| `BaseDatos:CommandTimeoutSegundos` | 30 | Timeout de cada comando. |
| `VencimientoReservas:Habilitado` | true | Activa el `BackgroundService`. |
| `VencimientoReservas:IntervaloSegundos` | 60 | Frecuencia de ejecución (mínimo 5). |
| `VencimientoReservas:Limite` | 100 | Valor de `p_limite` por llamada. |
| `VencimientoReservas:MaximoLotesPorCiclo` | 10 | Lotes consecutivos por ciclo si hay más pendientes. |
| `Swagger:Habilitado` | false | Swagger fuera de Development. |

### 3. Autenticación en desarrollo

La API valida tokens JWT Bearer, pero **no los emite**: los hashes de `nova.usuario` son el marcador `REEMPLAZAR_CON_HASH_SEGURO` y no se aceptan como contraseña. El login queda como fase pendiente explícita.

- El claim `sub` del token debe ser el `usuario_id` de `nova.usuario`.
- El rol se lee de `nova.rol` en cada solicitud; los roles que traiga el token se ignoran.
- Si el usuario no existe o está inactivo, la API responde 403.

Para generar tokens locales use la herramienta oficial de .NET (guarda la clave de firma en user-secrets, no en el repositorio):

```bash
cd ComercialNova.Api
dotnet user-jwts create --name 2   # Andrea Torres, VENDEDOR
dotnet user-jwts create --name 4   # Luis Zambrano, BODEGUERO
dotnet user-jwts create --name 1   # Administrador Demo
```

Copie el token y en Swagger use **Authorize** → `Bearer <token>`.

| Política | Roles | Endpoints |
|---|---|---|
| `Ventas` | VENDEDOR, ADMINISTRADOR | crear pedido, reservar |
| `Cobros` | VENDEDOR, ADMINISTRADOR | pagar |
| `Bodega` | BODEGUERO, ADMINISTRADOR | entregar |
| `Cancelacion` | VENDEDOR, ADMINISTRADOR | cancelar |
| (por defecto) | cualquier usuario activo | consultas `GET` |

`/health` es anónimo: comprueba la conexión y que exista `nova.confirmar_reserva(bigint)`.

### 4. Ejecutar

```bash
dotnet restore
dotnet build
dotnet run --project ComercialNova.Api --launch-profile http
```

Swagger: `http://localhost:5080/swagger`. El archivo `ComercialNova.Api/ComercialNova.Api.http` contiene solicitudes listas para Visual Studio.

## Endpoints

| Método | Ruta | Descripción | Respuestas |
|---|---|---|---|
| GET | `/api/productos` | Listar productos. Filtros: `texto`, `categoriaId`, `activo`, `pagina`, `tamanoPagina` | 200, 400 |
| GET | `/api/productos/{id}` | Consultar producto | 200, 404 |
| PUT | `/api/productos/{id}` | Editar nombre, descripción, precio y estado. El cuerpo lleva la `version` leída (control optimista). Rol ADMINISTRADOR o BODEGUERO | 200, 400, 403, 404, 409 `VERSION_DESACTUALIZADA` |
| GET | `/api/clientes` | Listar clientes. Filtros: `texto`, `activo`, paginación | 200, 400 |
| GET | `/api/clientes/{id}` | Consultar cliente | 200, 404 |
| GET | `/api/bodegas` | Listar bodegas. Filtro: `activa` | 200 |
| GET | `/api/inventario` | Vista `v_stock`. Filtros: `productoId`, `bodegaId`, `sku`, `soloDisponibles`, paginación | 200, 400 |
| GET | `/api/inventario/movimientos` | Kardex. Filtros: `productoId`, `bodegaId`, `pedidoId`, `tipo`, `desde`, `hasta`, paginación | 200, 400 |
| POST | `/api/pedidos` | Registrar pedido en `BORRADOR` | 201, 400, 409 |
| GET | `/api/pedidos` | Listar pedidos. Filtros: `estado`, `clienteId`, `bodegaId`, `desde`, `hasta`, paginación | 200, 400 |
| GET | `/api/pedidos/{id}` | Pedido con detalle, reservas, pago y factura | 200, 404 |
| POST | `/api/pedidos/{id}/reservar` | `nova.confirmar_reserva` | 200, 404, 409 |
| POST | `/api/pedidos/{id}/pagar` | `nova.confirmar_pago`; devuelve la factura | 200, 400, 404, 409 |
| POST | `/api/pedidos/{id}/entregar` | `nova.entregar_pedido` | 200, 404, 409 |
| POST | `/api/pedidos/{id}/cancelar` | `nova.cancelar_pedido_no_pagado` | 200, 404, 409 |
| GET | `/api/facturas/{id}` | Consultar factura | 200, 404 |
| GET | `/api/facturas/pedido/{pedidoId}` | Factura de un pedido | 200, 404 |
| GET | `/health` | Estado de PostgreSQL (anónimo) | 200, 503 |

Todos los endpoints `/api` responden 401 sin token y 403 si el rol no corresponde.

Ejemplos completos de solicitudes y respuestas: [`docs/EJEMPLOS_API.md`](docs/EJEMPLOS_API.md).

### Formato de errores

Todos los errores son `application/problem+json` (RFC 7807) con un `codigo` estable y un `traceId`:

| HTTP | Códigos |
|---|---|
| 400 | `VALIDACION` |
| 401 | `NO_AUTENTICADO` |
| 404 | `NO_ENCONTRADO` |
| 409 | `STOCK_INSUFICIENTE`, `ESTADO_INVALIDO`, `RESERVA_NO_VIGENTE`, `RESERVA_NO_RENOVABLE`, `SIN_RESERVA_ACTIVA`, `RESERVA_ACTIVA_EXISTENTE`, `PEDIDO_SIN_PRODUCTOS`, `PRODUCTO_INACTIVO`, `DATOS_INACTIVOS`, `CONCURRENCIA`, `DUPLICADO` |
| 500 | `INTEGRIDAD_DATOS`, `CONFIGURACION`, `ERROR_INTERNO` (mensaje genérico, sin SQL ni datos de conexión) |
| 503 | `SERVICIO_NO_DISPONIBLE` |

Las funciones PostgreSQL lanzan todos sus errores con SQLSTATE `P0001`. `TraductorErroresPostgres` los clasifica por el texto exacto del mensaje; un mensaje desconocido se registra como 500, nunca como 409.

## Reglas de negocio implementadas

**Registro.** Se valida la forma (cantidades positivas, al menos una línea, sin productos repetidos por el `UNIQUE(pedido_id, producto_id)`), que cliente y bodega existan y estén activos, y que los productos existan y estén activos. En una sola transacción se insertan la cabecera, el detalle con precio y nombre copiados de `nova.producto` en ese instante, los totales y la auditoría. El cliente nunca envía precios. El impuesto usa la clave opcional `IVA_PORCENTAJE` de `nova.parametro`; si no existe, como en el script original, vale 0. Registrar no reserva inventario.

**Reserva, pago, entrega, cancelación y vencimiento.** Se ejecutan exclusivamente mediante las funciones existentes, cada una en una transacción explícita junto con su registro en `nova.auditoria`. Antes de invocarlas, el servicio valida el estado del pedido para dar un mensaje claro; la decisión final la toma la función bajo bloqueo.

**Stock insuficiente.** La función aborta y PostgreSQL revierte todo. Después del rollback, la API consulta el disponible actual del primer producto que falló y lo informa con el SKU y la cantidad solicitada. El pedido queda en `BORRADOR` para revisión.

## Control de concurrencia

1. **Bloqueos pesimistas en las funciones.** Todas bloquean primero la fila de `pedido` (`FOR UPDATE`) y luego las filas de `existencia` en orden de `producto_id`. Ese orden fijo evita interbloqueos entre dos pedidos que comparten productos.
2. **Reserva condicional.** `confirmar_reserva` ejecuta `UPDATE existencia ... WHERE cantidad_fisica - cantidad_reservada >= cantidad`. Si dos transacciones compiten por la última unidad, la segunda espera el bloqueo de fila. En `READ COMMITTED` (el nivel que usa la API a propósito), al liberarse el bloqueo PostgreSQL reevalúa la condición sobre la versión confirmada; ya no se cumple, el `UPDATE` no afecta filas y la función lanza `STOCK_INSUFICIENTE`.
3. **Restricciones como última barrera.** `CHECK (cantidad_reservada <= cantidad_fisica)` y los `CHECK >= 0` impiden existencias negativas aunque fallara la lógica.
4. **Esperas acotadas.** Cada transacción fija `lock_timeout` (5 s por defecto). Un bloqueo prolongado, un interbloqueo (40P01) o un fallo de serialización (40001) se devuelven como 409 `CONCURRENCIA`, que el cliente puede reintentar.
5. **Vencimiento con varias instancias.** `vencer_reservas` selecciona pedidos con `FOR UPDATE SKIP LOCKED`. Si dos instancias de la API ejecutan el job a la vez, cada una toma pedidos distintos y ninguna espera ni duplica trabajo. Un pedido que se está pagando en ese momento está bloqueado y se omite hasta el siguiente ciclo.
6. **Control optimista en la edición de productos.** `PUT /api/productos/{id}` recibe la `version` que el usuario leyó y ejecuta `UPDATE ... SET version = version + 1 WHERE producto_id = @id AND version = @version`. Si otro empleado guardó antes, el `UPDATE` no afecta filas y la API responde 409 `VERSION_DESACTUALIZADA` con la versión actual; nada se sobrescribe. Si los dos guardan en el mismo instante, el segundo espera el bloqueo de fila y, en `READ COMMITTED`, reevalúa la condición sobre la versión ya confirmada. El frontend muestra el aviso y ofrece cargar la versión actual.

Verificado sobre PostgreSQL 16 con los datos de prueba (DEMO-04 y DEMO-05 contra la única `NOVA-LAP-001` de Bodega Principal): una sesión reserva, la otra espera y falla con `STOCK_INSUFICIENTE`; queda `cantidad_fisica = 1`, `cantidad_reservada = 1`, disponible 0.

## Pruebas

```bash
dotnet test                                    # unitarias; las de integración se omiten
```

Con Docker, sin instalar .NET ni PostgreSQL (desde la raíz del repositorio):

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas
docker compose -f docker-compose.pruebas.yml down -v
```

Para las de integración con un PostgreSQL propio, defina una conexión a un servidor de pruebas con un usuario que tenga `CREATEDB`:

```bash
export COMERCIALNOVA_TEST_ADMIN_CONNECTION="Host=localhost;Port=5432;Username=cn_tester;Password=<clave>;Database=postgres"
dotnet test
```

Cómo se garantiza el aislamiento:

- Las pruebas no leen `ConnectionStrings:ComercialNova` ni user-secrets.
- Crean una base plantilla `cn_it_tpl_<guid>` ejecutando los dos scripts originales de `database/`, y una copia `cn_it_<guid>` por prueba (`CREATE DATABASE ... TEMPLATE`).
- Al terminar, eliminan solo bases con prefijo `cn_it_`. Nunca tocan otras bases del servidor.
- Aun así, use un servidor o instancia de pruebas, no el de los datos de trabajo.

| # | Escenario | Prueba |
|---|---|---|
| 1 | Registrar pedido válido | `FlujoPedidoTests.Registra_pedido_valido_en_borrador_con_precios_de_la_base`, `PedidoServiceTests` |
| 2 | Rechazar cantidades inválidas | `CrearPedidoValidatorTests`, `FlujoPedidoTests.Rechaza_pedido_con_cantidad_invalida...`, `ApiHttpTests.Cantidad_invalida_responde_400...` |
| 3 | Reserva con stock | `FlujoPedidoTests.Confirma_reserva_con_stock_suficiente` |
| 4 | Reserva sin stock | `FlujoPedidoTests.Rechaza_reserva_sin_stock_sin_modificar_parcialmente...`, `ApiHttpTests.Reserva_sin_stock_responde_409...` |
| 5 | Pago de pedido reservado | `FlujoPedidoTests.Confirma_pago_de_pedido_reservado` |
| 6 | Impedir pago sin reserva vigente | `FlujoPedidoTests.Impide_pagar_pedido_sin_reserva`, `...con_reserva_vencida` |
| 7 | Factura correcta | `FlujoPedidoTests.Genera_factura_interna_coherente_con_el_pedido` |
| 8 | Entrega actualiza stock físico | `FlujoPedidoTests.Entrega_descuenta_stock_fisico_y_consume_reservas` |
| 9 | Entrega registra Kardex | `FlujoPedidoTests.Entrega_registra_salida_en_kardex` |
| 10 | Cancelar y liberar reservas | `FlujoPedidoTests.Cancela_pedido_y_libera_reservas_sin_tocar_fisico` |
| 11 | Vencer reserva pendiente | `FlujoPedidoTests.Vence_reserva_pendiente_de_pago_y_libera_stock`, `PedidoServiceTests.Vencimiento_procesa_lotes...` |
| 12 | Última unidad desde dos conexiones | `ConcurrenciaReservaTests` (versión determinista con dos conexiones y versión simultánea por la capa de aplicación) |
| 13 | Veinte vendedores piden la última unidad a la vez | `VeinteVendedoresTests`: una reserva, 19 `STOCK_INSUFICIENTE`, disponible 0 |
| 14 | Dos empleados editan el mismo producto | `ConcurrenciaProductoTests`: en secuencia y en simultáneo, uno guarda y el otro recibe `VERSION_DESACTUALIZADA` |

Otras: `TraductorErroresPostgresTests` (cada mensaje de las funciones), `FabricaProblemasTests` (códigos HTTP y ocultamiento de detalles internos), `DominioPedidoTests`, `ApiHttpTests` (401, 403 por rol, 404, flujo pago→entrega y edición de producto con 409 por HTTP), `EdicionProductoTests` (validación y 409 de versión).

### Estado de verificación de esta entrega

El entorno donde se generó la solución no tenía acceso a NuGet. Por eso:

| Verificación | Resultado |
|---|---|
| Scripts SQL originales cargados en PostgreSQL 16 | Ejecutados sin errores |
| Las 39 sentencias SQL de los repositorios, extraídas del código y ejecutadas contra el esquema real | Sin errores |
| Flujo crear → reserva fallida con rollback → pago → factura → entrega → Kardex, y carrera por la última unidad | Ejecutado en PostgreSQL; resultados coinciden con lo que afirman las pruebas |
| Compilación de las 5 capas (nullable activo, advertencias como errores) | Correcta, **contra sustitutos de las firmas** de Dapper, Npgsql, Swashbuckle, JwtBearer y xUnit |
| 49 casos unitarios (validadores, servicio, dominio, traductor de errores, ProblemDetails) | Ejecutados y aprobados con un ejecutor propio |
| `dotnet build` / `dotnet test` con los paquetes reales, en Docker con PostgreSQL 18 (`docker-compose.pruebas.yml`) | 102 pruebas aprobadas, incluidas las de integración y HTTP (2026-12-10) |

## Limitaciones del prototipo

- **Sin login.** La API valida JWT pero no los emite. Hace falta un proveedor de identidad o un endpoint de login con hashes reales (por ejemplo, PBKDF2 o Argon2) antes de cualquier uso fuera del laboratorio.
- **Pagos simulados** y monto siempre igual al total del pedido. No hay pasarela, reembolsos ni anulación de pagos.
- **Factura interna**, numerada `INT-<pedido_id>`. No es comprobante electrónico SRI: no hay clave de acceso, firma ni establecimiento/punto de emisión.
- **Impuesto en 0** mientras no exista `IVA_PORCENTAJE` en `nova.parametro`. Cuando se active, el cálculo es por pedido completo, sin tarifas por producto ni redondeo por línea.
- **Un pedido vencido no se puede volver a reservar** por el `UNIQUE(detalle_id)` de `reserva_inventario` (ver análisis, punto 14). La API lo informa con `RESERVA_NO_RENOVABLE`; la corrección requiere cambiar la BD.
- **Ventana de vencimiento.** Una reserva expirada sigue contando como reservada hasta que corre el job (máximo `IntervaloSegundos`). El pago se rechaza correctamente durante esa ventana.
- **Errores por texto.** Si alguien edita los mensajes `RAISE EXCEPTION`, la clasificación deja de funcionar y esos errores pasan a 500.
- **Stock insuficiente informa un solo producto**, el primero en el que falla la función.
- **Del catálogo solo se editan productos** (nombre, descripción, precio y estado). No se crean productos ni se administran clientes, proveedores ni bodegas.
- **Sin caché** de usuarios: cada solicitud autenticada consulta `nova.usuario`.
- **Sin límites de tasa, CORS ni HTTPS obligatorio** configurados.
