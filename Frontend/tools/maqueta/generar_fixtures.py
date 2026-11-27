"""Genera respuestas JSON con la forma de los DTO a partir de la base cn_verify (scripts originales + flujo de verificacion)."""
import json, psycopg, datetime, decimal
from psycopg.rows import dict_row

def camel(k):
    p = k.split('_'); return p[0] + ''.join(x.title() for x in p[1:])
def norm(v):
    if isinstance(v, decimal.Decimal): return float(v)
    if isinstance(v, datetime.datetime): return v.astimezone(datetime.timezone.utc).isoformat().replace('+00:00', 'Z')
    return v
def filas(cur, sql, p=None):
    return [{camel(k): norm(v) for k, v in r.items()} for r in cur.execute(sql, p).fetchall()]

c = psycopg.connect("host=/tmp user=postgres dbname=cn_verify", row_factory=dict_row)
# Las reservas activas se mueven 18 minutos hacia adelante desde ahora para que la captura muestre una reserva vigente.
c.execute("""UPDATE nova.reserva_inventario SET fecha_reserva = now() - interval '12 min', fecha_vencimiento = now() + interval '18 min' WHERE estado='ACTIVA'""")
cur = c.cursor()
F = {}
F['bodegas'] = filas(cur, "SELECT bodega_id, nombre, ubicacion, activa FROM nova.bodega ORDER BY nombre")
F['productos'] = filas(cur, """SELECT p.producto_id, p.sku, p.nombre, p.descripcion, p.precio, p.activo, p.version, p.creado_en,
  p.categoria_id, c.nombre AS categoria, p.proveedor_id, pr.nombre AS proveedor FROM nova.producto p
  LEFT JOIN nova.categoria c ON c.categoria_id=p.categoria_id LEFT JOIN nova.proveedor pr ON pr.proveedor_id=p.proveedor_id ORDER BY p.nombre""")
F['clientes'] = filas(cur, "SELECT cliente_id, tipo_identificacion, identificacion, nombre_razon_social, direccion, correo, telefono, activo FROM nova.cliente ORDER BY nombre_razon_social")
F['stock'] = filas(cur, "SELECT producto_id, sku, nombre, bodega_id, bodega, cantidad_fisica, cantidad_reservada, cantidad_disponible FROM nova.v_stock ORDER BY sku, bodega")
F['movimientos'] = filas(cur, """SELECT m.movimiento_id, m.producto_id, p.sku, p.nombre AS producto, m.bodega_id, b.nombre AS bodega, m.pedido_id, m.tipo,
  m.cantidad, m.fecha, m.usuario_id, u.nombre AS usuario, m.referencia, m.observaciones FROM nova.movimiento_inventario m
  JOIN nova.producto p ON p.producto_id=m.producto_id JOIN nova.bodega b ON b.bodega_id=m.bodega_id LEFT JOIN nova.usuario u ON u.usuario_id=m.usuario_id
  ORDER BY m.fecha DESC, m.movimiento_id DESC""")
F['pedidos'] = filas(cur, """SELECT pe.pedido_id, pe.fecha, pe.estado, pe.cliente_id, c.nombre_razon_social AS cliente, pe.bodega_id, b.nombre AS bodega,
  pe.usuario_id, u.nombre AS usuario, pe.subtotal, pe.impuesto, pe.total, pe.observaciones FROM nova.pedido pe
  JOIN nova.cliente c ON c.cliente_id=pe.cliente_id JOIN nova.bodega b ON b.bodega_id=pe.bodega_id JOIN nova.usuario u ON u.usuario_id=pe.usuario_id
  ORDER BY pe.fecha DESC, pe.pedido_id DESC""")
F['detalle'] = {}
for p in F['pedidos']:
    i = p['pedidoId']
    d = dict(p)
    d['detalles'] = filas(cur, "SELECT d.detalle_id, d.producto_id, p.sku, d.descripcion_snapshot, d.cantidad, d.precio_unitario, d.subtotal FROM nova.detalle_pedido d JOIN nova.producto p ON p.producto_id=d.producto_id WHERE d.pedido_id=%s ORDER BY d.detalle_id", (i,))
    d['reservas'] = filas(cur, "SELECT reserva_id, detalle_id, producto_id, bodega_id, cantidad, fecha_reserva, fecha_vencimiento, estado FROM nova.reserva_inventario WHERE pedido_id=%s ORDER BY reserva_id", (i,))
    pago = filas(cur, "SELECT pago_id, fecha, monto, metodo, referencia, estado FROM nova.pago WHERE pedido_id=%s", (i,))
    d['pago'] = pago[0] if pago else None
    fac = filas(cur, "SELECT factura_id FROM nova.factura WHERE pedido_id=%s", (i,))
    d['facturaId'] = fac[0]['facturaId'] if fac else None
    F['detalle'][i] = d
F['facturas'] = {}
for f in filas(cur, """SELECT f.factura_id, f.pedido_id, f.cliente_id, c.nombre_razon_social AS cliente, c.identificacion, f.numero, f.fecha,
  f.subtotal, f.impuesto, f.total, f.estado FROM nova.factura f JOIN nova.cliente c ON c.cliente_id=f.cliente_id"""):
    f['aviso'] = 'Documento interno de demostracion. No es un comprobante electronico autorizado por el SRI.'
    f['detalles'] = filas(cur, "SELECT df.detalle_factura_id, df.producto_id, p.sku, df.descripcion_snapshot, df.cantidad, df.precio_unitario, df.subtotal FROM nova.detalle_factura df JOIN nova.producto p ON p.producto_id=df.producto_id WHERE df.factura_id=%s", (f['facturaId'],))
    F['facturas'][f['facturaId']] = f
c.rollback()
json.dump(F, open('fixtures.json', 'w'), ensure_ascii=False, indent=1)
print({k: len(v) for k, v in F.items()})
