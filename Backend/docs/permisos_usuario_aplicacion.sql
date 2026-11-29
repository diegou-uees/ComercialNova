-- PROPUESTA de permisos minimos para el usuario de la API. NO la ejecuta la aplicacion.
-- Revisar y ejecutar por un DBA, conectado a la base comercial_nova.
-- Las funciones de nova son SECURITY INVOKER: el usuario necesita los permisos de todo lo que ellas tocan.

-- CREATE ROLE comercial_nova_app LOGIN PASSWORD '<definir-fuera-del-repositorio>';

GRANT USAGE ON SCHEMA nova TO comercial_nova_app;

-- Lectura
GRANT SELECT ON ALL TABLES IN SCHEMA nova TO comercial_nova_app;   -- incluye la vista v_stock
REVOKE SELECT ON nova.usuario FROM comercial_nova_app;
GRANT SELECT (usuario_id, rol_id, nombre, correo, activo, creado_en) ON nova.usuario TO comercial_nova_app; -- sin clave_hash

-- Escritura directa de la API (registro de pedido y auditoria)
GRANT INSERT ON nova.pedido, nova.detalle_pedido, nova.auditoria TO comercial_nova_app;
GRANT UPDATE (subtotal, impuesto) ON nova.pedido TO comercial_nova_app;

-- Escrituras que realizan las funciones
GRANT UPDATE (estado, subtotal) ON nova.pedido TO comercial_nova_app;
GRANT UPDATE (cantidad_fisica, cantidad_reservada, actualizado_en) ON nova.existencia TO comercial_nova_app;
GRANT INSERT ON nova.reserva_inventario, nova.pago, nova.factura, nova.detalle_factura, nova.movimiento_inventario TO comercial_nova_app;
GRANT UPDATE (estado) ON nova.reserva_inventario TO comercial_nova_app;

-- Columnas identity
GRANT USAGE ON ALL SEQUENCES IN SCHEMA nova TO comercial_nova_app;

-- Funciones
GRANT EXECUTE ON FUNCTION
  nova.confirmar_reserva(bigint),
  nova.confirmar_pago(bigint, varchar, varchar),
  nova.entregar_pedido(bigint, bigint),
  nova.cancelar_pedido_no_pagado(bigint),
  nova.vencer_reservas(integer)
TO comercial_nova_app;
