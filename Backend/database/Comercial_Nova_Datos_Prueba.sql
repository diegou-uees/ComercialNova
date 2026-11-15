-- COMERCIAL NOVA - DATOS DE PRUEBA PARA EL MODELO PostgreSQL EXISTENTE
-- Ejecutar DESPUES de Comercial_Nova_PostgreSQL.sql, en base de pruebas vacia.
-- Datos completamente ficticios; documentos y correos no corresponden a personas reales.
-- No ejecutar dos veces: contiene claves naturales unicas.
-- Las contrasenas de usuarios son MARCADORES NO VALIDOS para autenticacion real.
BEGIN;
SET search_path TO nova, public;

INSERT INTO rol(nombre,descripcion) VALUES
('ADMINISTRADOR','Administracion y parametros'),
('VENDEDOR','Registro de pedidos y cobros'),
('BODEGUERO','Entrega y movimientos de inventario');

INSERT INTO usuario(rol_id,nombre,correo,clave_hash) VALUES
((SELECT rol_id FROM rol WHERE nombre='ADMINISTRADOR'),'Administrador Demo','admin@comercialnova.example','REEMPLAZAR_CON_HASH_SEGURO'),
((SELECT rol_id FROM rol WHERE nombre='VENDEDOR'),'Andrea Torres','andrea@comercialnova.example','REEMPLAZAR_CON_HASH_SEGURO'),
((SELECT rol_id FROM rol WHERE nombre='VENDEDOR'),'Carlos Mejia','carlos@comercialnova.example','REEMPLAZAR_CON_HASH_SEGURO'),
((SELECT rol_id FROM rol WHERE nombre='BODEGUERO'),'Luis Zambrano','bodega@comercialnova.example','REEMPLAZAR_CON_HASH_SEGURO');

INSERT INTO cliente(tipo_identificacion,identificacion,nombre_razon_social,direccion,correo,telefono) VALUES
('CEDULA','DEMO-CLI-001','María Andrade','Guayaquil, Kennedy','maria@clientes.example','0990000001'),
('CEDULA','DEMO-CLI-002','José Paredes','Guayaquil, Urdesa','jose@clientes.example','0990000002'),
('RUC','DEMO-CLI-003','Soluciones Delta S.A.','Guayaquil, Centro','compras@delta.example','042000003'),
('CEDULA','DEMO-CLI-004','Daniela Vera','Guayaquil, Alborada','daniela@clientes.example','0990000004'),
('RUC','DEMO-CLI-005','Servicios Costa S.A.','Durán, Guayas','compras@costa.example','042000005');

INSERT INTO proveedor(identificacion,nombre,contacto,correo,telefono) VALUES
('DEMO-PROV-001','Distribuidora TecnoAndes','Ventas mayoristas','ventas@tecnoandes.example','042100001'),
('DEMO-PROV-002','Importadora Digital Pacífico','Área comercial','contacto@digitalpacifico.example','042100002'),
('DEMO-PROV-003','Mayorista Componentes EC','Despachos','despachos@componentes.example','042100003');

INSERT INTO categoria(nombre) VALUES ('Laptops'),('Monitores'),('Periféricos'),('Impresoras'),('Almacenamiento');

INSERT INTO producto(categoria_id,proveedor_id,sku,nombre,descripcion,precio) VALUES
((SELECT categoria_id FROM categoria WHERE nombre='Laptops'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-001'),'NOVA-LAP-001','Laptop 14 pulgadas i5 16GB','Equipo de demostracion',799.00),
((SELECT categoria_id FROM categoria WHERE nombre='Laptops'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-001'),'NOVA-LAP-002','Laptop 15 pulgadas Ryzen 5 8GB','Equipo de demostracion',649.00),
((SELECT categoria_id FROM categoria WHERE nombre='Monitores'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-002'),'NOVA-MON-001','Monitor 24 pulgadas FHD','Monitor de demostracion',159.00),
((SELECT categoria_id FROM categoria WHERE nombre='Monitores'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-002'),'NOVA-MON-002','Monitor 27 pulgadas QHD','Monitor de demostracion',279.00),
((SELECT categoria_id FROM categoria WHERE nombre='Periféricos'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-003'),'NOVA-MOU-001','Mouse inalámbrico','Periferico de demostracion',19.50),
((SELECT categoria_id FROM categoria WHERE nombre='Periféricos'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-003'),'NOVA-TEC-001','Teclado USB','Periferico de demostracion',25.00),
((SELECT categoria_id FROM categoria WHERE nombre='Impresoras'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-002'),'NOVA-IMP-001','Impresora multifunción','Equipo de demostracion',189.00),
((SELECT categoria_id FROM categoria WHERE nombre='Almacenamiento'),(SELECT proveedor_id FROM proveedor WHERE identificacion='DEMO-PROV-003'),'NOVA-SSD-001','SSD 1TB','Unidad de almacenamiento de demostracion',89.00);

INSERT INTO bodega(nombre,ubicacion) VALUES
('Bodega Principal','Guayaquil, Centro'),('Bodega Norte','Guayaquil, Alborada');

-- Stock inicial. Se inserta directamente solo para preparar el ambiente de pruebas.
INSERT INTO existencia(producto_id,bodega_id,cantidad_fisica,cantidad_reservada)
SELECT p.producto_id,b.bodega_id,
 CASE WHEN p.sku='NOVA-LAP-001' AND b.nombre='Bodega Principal' THEN 1
      WHEN p.sku='NOVA-LAP-002' AND b.nombre='Bodega Principal' THEN 5
      WHEN p.sku='NOVA-MON-001' AND b.nombre='Bodega Principal' THEN 8
      WHEN p.sku='NOVA-MOU-001' AND b.nombre='Bodega Principal' THEN 20
      WHEN b.nombre='Bodega Principal' THEN 6 ELSE 3 END, 0
FROM producto p CROSS JOIN bodega b;

-- Movimientos de apertura para conciliar el Kardex de prueba con el stock inicial.
INSERT INTO movimiento_inventario(producto_id,bodega_id,tipo,cantidad,usuario_id,referencia,observaciones)
SELECT e.producto_id,e.bodega_id,'ENTRADA',e.cantidad_fisica,
 (SELECT usuario_id FROM usuario WHERE correo='bodega@comercialnova.example'),
 'APERTURA-DEMO','Carga inicial ficticia de inventario'
FROM existencia e WHERE e.cantidad_fisica>0;

-- Pedidos: uno para ciclo completo, otro reservado, otro en borrador y dos para concurrencia.
INSERT INTO pedido(cliente_id,usuario_id,bodega_id,observaciones) VALUES
((SELECT cliente_id FROM cliente WHERE identificacion='DEMO-CLI-001'),(SELECT usuario_id FROM usuario WHERE correo='andrea@comercialnova.example'),(SELECT bodega_id FROM bodega WHERE nombre='Bodega Principal'),'DEMO-01: ciclo completo'),
((SELECT cliente_id FROM cliente WHERE identificacion='DEMO-CLI-002'),(SELECT usuario_id FROM usuario WHERE correo='carlos@comercialnova.example'),(SELECT bodega_id FROM bodega WHERE nombre='Bodega Principal'),'DEMO-02: reserva vigente sin pagar'),
((SELECT cliente_id FROM cliente WHERE identificacion='DEMO-CLI-003'),(SELECT usuario_id FROM usuario WHERE correo='andrea@comercialnova.example'),(SELECT bodega_id FROM bodega WHERE nombre='Bodega Principal'),'DEMO-03: pedido borrador'),
((SELECT cliente_id FROM cliente WHERE identificacion='DEMO-CLI-004'),(SELECT usuario_id FROM usuario WHERE correo='andrea@comercialnova.example'),(SELECT bodega_id FROM bodega WHERE nombre='Bodega Principal'),'DEMO-04: disputa por ultima laptop'),
((SELECT cliente_id FROM cliente WHERE identificacion='DEMO-CLI-005'),(SELECT usuario_id FROM usuario WHERE correo='carlos@comercialnova.example'),(SELECT bodega_id FROM bodega WHERE nombre='Bodega Principal'),'DEMO-05: disputa por ultima laptop');

-- Cada linea toma el precio del catalogo en el momento de crear el pedido.
INSERT INTO detalle_pedido(pedido_id,producto_id,descripcion_snapshot,cantidad,precio_unitario)
SELECT pe.pedido_id,pr.producto_id,pr.nombre,x.cantidad,pr.precio
FROM (VALUES
 ('DEMO-01: ciclo completo','NOVA-MOU-001',2),
 ('DEMO-01: ciclo completo','NOVA-TEC-001',1),
 ('DEMO-02: reserva vigente sin pagar','NOVA-MON-001',2),
 ('DEMO-03: pedido borrador','NOVA-SSD-001',1),
 ('DEMO-04: disputa por ultima laptop','NOVA-LAP-001',1),
 ('DEMO-05: disputa por ultima laptop','NOVA-LAP-001',1)
) AS x(observacion,sku,cantidad)
JOIN pedido pe ON pe.observaciones=x.observacion
JOIN producto pr ON pr.sku=x.sku;

-- Impuestos de demostracion: 0.00 para aislar la logica de stock.
-- La tasa tributaria real debe definirse y parametrizarse antes de usar facturacion real.
UPDATE pedido p SET subtotal=(SELECT COALESCE(SUM(d.subtotal),0) FROM detalle_pedido d WHERE d.pedido_id=p.pedido_id),impuesto=0;

-- Las funciones originales gestionan atomicamente reservas, pagos, facturas y Kardex.
SELECT nova.confirmar_reserva((SELECT pedido_id FROM pedido WHERE observaciones='DEMO-01: ciclo completo'));
SELECT nova.confirmar_pago((SELECT pedido_id FROM pedido WHERE observaciones='DEMO-01: ciclo completo'),'EFECTIVO','PAGO-DEMO-01');
SELECT nova.entregar_pedido((SELECT pedido_id FROM pedido WHERE observaciones='DEMO-01: ciclo completo'),(SELECT usuario_id FROM usuario WHERE correo='bodega@comercialnova.example'));
SELECT nova.confirmar_reserva((SELECT pedido_id FROM pedido WHERE observaciones='DEMO-02: reserva vigente sin pagar'));

INSERT INTO auditoria(usuario_id,entidad,registro_id,accion,detalle)
SELECT u.usuario_id,'PEDIDO',p.pedido_id,'CARGA_DEMO',jsonb_build_object('escenario',p.observaciones)
FROM pedido p JOIN usuario u ON u.correo='admin@comercialnova.example';
COMMIT;

-- CONSULTAS DE VALIDACION
SELECT * FROM nova.v_stock ORDER BY sku,bodega;
SELECT p.pedido_id,p.observaciones,p.estado,p.total FROM nova.pedido p ORDER BY p.pedido_id;
SELECT f.numero,f.total,pa.metodo FROM nova.factura f JOIN nova.pago pa ON pa.pedido_id=f.pedido_id;

-- PRUEBA DE CONCURRENCIA: usar DOS sesiones separadas, simultaneamente:
-- SESION A: BEGIN; SELECT nova.confirmar_reserva((SELECT pedido_id FROM nova.pedido WHERE observaciones='DEMO-04: disputa por ultima laptop')); COMMIT;
-- SESION B: BEGIN; SELECT nova.confirmar_reserva((SELECT pedido_id FROM nova.pedido WHERE observaciones='DEMO-05: disputa por ultima laptop')); COMMIT;
-- Solo una debe reservar NOVA-LAP-001 (stock inicial = 1).
