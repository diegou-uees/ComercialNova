# Fase 1 — Contrato real del backend y dependencias pendientes

Fuente: código de `ComercialNova.Api` (controladores), `ComercialNova.Application/DTOs`, `Program.cs` y `FabricaProblemas`.
El documento OpenAPI (`/swagger/v1/swagger.json`) **no se pudo descargar**: en el entorno donde se generó el frontend no fue posible ejecutar la API (sin acceso a NuGet). Las interfaces TypeScript de `src/app/core/models/api.models.ts` se escribieron campo por campo a partir de los DTO de C#. Cuando la API esté en ejecución, conviene contrastarlas con el Swagger (ver README).

## Convenciones de serialización confirmadas

| Aspecto | Comportamiento del backend |
|---|---|
| Nombres JSON | camelCase (System.Text.Json, configuración web por defecto) |
| Enums | Texto en MAYÚSCULAS con guion bajo (`UpperSnakeCaseNamingPolicy`): `EFECTIVO`, `RESERVA_VENCIDA` |
| Estados de pedido, reserva y Kardex | Texto exacto de los `CHECK` de PostgreSQL |
| Fechas | `DateTime` UTC serializado con `Z` |
| Montos | Números JSON (`decimal`) |
| Paginación | `{ items, pagina, tamanoPagina, totalRegistros, totalPaginas }`, `tamanoPagina` máximo 100 |
| Errores | `application/problem+json` con `codigo`, `traceId`; validación con `errors`; stock con `producto` |
| Autenticación | JWT Bearer; `sub` = `usuario_id`; rol leído de la BD; la API no emite tokens |
| CORS | No configurado: en desarrollo se usa el proxy de `ng serve` (`proxy.conf.json`) |

## Endpoints disponibles y uso en el frontend

| Endpoint | Pantallas |
|---|---|
| `GET /api/productos` (`texto`, `categoriaId`, `activo`, paginación) | Catálogo, búsqueda en registro de pedido, dashboard |
| `GET /api/productos/{id}` | Ficha de producto |
| `GET /api/clientes` (`texto`, `activo`, paginación) | Listado de clientes, selector en registro de pedido |
| `GET /api/clientes/{id}` | Ficha de cliente |
| `GET /api/bodegas` (`activa`) | Selectores de bodega, filtros |
| `GET /api/inventario` (`productoId`, `bodegaId`, `sku`, `soloDisponibles`, paginación) | Existencias, catálogo, ficha de producto, detalle de pedido, dashboard |
| `GET /api/inventario/movimientos` (`productoId`, `bodegaId`, `pedidoId`, `tipo`, `desde`, `hasta`, paginación) | Kardex, ficha de producto, dashboard |
| `POST /api/pedidos` | Registrar pedido |
| `GET /api/pedidos` (`estado`, `clienteId`, `bodegaId`, `desde`, `hasta`, paginación) | Pedidos, pagos, entregas, reservas, dashboard, historial de cliente |
| `GET /api/pedidos/{id}` | Detalle de pedido (detalle, reservas, pago, `facturaId`) |
| `POST /api/pedidos/{id}/reservar` | Confirmar reserva |
| `POST /api/pedidos/{id}/pagar` (`metodo`, `referencia`) → `FacturaDto` | Confirmar pago |
| `POST /api/pedidos/{id}/entregar` | Confirmar entrega |
| `POST /api/pedidos/{id}/cancelar` | Cancelar pedido |
| `GET /api/facturas/{id}`, `GET /api/facturas/pedido/{pedidoId}` | Consulta de factura |
| `GET /health` (anónimo) | Indicador de conexión en Configuración |

## Diferencias entre el requerimiento del frontend y el backend

1. **Estado `PAGADO`.** El flujo pedido dice `BORRADOR → RESERVADO → PAGADO → ENTREGADO`, pero `nova.confirmar_pago` pasa por `PAGADO` y termina en `FACTURADO` dentro de la misma transacción. Ningún cliente verá `PAGADO`. La línea de tiempo usa los estados reales: `BORRADOR → RESERVADO → FACTURADO (pagado y facturado) → ENTREGADO`.
2. **Pedido no editable.** No hay `PUT /api/pedidos/{id}`. Ante stock insuficiente, la interfaz ofrece cancelar el pedido o **crear un pedido nuevo con las mismas líneas** para ajustar cantidades; no modifica el original.
3. **Reserva vencida no renovable.** `confirmar_reserva` acepta `RESERVA_VENCIDA`, pero el `UNIQUE(detalle_id)` de `reserva_inventario` lo impide (defecto documentado en el backend, código `RESERVA_NO_RENOVABLE`). La interfaz deshabilita esa acción y ofrece el mismo camino del punto 2. Se controla con `permitirRenovarReservaVencida` en los entornos, para activarla si se corrige la BD.
4. **"Tipo de cliente".** El modelo solo tiene `tipoIdentificacion` (`CEDULA`, `RUC`). Se muestra como tal; no se inventa una clasificación de clientes.
5. **"El botón de pago solo se habilita cuando el backend confirme".** No hay endpoint de verificación previa. La pantalla consulta el pedido al servidor justo antes de habilitar el botón (estado `RESERVADO` y reservas `ACTIVA` con vencimiento futuro según la fecha del servidor). La decisión definitiva sigue siendo `POST /pagar`, que rechaza con 409 `RESERVA_NO_VIGENTE`.
6. **Ordenamiento.** La API no acepta parámetros de orden. Las tablas paginadas en el servidor ordenan solo la página visible; se indica en la interfaz.

## Dependencias pendientes (endpoints que no existen)

| Necesidad | Endpoint sugerido | Estado en el frontend |
|---|---|---|
| Inicio de sesión | `POST /api/auth/login` | Formulario diseñado y validado; al enviarlo informa que el endpoint no existe. En desarrollo se acepta un token real de `dotnet user-jwts`, verificado contra la API antes de guardarlo. |
| Usuario actual (nombre y rol) | `GET /api/sesion` | Se muestra `Usuario #<sub>` del token. Los botones no se ocultan por rol: el backend responde 403 y la interfaz lo explica. |
| Usuarios y roles | `GET /api/usuarios`, `GET /api/roles` | Pantalla preparada con interfaz provisional; no consume datos. |
| Parámetros | `GET /api/parametros`, `PUT /api/parametros/{clave}` | Pantalla preparada; muestra la duración observada de la última reserva consultada, rotulada como dato derivado. |
| Listado global de reservas | `GET /api/inventario/reservas` | Vista compuesta: lista pedidos y consulta su detalle (N+1 solicitudes, con tope configurable). |
| Indicadores agregados (ventas, pendientes) | `GET /api/dashboard/resumen` | El dashboard calcula a partir de listados paginados con un tope de páginas; lo indica cuando el tope trunca datos. |
| Categorías | `GET /api/categorias` | El filtro se arma con las categorías presentes en los productos. |
| Edición de clientes y productos | `PUT /api/clientes/{id}`, etc. | Solo consulta. |
