-- COMERCIAL NOVA | PostgreSQL 15+
-- Modelo academico de tres niveles N-Tier. Ejecutar sobre una base de datos vacia.
-- Pagos simulados; facturas internas, no comprobantes electronicos SRI.
BEGIN;
CREATE SCHEMA IF NOT EXISTS nova;
SET search_path TO nova, public;

CREATE TABLE rol (rol_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, nombre varchar(60) NOT NULL UNIQUE, descripcion text);
CREATE TABLE usuario (usuario_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, rol_id bigint NOT NULL REFERENCES rol, nombre varchar(150) NOT NULL, correo varchar(200) NOT NULL UNIQUE, clave_hash text NOT NULL, activo boolean NOT NULL DEFAULT true, creado_en timestamptz NOT NULL DEFAULT now());
CREATE TABLE cliente (cliente_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, tipo_identificacion varchar(20) NOT NULL, identificacion varchar(30) NOT NULL UNIQUE, nombre_razon_social varchar(200) NOT NULL, direccion text, correo varchar(200), telefono varchar(40), activo boolean NOT NULL DEFAULT true);
CREATE TABLE proveedor (proveedor_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, identificacion varchar(30) UNIQUE, nombre varchar(200) NOT NULL, contacto varchar(150), correo varchar(200), telefono varchar(40), activo boolean NOT NULL DEFAULT true);
CREATE TABLE categoria (categoria_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, nombre varchar(120) NOT NULL UNIQUE, activo boolean NOT NULL DEFAULT true);
CREATE TABLE producto (producto_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, categoria_id bigint REFERENCES categoria, proveedor_id bigint REFERENCES proveedor, sku varchar(60) NOT NULL UNIQUE, nombre varchar(200) NOT NULL, descripcion text, precio numeric(14,2) NOT NULL CHECK (precio >= 0), activo boolean NOT NULL DEFAULT true, version integer NOT NULL DEFAULT 1 CHECK (version > 0), creado_en timestamptz NOT NULL DEFAULT now());
CREATE TABLE bodega (bodega_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, nombre varchar(120) NOT NULL UNIQUE, ubicacion varchar(250), activa boolean NOT NULL DEFAULT true);
CREATE TABLE existencia (producto_id bigint NOT NULL REFERENCES producto, bodega_id bigint NOT NULL REFERENCES bodega, cantidad_fisica integer NOT NULL DEFAULT 0 CHECK (cantidad_fisica >= 0), cantidad_reservada integer NOT NULL DEFAULT 0 CHECK (cantidad_reservada >= 0), actualizado_en timestamptz NOT NULL DEFAULT now(), PRIMARY KEY(producto_id,bodega_id), CONSTRAINT ck_reserva_no_supera_fisico CHECK(cantidad_reservada <= cantidad_fisica));
CREATE TABLE pedido (pedido_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, cliente_id bigint NOT NULL REFERENCES cliente, usuario_id bigint NOT NULL REFERENCES usuario, bodega_id bigint NOT NULL REFERENCES bodega, fecha timestamptz NOT NULL DEFAULT now(), estado varchar(25) NOT NULL DEFAULT 'BORRADOR' CHECK (estado IN ('BORRADOR','RESERVADO','RESERVA_VENCIDA','PAGADO','FACTURADO','ENTREGADO','CANCELADO')), subtotal numeric(14,2) NOT NULL DEFAULT 0 CHECK (subtotal>=0), impuesto numeric(14,2) NOT NULL DEFAULT 0 CHECK(impuesto>=0), total numeric(14,2) GENERATED ALWAYS AS (subtotal+impuesto) STORED, observaciones text);
CREATE TABLE detalle_pedido (detalle_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, pedido_id bigint NOT NULL REFERENCES pedido ON DELETE RESTRICT, producto_id bigint NOT NULL REFERENCES producto, descripcion_snapshot varchar(250) NOT NULL, cantidad integer NOT NULL CHECK(cantidad>0), precio_unitario numeric(14,2) NOT NULL CHECK(precio_unitario>=0), subtotal numeric(14,2) GENERATED ALWAYS AS (cantidad*precio_unitario) STORED, UNIQUE(pedido_id,producto_id));
CREATE TABLE reserva_inventario (reserva_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, pedido_id bigint NOT NULL REFERENCES pedido, detalle_id bigint NOT NULL UNIQUE REFERENCES detalle_pedido, producto_id bigint NOT NULL REFERENCES producto, bodega_id bigint NOT NULL REFERENCES bodega, cantidad integer NOT NULL CHECK(cantidad>0), fecha_reserva timestamptz NOT NULL DEFAULT now(), fecha_vencimiento timestamptz NOT NULL, estado varchar(15) NOT NULL DEFAULT 'ACTIVA' CHECK(estado IN ('ACTIVA','CONSUMIDA','LIBERADA','VENCIDA')), CHECK(fecha_vencimiento>fecha_reserva));
CREATE TABLE pago (pago_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, pedido_id bigint NOT NULL UNIQUE REFERENCES pedido, fecha timestamptz NOT NULL DEFAULT now(), monto numeric(14,2) NOT NULL CHECK(monto>0), metodo varchar(30) NOT NULL, referencia varchar(120), estado varchar(15) NOT NULL DEFAULT 'CONFIRMADO' CHECK(estado IN ('PENDIENTE','CONFIRMADO','ANULADO')));
CREATE TABLE factura (factura_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, pedido_id bigint NOT NULL UNIQUE REFERENCES pedido, cliente_id bigint NOT NULL REFERENCES cliente, numero varchar(40) NOT NULL UNIQUE, fecha timestamptz NOT NULL DEFAULT now(), subtotal numeric(14,2) NOT NULL CHECK(subtotal>=0), impuesto numeric(14,2) NOT NULL CHECK(impuesto>=0), total numeric(14,2) NOT NULL CHECK(total>=0), estado varchar(15) NOT NULL DEFAULT 'EMITIDA' CHECK(estado IN ('EMITIDA','ANULADA')));
CREATE TABLE detalle_factura (detalle_factura_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, factura_id bigint NOT NULL REFERENCES factura, producto_id bigint NOT NULL REFERENCES producto, descripcion_snapshot varchar(250) NOT NULL, cantidad integer NOT NULL CHECK(cantidad>0), precio_unitario numeric(14,2) NOT NULL CHECK(precio_unitario>=0), subtotal numeric(14,2) NOT NULL CHECK(subtotal>=0), UNIQUE(factura_id,producto_id));
CREATE TABLE movimiento_inventario (movimiento_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, producto_id bigint NOT NULL REFERENCES producto, bodega_id bigint NOT NULL REFERENCES bodega, pedido_id bigint REFERENCES pedido, tipo varchar(15) NOT NULL CHECK(tipo IN ('ENTRADA','SALIDA','AJUSTE_POS','AJUSTE_NEG')), cantidad integer NOT NULL CHECK(cantidad>0), fecha timestamptz NOT NULL DEFAULT now(), usuario_id bigint REFERENCES usuario, referencia varchar(120), observaciones text);
CREATE TABLE auditoria (auditoria_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, usuario_id bigint REFERENCES usuario, entidad varchar(80) NOT NULL, registro_id bigint NOT NULL, accion varchar(60) NOT NULL, fecha timestamptz NOT NULL DEFAULT now(), detalle jsonb);
CREATE TABLE parametro (clave varchar(80) PRIMARY KEY, valor varchar(200) NOT NULL, descripcion text);
INSERT INTO parametro(clave,valor,descripcion) VALUES ('RESERVA_MINUTOS','30','Vigencia de reservas de pedidos sin pago');
CREATE INDEX ix_pedido_cliente_fecha ON pedido(cliente_id,fecha DESC);
CREATE INDEX ix_pedido_estado ON pedido(estado);
CREATE INDEX ix_reserva_vencimiento ON reserva_inventario(fecha_vencimiento) WHERE estado='ACTIVA';
CREATE INDEX ix_movimiento_producto_fecha ON movimiento_inventario(producto_id,bodega_id,fecha DESC);
CREATE INDEX ix_factura_cliente_fecha ON factura(cliente_id,fecha DESC);
CREATE VIEW v_stock AS SELECT e.producto_id,p.sku,p.nombre,e.bodega_id,b.nombre AS bodega,e.cantidad_fisica,e.cantidad_reservada,(e.cantidad_fisica-e.cantidad_reservada) AS cantidad_disponible FROM existencia e JOIN producto p USING(producto_id) JOIN bodega b USING(bodega_id);
COMMIT;

-- Las funciones se ejecutan en transacciones de la aplicacion.
-- Se bloquea primero PEDIDO y luego EXISTENCIA en orden de producto para reducir interbloqueos.
CREATE OR REPLACE FUNCTION nova.confirmar_reserva(p_pedido_id bigint)
RETURNS void LANGUAGE plpgsql SET search_path=nova,public AS $$
DECLARE v_pedido pedido%ROWTYPE; v_linea record; v_min integer; v_ahora timestamptz := clock_timestamp();
BEGIN
 SELECT * INTO v_pedido FROM pedido WHERE pedido_id=p_pedido_id FOR UPDATE;
 IF NOT FOUND OR v_pedido.estado NOT IN ('BORRADOR','RESERVA_VENCIDA') THEN RAISE EXCEPTION 'Pedido inexistente o estado no permite reservar'; END IF;
 IF NOT EXISTS (SELECT 1 FROM detalle_pedido WHERE pedido_id=p_pedido_id) THEN RAISE EXCEPTION 'Pedido sin productos'; END IF;
 IF EXISTS(SELECT 1 FROM reserva_inventario WHERE pedido_id=p_pedido_id AND estado='ACTIVA') THEN RAISE EXCEPTION 'Existen reservas activas'; END IF;
 SELECT valor::integer INTO v_min FROM parametro WHERE clave='RESERVA_MINUTOS';
 IF v_min IS NULL OR v_min<=0 THEN RAISE EXCEPTION 'Configurar RESERVA_MINUTOS'; END IF;
 FOR v_linea IN SELECT detalle_id,producto_id,cantidad FROM detalle_pedido WHERE pedido_id=p_pedido_id ORDER BY producto_id LOOP
   UPDATE existencia SET cantidad_reservada=cantidad_reservada+v_linea.cantidad, actualizado_en=now()
   WHERE producto_id=v_linea.producto_id AND bodega_id=v_pedido.bodega_id
     AND cantidad_fisica-cantidad_reservada>=v_linea.cantidad;
   IF NOT FOUND THEN RAISE EXCEPTION 'STOCK_INSUFICIENTE producto %, bodega %',v_linea.producto_id,v_pedido.bodega_id; END IF;
   INSERT INTO reserva_inventario(pedido_id,detalle_id,producto_id,bodega_id,cantidad,fecha_reserva,fecha_vencimiento)
   VALUES(p_pedido_id,v_linea.detalle_id,v_linea.producto_id,v_pedido.bodega_id,v_linea.cantidad,v_ahora,v_ahora+make_interval(mins=>v_min));
 END LOOP;
 UPDATE pedido SET estado='RESERVADO', subtotal=(SELECT COALESCE(SUM(subtotal),0) FROM detalle_pedido WHERE pedido_id=p_pedido_id) WHERE pedido_id=p_pedido_id;
END $$;

CREATE OR REPLACE FUNCTION nova.confirmar_pago(p_pedido_id bigint,p_metodo varchar,p_referencia varchar DEFAULT NULL)
RETURNS bigint LANGUAGE plpgsql SET search_path=nova,public AS $$
DECLARE v_pedido pedido%ROWTYPE; v_pago_id bigint; v_factura_id bigint; v_numero varchar(40); v_ahora timestamptz:=clock_timestamp();
BEGIN
 SELECT * INTO v_pedido FROM pedido WHERE pedido_id=p_pedido_id FOR UPDATE;
 IF NOT FOUND OR v_pedido.estado<>'RESERVADO' THEN RAISE EXCEPTION 'Pedido no esta reservado'; END IF;
 IF NOT EXISTS(SELECT 1 FROM detalle_pedido WHERE pedido_id=p_pedido_id) OR
    EXISTS(SELECT 1 FROM detalle_pedido d LEFT JOIN reserva_inventario r ON r.detalle_id=d.detalle_id AND r.estado='ACTIVA' AND r.cantidad=d.cantidad AND r.fecha_vencimiento>v_ahora WHERE d.pedido_id=p_pedido_id AND r.reserva_id IS NULL)
 THEN RAISE EXCEPTION 'Reserva incompleta o vencida: no cobrar'; END IF;
 INSERT INTO pago(pedido_id,monto,metodo,referencia) VALUES(p_pedido_id,v_pedido.total,p_metodo,p_referencia) RETURNING pago_id INTO v_pago_id;
 UPDATE pedido SET estado='PAGADO' WHERE pedido_id=p_pedido_id;
 -- Numero interno de demostracion; no es numero autorizado de factura SRI.
 v_numero:='INT-'||lpad(p_pedido_id::text,10,'0');
 INSERT INTO factura(pedido_id,cliente_id,numero,subtotal,impuesto,total)
 VALUES(p_pedido_id,v_pedido.cliente_id,v_numero,v_pedido.subtotal,v_pedido.impuesto,v_pedido.total) RETURNING factura_id INTO v_factura_id;
 INSERT INTO detalle_factura(factura_id,producto_id,descripcion_snapshot,cantidad,precio_unitario,subtotal)
 SELECT v_factura_id,producto_id,descripcion_snapshot,cantidad,precio_unitario,subtotal FROM detalle_pedido WHERE pedido_id=p_pedido_id;
 UPDATE pedido SET estado='FACTURADO' WHERE pedido_id=p_pedido_id;
 RETURN v_factura_id;
END $$;

CREATE OR REPLACE FUNCTION nova.entregar_pedido(p_pedido_id bigint,p_usuario_id bigint)
RETURNS void LANGUAGE plpgsql SET search_path=nova,public AS $$
DECLARE v_pedido pedido%ROWTYPE; v_r record;
BEGIN
 SELECT * INTO v_pedido FROM pedido WHERE pedido_id=p_pedido_id FOR UPDATE;
 IF NOT FOUND OR v_pedido.estado<>'FACTURADO' THEN RAISE EXCEPTION 'Pedido no esta facturado'; END IF;
 IF NOT EXISTS(SELECT 1 FROM reserva_inventario WHERE pedido_id=p_pedido_id AND estado='ACTIVA') THEN RAISE EXCEPTION 'Sin reserva activa'; END IF;
 FOR v_r IN SELECT * FROM reserva_inventario WHERE pedido_id=p_pedido_id AND estado='ACTIVA' ORDER BY producto_id LOOP
   UPDATE existencia SET cantidad_fisica=cantidad_fisica-v_r.cantidad,cantidad_reservada=cantidad_reservada-v_r.cantidad,actualizado_en=now()
   WHERE producto_id=v_r.producto_id AND bodega_id=v_r.bodega_id AND cantidad_fisica>=v_r.cantidad AND cantidad_reservada>=v_r.cantidad;
   IF NOT FOUND THEN RAISE EXCEPTION 'Inconsistencia de inventario producto %',v_r.producto_id; END IF;
   INSERT INTO movimiento_inventario(producto_id,bodega_id,pedido_id,tipo,cantidad,usuario_id,referencia)
   VALUES(v_r.producto_id,v_r.bodega_id,p_pedido_id,'SALIDA',v_r.cantidad,p_usuario_id,'ENTREGA PEDIDO');
   UPDATE reserva_inventario SET estado='CONSUMIDA' WHERE reserva_id=v_r.reserva_id;
 END LOOP;
 UPDATE pedido SET estado='ENTREGADO' WHERE pedido_id=p_pedido_id;
END $$;

CREATE OR REPLACE FUNCTION nova.cancelar_pedido_no_pagado(p_pedido_id bigint)
RETURNS void LANGUAGE plpgsql SET search_path=nova,public AS $$
DECLARE v_pedido pedido%ROWTYPE; v_r record;
BEGIN
 SELECT * INTO v_pedido FROM pedido WHERE pedido_id=p_pedido_id FOR UPDATE;
 IF NOT FOUND OR v_pedido.estado NOT IN ('BORRADOR','RESERVADO','RESERVA_VENCIDA') THEN RAISE EXCEPTION 'No se puede cancelar pedido pagado'; END IF;
 FOR v_r IN SELECT * FROM reserva_inventario WHERE pedido_id=p_pedido_id AND estado='ACTIVA' ORDER BY producto_id LOOP
   UPDATE existencia SET cantidad_reservada=cantidad_reservada-v_r.cantidad,actualizado_en=now() WHERE producto_id=v_r.producto_id AND bodega_id=v_r.bodega_id AND cantidad_reservada>=v_r.cantidad;
   IF NOT FOUND THEN RAISE EXCEPTION 'Reserva inconsistente'; END IF;
   UPDATE reserva_inventario SET estado='LIBERADA' WHERE reserva_id=v_r.reserva_id;
 END LOOP;
 UPDATE pedido SET estado='CANCELADO' WHERE pedido_id=p_pedido_id;
END $$;

CREATE OR REPLACE FUNCTION nova.vencer_reservas(p_limite integer DEFAULT 100)
RETURNS integer LANGUAGE plpgsql SET search_path=nova,public AS $$
DECLARE v_p record; v_r record; v_total integer:=0;
BEGIN
 -- SKIP LOCKED evita interferir con confirmaciones de pago en curso.
 FOR v_p IN SELECT p.pedido_id FROM pedido p WHERE p.estado='RESERVADO' AND EXISTS
   (SELECT 1 FROM reserva_inventario r WHERE r.pedido_id=p.pedido_id AND r.estado='ACTIVA' AND r.fecha_vencimiento<=clock_timestamp())
   ORDER BY p.pedido_id FOR UPDATE OF p SKIP LOCKED LIMIT p_limite LOOP
   FOR v_r IN SELECT * FROM reserva_inventario WHERE pedido_id=v_p.pedido_id AND estado='ACTIVA' ORDER BY producto_id LOOP
     UPDATE existencia SET cantidad_reservada=cantidad_reservada-v_r.cantidad,actualizado_en=now()
     WHERE producto_id=v_r.producto_id AND bodega_id=v_r.bodega_id AND cantidad_reservada>=v_r.cantidad;
     IF NOT FOUND THEN RAISE EXCEPTION 'Reserva inconsistente'; END IF;
     UPDATE reserva_inventario SET estado='VENCIDA' WHERE reserva_id=v_r.reserva_id;
   END LOOP;
   UPDATE pedido SET estado='RESERVA_VENCIDA' WHERE pedido_id=v_p.pedido_id;
   v_total:=v_total+1;
 END LOOP;
 RETURN v_total;
END $$;

-- Consulta del stock real y disponible:
-- SELECT * FROM nova.v_stock;
-- Uso de las operaciones (dentro de transacciones de aplicacion):
-- SELECT nova.confirmar_reserva(1);
-- SELECT nova.confirmar_pago(1,'EFECTIVO','SIMULADO');
-- SELECT nova.entregar_pedido(1,1);
-- SELECT nova.cancelar_pedido_no_pagado(2);
-- SELECT nova.vencer_reservas(100); -- programar en un job cada minuto
-- Para modificar un producto con control optimista:
-- UPDATE nova.producto SET nombre='Nuevo nombre',version=version+1
-- WHERE producto_id=1 AND version=1; -- verificar que se afecto 1 fila
