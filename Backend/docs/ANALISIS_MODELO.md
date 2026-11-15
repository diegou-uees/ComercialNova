# Fase 1 — Análisis del modelo PostgreSQL existente

Fuente: `database/Comercial_Nova_PostgreSQL.sql` y `database/Comercial_Nova_Datos_Prueba.sql` (copias sin modificar de los archivos entregados). Ambos scripts se ejecutaron sin errores sobre PostgreSQL 16 durante el desarrollo.

## 1. Tablas confirmadas (esquema `nova`, 17 tablas + 1 vista)

| Tabla | Clave primaria | Columnas relevantes / restricciones |
|---|---|---|
| `rol` | `rol_id bigint` identity | `nombre` único |
| `usuario` | `usuario_id bigint` | `rol_id` FK, `correo` único, `clave_hash text`, `activo` |
| `parametro` | `clave varchar(80)` (natural) | `valor varchar(200)`; existe solo `RESERVA_MINUTOS = 30` |
| `cliente` | `cliente_id bigint` | `identificacion` única, `activo` |
| `proveedor` | `proveedor_id bigint` | `identificacion` única (nullable) |
| `categoria` | `categoria_id bigint` | `nombre` único |
| `producto` | `producto_id bigint` | `sku` único, `precio numeric(14,2) >= 0`, `activo`, `version` (control optimista) |
| `bodega` | `bodega_id bigint` | `nombre` único, `activa` (femenino, no `activo`) |
| `existencia` | **compuesta** `(producto_id, bodega_id)` | `cantidad_fisica >= 0`, `cantidad_reservada >= 0`, `ck_reserva_no_supera_fisico` |
| `pedido` | `pedido_id bigint` | `estado` con CHECK de 7 valores, `total` **columna generada** (`subtotal + impuesto`) |
| `detalle_pedido` | `detalle_id bigint` | `subtotal` **generado**, `UNIQUE(pedido_id, producto_id)` |
| `reserva_inventario` | `reserva_id bigint` | `detalle_id` único, estados `ACTIVA/CONSUMIDA/LIBERADA/VENCIDA` |
| `pago` | `pago_id bigint` | `pedido_id` único (un pago por pedido), `monto > 0`, `metodo varchar(30)` sin CHECK |
| `factura` | `factura_id bigint` | `pedido_id` único, `numero` único |
| `detalle_factura` | `detalle_factura_id bigint` | `UNIQUE(factura_id, producto_id)` |
| `movimiento_inventario` | `movimiento_id bigint` | tipos `ENTRADA/SALIDA/AJUSTE_POS/AJUSTE_NEG` (Kardex) |
| `auditoria` | `auditoria_id bigint` | `detalle jsonb` |

Vista `v_stock`: `producto_id, sku, nombre, bodega_id, bodega, cantidad_fisica, cantidad_reservada, cantidad_disponible`.

Ninguna tabla usa una columna llamada `id`. Las columnas generadas (`pedido.total`, `detalle_pedido.subtotal`) no se escriben desde la API.

## 2. Funciones confirmadas

| Función | Firma real | Retorno | Estados válidos de entrada |
|---|---|---|---|
| `confirmar_reserva` | `(p_pedido_id bigint)` | `void` | `BORRADOR`, `RESERVA_VENCIDA` |
| `confirmar_pago` | `(p_pedido_id bigint, p_metodo varchar, p_referencia varchar DEFAULT NULL)` | `bigint` (factura_id) | `RESERVADO` con reservas activas, completas y vigentes |
| `entregar_pedido` | `(p_pedido_id bigint, p_usuario_id bigint)` | `void` | `FACTURADO` |
| `cancelar_pedido_no_pagado` | `(p_pedido_id bigint)` | `void` | `BORRADOR`, `RESERVADO`, `RESERVA_VENCIDA` |
| `vencer_reservas` | `(p_limite integer DEFAULT 100)` | `integer` (pedidos vencidos) | `RESERVADO` con reservas expiradas |

Todas bloquean primero `pedido` (`FOR UPDATE`) y después `existencia` en orden de `producto_id`. `vencer_reservas` usa `FOR UPDATE SKIP LOCKED`.

### Errores que lanzan (todos con SQLSTATE `P0001`, verificado)

| Mensaje exacto | Traducción en la API |
|---|---|
| `STOCK_INSUFICIENTE producto {id}, bodega {id}` | 409 `STOCK_INSUFICIENTE` (+ disponible consultado después del rollback) |
| `Pedido inexistente o estado no permite reservar` | 409 `ESTADO_INVALIDO` (la existencia se valida antes → 404) |
| `Pedido sin productos` | 409 `PEDIDO_SIN_PRODUCTOS` |
| `Existen reservas activas` | 409 `RESERVA_ACTIVA_EXISTENTE` |
| `Pedido no esta reservado` | 409 `ESTADO_INVALIDO` |
| `Reserva incompleta o vencida: no cobrar` | 409 `RESERVA_NO_VIGENTE` |
| `Pedido no esta facturado` | 409 `ESTADO_INVALIDO` |
| `Sin reserva activa` | 409 `SIN_RESERVA_ACTIVA` |
| `No se puede cancelar pedido pagado` | 409 `ESTADO_INVALIDO` |
| `Configurar RESERVA_MINUTOS` | 500 `CONFIGURACION` (no es un conflicto) |
| `Inconsistencia de inventario producto {id}` / `Reserva inconsistente` | 500 `INTEGRIDAD_DATOS` (no es un conflicto) |

## 3. Inconsistencias y decisiones pendientes

Ninguna impide implementar. Se tomaron las decisiones indicadas **sin modificar la base de datos**; las que requieren cambios en la BD quedan como propuesta.

1. **Errores identificados solo por texto.** Todas las funciones usan `RAISE EXCEPTION` con el SQLSTATE genérico `P0001`. La API debe clasificar por el texto del mensaje, lo que es frágil: si alguien cambia una tilde, el error pasa a ser 500.
   *Decisión:* traductor centralizado (`TraductorErroresPostgres`) con pruebas unitarias por mensaje; mensajes desconocidos → 500, nunca 409 por defecto.
   *Propuesta para la BD (no aplicada):* usar `RAISE EXCEPTION USING ERRCODE = 'NV001', MESSAGE = ...` con códigos propios.

2. **El error de stock no informa la cantidad disponible.** El requerimiento pide informarla.
   *Decisión:* tras el rollback, la API consulta `existencia` y `detalle_pedido` para devolver producto, SKU, cantidad solicitada y disponible **en ese momento** (puede variar si otra transacción actuó entretanto). Solo se informa el primer producto que falló, porque la función aborta en la primera línea sin stock.

3. **No existe parámetro de impuesto.** El requerimiento pide calcular totales; la BD solo tiene `subtotal` e `impuesto`, y los datos de prueba usan impuesto 0.
   *Decisión:* la API lee la clave opcional `IVA_PORCENTAJE` de `nova.parametro`; si no existe, el impuesto es 0 (comportamiento idéntico a los datos de prueba). Para activarlo, un DBA debe insertar la clave; la API no la crea. `confirmar_reserva` recalcula `subtotal` pero no `impuesto`; como el precio queda congelado en el detalle, el valor no cambia.

4. **`pedido.usuario_id` y `entregar_pedido(p_usuario_id)` exigen un usuario, pero no hay autenticación utilizable.** Los hashes son `REEMPLAZAR_CON_HASH_SEGURO` y el requerimiento prohíbe que el cliente envíe la identidad libremente.
   *Decisión:* la API valida tokens JWT Bearer (no los emite). El `usuario_id` se toma del claim `sub`, y el rol se lee de `nova.usuario`/`nova.rol` (no del token). En desarrollo los tokens se generan con `dotnet user-jwts`. No hay endpoint de login hasta que existan hashes reales: es una fase pendiente explícita.

5. **`detalle_pedido` tiene `UNIQUE(pedido_id, producto_id)`.** Un pedido con el mismo producto en dos líneas fallaría con 23505.
   *Decisión:* se rechaza con 400 en la validación de aplicación (no se fusionan líneas en silencio).

6. **Las funciones no revalidan cliente ni producto activos al reservar.** Si un producto se desactiva entre el registro y la reserva, la reserva procede.
   *Decisión:* la API valida al registrar (también dentro de la transacción de inserción). Se documenta como limitación.

7. **`pago.metodo` es texto libre (sin CHECK).**
   *Decisión:* la API acepta solo `EFECTIVO`, `TARJETA`, `TRANSFERENCIA`.

8. **`pago.monto > 0` y `producto.precio >= 0`.** Un pedido compuesto solo por productos de precio 0 podría reservarse pero nunca pagarse (violación de CHECK 23514).
   *Decisión:* se traduce a 400 y se documenta; no se cambia la BD.

9. **Estado `PAGADO` transitorio.** `confirmar_pago` pasa por `PAGADO` y termina en `FACTURADO` dentro de la misma transacción; ningún lector verá `PAGADO`. No afecta a la API.

10. **Reserva expirada antes de que corra el job.** Si `fecha_vencimiento` pasó pero `vencer_reservas` aún no se ejecutó, el pedido sigue `RESERVADO`: `confirmar_pago` lo rechaza (correcto) y `confirmar_reserva` también (por estado). El pedido queda bloqueado hasta el siguiente ciclo del job (máximo `IntervaloSegundos`).

11. **Bodega inactiva.** El requerimiento no lo menciona, pero `bodega.activa` existe. *Decisión:* se valida al registrar el pedido.

12. **Funciones creadas fuera del `BEGIN/COMMIT` del script.** No es un problema, pero si el script se interrumpe después del `COMMIT` quedan tablas sin funciones. Solo afecta a la instalación.

13. **Datos de prueba con reservas temporales.** `DEMO-02` se reserva al cargar el script y vence a los 30 minutos. Si la API se ejecuta después con el job activo, DEMO-02 pasa a `RESERVA_VENCIDA`. Es el comportamiento esperado, pero conviene saberlo al hacer la demostración.

14. **Un pedido `RESERVA_VENCIDA` no se puede volver a reservar (defecto confirmado).** `confirmar_reserva` acepta el estado `RESERVA_VENCIDA`, pero `reserva_inventario.detalle_id` es `UNIQUE` y la reserva vencida sigue existiendo. Al reintentar, PostgreSQL responde `23505 reserva_inventario_detalle_id_key`. Verificado sobre DEMO-02: el rollback deja el inventario intacto, pero el pedido queda bloqueado en `RESERVA_VENCIDA`.
    *Decisión:* la API traduce ese caso a 409 `RESERVA_NO_RENOVABLE` con instrucción de cancelar y registrar un pedido nuevo. No se modifica la función.
    *Propuesta para la BD (no aplicada, requiere aprobación):*
    ```sql
    ALTER TABLE nova.reserva_inventario DROP CONSTRAINT reserva_inventario_detalle_id_key;
    CREATE UNIQUE INDEX ux_reserva_detalle_activa ON nova.reserva_inventario(detalle_id) WHERE estado = 'ACTIVA';
    ```
    Así se conserva el historial de reservas y se garantiza una sola reserva activa por línea.

## 4. Verificación de concurrencia realizada

Con dos sesiones `psql` independientes sobre los datos de prueba (`DEMO-04` y `DEMO-05`, última unidad de `NOVA-LAP-001` en Bodega Principal):

- La sesión A ejecutó `confirmar_reserva(4)` y mantuvo la transacción abierta.
- La sesión B ejecutó `confirmar_reserva(5)`, quedó esperando el bloqueo de fila y, al confirmar A, falló con `P0001 STOCK_INSUFICIENTE producto 1, bodega 1`.
- Resultado: pedido 4 `RESERVADO`, pedido 5 `BORRADOR`, `cantidad_fisica = 1`, `cantidad_reservada = 1`, disponible 0.

Esto ocurre porque en `READ COMMITTED` el `UPDATE ... WHERE cantidad_fisica - cantidad_reservada >= cantidad` reevalúa la condición sobre la versión confirmada de la fila tras la espera.
