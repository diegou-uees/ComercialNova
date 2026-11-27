# Ejemplos de solicitudes y respuestas

Valores tomados de `Comercial_Nova_Datos_Prueba.sql`. Las fechas se devuelven en UTC. Todas las solicitudes llevan `Authorization: Bearer <token>`; los tokens de desarrollo se generan con `dotnet user-jwts create --name <usuario_id>` (ver README).

## Consultar inventario

`GET /api/inventario?sku=NOVA-LAP-001`

```json
{
  "items": [
    { "productoId": 1, "sku": "NOVA-LAP-001", "nombre": "Laptop 14 pulgadas i5 16GB", "bodegaId": 2, "bodega": "Bodega Norte",
      "cantidadFisica": 3, "cantidadReservada": 0, "cantidadDisponible": 3 },
    { "productoId": 1, "sku": "NOVA-LAP-001", "nombre": "Laptop 14 pulgadas i5 16GB", "bodegaId": 1, "bodega": "Bodega Principal",
      "cantidadFisica": 1, "cantidadReservada": 0, "cantidadDisponible": 1 }
  ],
  "pagina": 1,
  "tamanoPagina": 20,
  "totalRegistros": 2,
  "totalPaginas": 1
}
```

## Registrar pedido (vendedor)

`POST /api/pedidos`

```json
{
  "clienteId": 1,
  "bodegaId": 1,
  "observaciones": "Entrega en oficina",
  "lineas": [
    { "productoId": 4, "cantidad": 2 },
    { "productoId": 8, "cantidad": 1 }
  ]
}
```

`201 Created` — `Location: /api/pedidos/6`

```json
{
  "pedidoId": 6,
  "fecha": "2026-11-19T18:30:12.512Z",
  "estado": "BORRADOR",
  "clienteId": 1,
  "cliente": "María Andrade",
  "bodegaId": 1,
  "bodega": "Bodega Principal",
  "usuarioId": 2,
  "usuario": "Andrea Torres",
  "subtotal": 647.00,
  "impuesto": 0.00,
  "total": 647.00,
  "observaciones": "Entrega en oficina",
  "detalles": [
    { "detalleId": 7, "productoId": 4, "sku": "NOVA-MON-002", "descripcionSnapshot": "Monitor 27 pulgadas QHD",
      "cantidad": 2, "precioUnitario": 279.00, "subtotal": 558.00 },
    { "detalleId": 8, "productoId": 8, "sku": "NOVA-SSD-001", "descripcionSnapshot": "SSD 1TB",
      "cantidad": 1, "precioUnitario": 89.00, "subtotal": 89.00 }
  ],
  "reservas": [],
  "pago": null,
  "facturaId": null
}
```

El cliente no envía precios: se copian de `nova.producto` al registrar.

### Datos inválidos — 400

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Datos invalidos",
  "status": 400,
  "detail": "Los datos enviados no son validos.",
  "instance": "/api/pedidos",
  "errors": {
    "Lineas[0].Cantidad": [ "La cantidad debe ser mayor que cero." ]
  },
  "codigo": "VALIDACION",
  "traceId": "00-6f1c...-01"
}
```

## Confirmar reserva

`POST /api/pedidos/6/reservar` — `200 OK`, el pedido con `"estado": "RESERVADO"` y sus reservas:

```json
"reservas": [
  { "reservaId": 4, "detalleId": 7, "productoId": 4, "bodegaId": 1, "cantidad": 2,
    "fechaReserva": "2026-11-19T18:31:00.104Z", "fechaVencimiento": "2026-11-19T19:01:00.104Z", "estado": "ACTIVA" },
  { "reservaId": 5, "detalleId": 8, "productoId": 8, "bodegaId": 1, "cantidad": 1,
    "fechaReserva": "2026-11-19T18:31:00.104Z", "fechaVencimiento": "2026-11-19T19:01:00.104Z", "estado": "ACTIVA" }
]
```

### Stock insuficiente — 409

Pedido con 1 × NOVA-MOU-001 y 7 × NOVA-SSD-001 (disponible 6). No se reserva ninguna línea:

```json
{
  "title": "Stock insuficiente",
  "status": 409,
  "detail": "Stock insuficiente para NOVA-SSD-001 (SSD 1TB): solicitado 7, disponible 6. No se reservo ningun producto del pedido.",
  "instance": "/api/pedidos/7/reservar",
  "codigo": "STOCK_INSUFICIENTE",
  "producto": {
    "productoId": 8, "sku": "NOVA-SSD-001", "nombre": "SSD 1TB", "bodegaId": 1,
    "cantidadSolicitada": 7, "cantidadDisponible": 6
  },
  "traceId": "00-9a2b...-01"
}
```

### Estado no permitido — 409

```json
{
  "title": "Conflicto",
  "status": 409,
  "detail": "El pedido 1 esta en estado ENTREGADO; solo se reserva desde BORRADOR o RESERVA_VENCIDA.",
  "codigo": "ESTADO_INVALIDO"
}
```

## Confirmar pago (simulado)

`POST /api/pedidos/2/pagar`

```json
{ "metodo": "EFECTIVO", "referencia": "CAJA-01-000123" }
```

`metodo` acepta `EFECTIVO`, `TARJETA` o `TRANSFERENCIA`. El monto es siempre el total del pedido. Respuesta `200 OK` con la factura generada:

```json
{
  "facturaId": 2,
  "pedidoId": 2,
  "clienteId": 2,
  "cliente": "José Paredes",
  "identificacion": "DEMO-CLI-002",
  "numero": "INT-0000000002",
  "fecha": "2026-11-19T18:35:44.020Z",
  "subtotal": 318.00,
  "impuesto": 0.00,
  "total": 318.00,
  "estado": "EMITIDA",
  "aviso": "Documento interno de demostracion. No es un comprobante electronico autorizado por el SRI.",
  "detalles": [
    { "detalleFacturaId": 2, "productoId": 3, "sku": "NOVA-MON-001", "descripcionSnapshot": "Monitor 24 pulgadas FHD",
      "cantidad": 2, "precioUnitario": 159.00, "subtotal": 318.00 }
  ]
}
```

### Reserva vencida — 409

```json
{
  "title": "Conflicto",
  "status": 409,
  "detail": "La reserva del pedido esta incompleta o vencida. No se registro el pago; confirme una nueva reserva.",
  "codigo": "RESERVA_NO_VIGENTE"
}
```

## Entregar (bodeguero)

`POST /api/pedidos/2/entregar` — `200 OK`, pedido con `"estado": "ENTREGADO"` y reservas `"CONSUMIDA"`.

Kardex resultante — `GET /api/inventario/movimientos?pedidoId=2`:

```json
{
  "items": [
    { "movimientoId": 21, "productoId": 3, "sku": "NOVA-MON-001", "producto": "Monitor 24 pulgadas FHD",
      "bodegaId": 1, "bodega": "Bodega Principal", "pedidoId": 2, "tipo": "SALIDA", "cantidad": 2,
      "fecha": "2026-11-19T18:40:02.871Z", "usuarioId": 4, "usuario": "Luis Zambrano",
      "referencia": "ENTREGA PEDIDO", "observaciones": null }
  ],
  "pagina": 1, "tamanoPagina": 20, "totalRegistros": 1, "totalPaginas": 1
}
```

Un vendedor que intente entregar recibe `403 Forbidden`.

## Cancelar

`POST /api/pedidos/2/cancelar` (pedido no pagado) — `200 OK`, `"estado": "CANCELADO"`, reservas `"LIBERADA"`. El stock físico no cambia.

Pedido ya facturado — `409`:

```json
{ "title": "Conflicto", "status": 409,
  "detail": "El pedido 2 esta en estado FACTURADO; solo se cancelan pedidos no pagados.", "codigo": "ESTADO_INVALIDO" }
```

## Error interno — 500

Nunca incluye SQL, cadenas de conexión ni mensajes de PostgreSQL:

```json
{
  "title": "Error interno",
  "status": 500,
  "detail": "Ocurrio un error interno. Consulte con soporte indicando el traceId.",
  "codigo": "ERROR_INTERNO",
  "traceId": "00-1d4e...-01"
}
```
