# Comercial Nova — Frontend Angular

Aplicación web del sistema de gestión comercial Comercial Nova (prototipo académico). Consume la API REST
`ComercialNova.Api` (ASP.NET Core 8 + PostgreSQL). Los pagos son simulados y las facturas son documentos internos
sin validez tributaria (no son comprobantes electrónicos del SRI).

Antes de usarla, revise [`docs/CONTRATO_API.md`](docs/CONTRATO_API.md): contrato real de la API, diferencias con el
requerimiento y dependencias pendientes (login, sesión, usuarios, parámetros, reservas globales, agregados).

## Tecnología

| Componente | Versión |
|---|---|
| Angular | 20.3 (componentes standalone, sin NgModules propios) |
| TypeScript | 5.9, modo estricto (`strict`, plantillas estrictas) |
| Angular Material / CDK | 20.2 (tema Material 3 con colores de Comercial Nova) |
| Estado | Signals para estado local y derivado; RxJS para HTTP |
| Formularios | Reactive Forms con validadores propios |
| Gráficos | Chart.js 4 (solo en el dashboard) |
| Pruebas | Jasmine + Karma con Chrome sin interfaz y `HttpTestingController` |
| Requisitos | Node.js 20.19+ o 22.12+, npm 10, Chrome para pruebas |

Las fuentes (Roboto) y los íconos (Material Icons) se instalan como paquetes npm: la aplicación no depende de CDN externos.

## Instalación y ejecución con la API

```bash
npm install
npm start          # ng serve en http://localhost:4200
```

En desarrollo, `ng serve` reenvía `/api` y `/health` a `http://localhost:5080` (`proxy.conf.json`), porque la API
no tiene CORS configurado. Inicie primero la API:

```bash
cd ../ComercialNova
dotnet run --project ComercialNova.Api --launch-profile http
```

### Acceso en desarrollo

La API valida JWT pero **no tiene endpoint de login**. La pantalla de inicio de sesión está diseñada y valida sus
campos, pero al enviarla informa la dependencia pendiente: no crea ninguna sesión.

Solo en desarrollo (`permitirTokenDesarrollo: true`) se puede usar un token real generado por la herramienta oficial de .NET:

```bash
cd ../ComercialNova/ComercialNova.Api
dotnet user-jwts create --name 2   # 2 = usuario_id de Andrea Torres (VENDEDOR)
dotnet user-jwts create --name 4   # 4 = Luis Zambrano (BODEGUERO)
```

En el login, abra **Acceso de desarrollo con token JWT** y pegue el token. Antes de guardarlo, la aplicación lo
verifica contra la API (`GET /api/bodegas`): un 401 indica token rechazado y un 403, usuario inexistente o inactivo.
El token se guarda en `sessionStorage` y se borra al cerrar la pestaña. En producción esta opción no existe.

### Entornos

| Archivo | Uso |
|---|---|
| `src/environments/environment.development.ts` | `ng serve` / `ng build --configuration development` |
| `src/environments/environment.ts` | `ng build` (producción) |

`apiUrl` vacío significa misma origen. En producción, publique el frontend detrás del mismo dominio que la API
(proxy inverso) o asigne la URL de la API en el pipeline. Ningún componente contiene URLs.

Otros valores: umbral de stock bajo, ventana de alerta de vencimiento, topes de consulta del dashboard y de la vista
de reservas, zona horaria y `permitirRenovarReservaVencida` (desactivado porque el backend no lo admite).

```bash
npm run build      # dist/comercial-nova-web/browser
```

## Arquitectura del frontend

```text
src/app/
├── core/          auth (sesión JWT, login), guards, interceptors (token, carga, errores),
│                  layout (menú lateral colapsable, barra superior, migas), models (contratos), services
├── shared/        componentes (estado, cantidades de stock, línea de tiempo, problema de stock,
│                  diálogo de confirmación, errores, dependencia pendiente), directives, pipes, validators
├── features/      dashboard, clientes, productos, inventario, pedidos, pagos, facturacion,
│                  entregas, usuarios, configuracion, errores   (cada uno con rutas perezosas y su servicio)
├── testing/       datos y proveedores de prueba
├── app.routes.ts  app.config.ts  app.component.ts
```

- **Contratos.** `core/models/api.models.ts` transcribe los DTO de C#; `pendientes.models.ts` contiene interfaces
  **provisionales**, marcadas así, para endpoints que no existen.
- **Servicios HTTP** tipados por funcionalidad (`PedidosService`, `InventarioService`, etc.). Solo consultan o invocan
  la API: ningún servicio calcula ni modifica existencias.
- **Interceptores.** Token Bearer solo hacia la API; barra de carga global; normalización de errores a `ErrorApi`.
- **Diseño.** Un único sistema de variables CSS (`styles.scss`): azul oscuro, blanco y gris; verde para operaciones
  confirmadas, ámbar para advertencias y rojo para errores o bloqueos. Todos los módulos lo usan.

## Pantallas

| # | Pantalla | Ruta | Endpoints |
|---|---|---|---|
| 1 | Inicio de sesión | `/login` | Pendiente; token de desarrollo verificado con `GET /api/bodegas` |
| 2 | Dashboard | `/dashboard` | productos, pedidos, inventario, movimientos |
| 3 | Clientes | `/clientes` | `GET /api/clientes` |
| 4 | Ficha de cliente + historial | `/clientes/:id` | `GET /api/clientes/{id}`, `GET /api/pedidos?clienteId=` |
| 5 | Catálogo | `/productos` | `GET /api/productos`, `GET /api/inventario` |
| 6 | Ficha de producto | `/productos/:id` | producto, existencias por bodega, movimientos |
| 7 | Existencias | `/inventario/existencias` | `GET /api/inventario` (vista `v_stock`) |
| 8 | Reservas | `/inventario/reservas` | Vista compuesta con `GET /api/pedidos` + `GET /api/pedidos/{id}` |
| 9 | Kardex (solo lectura) | `/inventario/kardex` | `GET /api/inventario/movimientos` |
| 10 | Pedidos | `/pedidos` | `GET /api/pedidos` |
| 11 | Registrar pedido | `/pedidos/nuevo` | `POST /api/pedidos` |
| 12–13 | Detalle y confirmación de reserva | `/pedidos/:id` | `GET /api/pedidos/{id}`, `POST …/reservar`, `…/entregar`, `…/cancelar` |
| 14 | Confirmar pago | `/pagos`, `/pagos/:id` | `POST /api/pedidos/{id}/pagar` |
| 15 | Factura imprimible | `/facturas`, `/facturas/:id`, `/facturas/pedido/:id` | `GET /api/facturas/...` |
| 16 | Entregas | `/entregas` | `GET /api/pedidos?estado=FACTURADO`, `POST …/entregar` |
| 17 | Usuarios y roles | `/admin/usuarios` | Pendiente (pantalla preparada, sin datos simulados) |
| 18 | Parámetros | `/admin/configuracion` | Pendiente; muestra `/health` y la duración observada de una reserva |
| — | Acceso denegado / no encontrado | `/acceso-denegado`, `**` | — |

### Estados del pedido

Se usan exactamente los estados del backend: `BORRADOR`, `RESERVADO`, `RESERVA_VENCIDA`, `PAGADO`, `FACTURADO`,
`ENTREGADO` y `CANCELADO`. La línea de tiempo muestra **BORRADOR → RESERVADO → pagado y facturado (FACTURADO) →
ENTREGADO**, porque `nova.confirmar_pago` pasa por `PAGADO` y termina en `FACTURADO` en la misma transacción. Los
flujos alternativos (cancelación y reserva vencida) se muestran como pasos interrumpidos. Un rechazo por falta de
stock no crea estados: el pedido sigue en `BORRADOR` y la interfaz muestra el resultado de la operación.

## Concurrencia: dos vendedores, una laptop

1. El disponible en pantalla es solo informativo y siempre se rotula así. Angular no calcula reservas.
2. **Confirmar reserva** abre un diálogo y envía un único `POST /api/pedidos/{id}/reservar`. Mientras espera, la
   señal `procesando` deshabilita todas las acciones del pedido y la directiva `cnOcupado` marca el botón con
   `aria-busy`. Un segundo clic no genera otra solicitud (cubierto por pruebas).
3. Si el servidor responde 409 `STOCK_INSUFICIENTE`, se muestra el producto, la cantidad solicitada y la disponible
   según la API. El pedido no se modifica y el pago queda deshabilitado. Se ofrecen dos salidas: crear un pedido
   nuevo con las mismas líneas o cancelar este.
4. Tras cualquier resultado, se vuelven a consultar el pedido y las existencias reales.
5. Ningún POST se reintenta automáticamente: ni reserva, ni pago, ni entrega.
6. El pago se habilita solo si el pedido, consultado en ese momento, está `RESERVADO` con reservas activas, completas
   y no vencidas. El servidor vuelve a validarlo y responde 409 `RESERVA_NO_VIGENTE` si ya no lo está.

## Manejo de errores

| HTTP | Tratamiento |
|---|---|
| 0 | Notificación "No se pudo conectar con el servidor". |
| 400 | Errores llevados a los campos (`Lineas[0].Cantidad`) o a un resumen; el formulario conserva los datos. |
| 401 | Se cierra la sesión y se vuelve al login con `returnUrl`. |
| 403 | Notificación y mensaje en línea "operación no permitida para su rol". |
| 404 | Panel "no encontrado" en la pantalla. |
| 409 | Mensaje del servidor según `codigo` (`STOCK_INSUFICIENTE`, `RESERVA_NO_VIGENTE`, `ESTADO_INVALIDO`…). |
| 5xx | Mensaje genérico con la referencia `traceId`; nunca se muestra el detalle técnico. |

## Pruebas

```bash
npm test                                                    # interactivo
npx ng test --watch=false --browsers=ChromeHeadlessCI       # CI / contenedores
```

**Resultado de la ejecución en esta entrega: 44 de 44 pruebas aprobadas** (Chrome 153 sin interfaz).

| # | Escenario requerido | Prueba |
|---|---|---|
| 1 | Registro de pedido | `pedido-nuevo.component.spec.ts`: envía solo producto y cantidad, sin precios, y navega al detalle |
| 2 | Validaciones del formulario | cantidades 0, negativas, decimales y > 10 000; cliente obligatorio; sin líneas; producto repetido; errores 400 del servidor |
| 3 | Consulta de existencias | `existencias.component.spec.ts`: columnas físico, reservado y disponible; filtro `soloDisponibles` |
| 4 | Confirmación de reserva | `pedido-detalle.component.spec.ts`: un solo POST con doble clic; estado `RESERVADO` y vencimiento |
| 5 | Stock insuficiente | 409 con producto, solicitado y disponible; sin pago; sin reintento |
| 6 | Pago de pedido reservado | `pago-confirmar.component.spec.ts`: cuerpo `{metodo, referencia}`, factura generada |
| 7 | Bloqueo de pago sin reserva | Botón deshabilitado con `BORRADOR` y con reserva vencida; 409 `RESERVA_NO_VIGENTE` |
| 8 | Consulta de factura | `factura-detalle.component.spec.ts`: datos, líneas, impuestos, aviso de documento interno, 404 |
| 9 | Confirmación de entrega | `pedido-detalle` y `entregas.component.spec.ts`: POST, stock reconsultado, enlace al Kardex |
| 10 | Actualización visual del inventario | Disponible 1 → 0 tras reservar; "Actualizar" en existencias |
| 11 | Errores HTTP | `error.interceptor.spec.ts`: 0, 400, 401, 403, 404, 409, 500 y 503; sin reintento de POST |
| 12 | Navegación y rutas | `app.routes.spec.ts`: guard, `returnUrl`, carga perezosa, 404 y migas de pan |

Además: servicios (`PedidosService`, paginación), reglas de pago, lectura de JWT y cálculo de ventas.

## Evidencias

| Verificación | Resultado |
|---|---|
| `ng build` (producción, presupuestos activos) | Sin errores ni advertencias. Inicial 826 kB (200 kB transferidos) |
| `ng test` | 44 de 44 aprobadas |
| Auditoría `axe-core` (WCAG 2.0/2.1 A y AA) en 12 pantallas | 0 reglas incumplidas, tras corregir el nombre accesible del botón de usuario |
| Capturas (`docs/capturas`) | 13 pantallas, incluida la vista móvil (390 px) |
| Integración contra la API ASP.NET Core en ejecución | **No verificada**: la API no pudo compilarse en el entorno de generación (sin NuGet) |

Las capturas y la auditoría de accesibilidad se hicieron con un **servidor de maqueta** (`tools/maqueta`), rotulado
en cada pantalla. Sirve el build de producción y responde con JSON generado desde un PostgreSQL con los scripts
originales y operaciones reales de las funciones (`confirmar_reserva`, `confirmar_pago`, `vencer_reservas`). Valida
el diseño y el formato de los contratos, pero **no prueba la integración con la API real**.

Para cerrar esa verificación: ejecute la API, abra `http://localhost:5080/swagger/v1/swagger.json`, compárelo con
`api.models.ts` y recorra el flujo con dos tokens (vendedor y bodeguero) en dos navegadores para la prueba de concurrencia.

## Limitaciones

- Sin login real ni nombre o rol del usuario: dependen de endpoints pendientes. Los botones no se ocultan por rol; el backend responde 403.
- La vista de reservas y el dashboard componen datos con varias solicitudes y topes configurables; con volúmenes grandes conviene implementar los endpoints agregados sugeridos.
- El ordenamiento de tablas paginadas en el servidor solo aplica a la página visible (la API no ordena por parámetro).
- Las ventas del dashboard se agrupan por fecha de registro del pedido; la fecha de pago solo está en el detalle.
- El tiempo restante de una reserva usa el reloj del equipo; la validez real la decide el servidor.
- Pedidos, clientes y productos no son editables (no hay endpoints de modificación).
- La auditoría automática de accesibilidad no reemplaza una revisión manual con lector de pantalla.
