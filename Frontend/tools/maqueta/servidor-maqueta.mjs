// SERVIDOR DE MAQUETA solo para capturas de pantalla. NO es la API ComercialNova.
// Sirve el build de produccion y responde /api con JSON generado desde PostgreSQL (generar_fixtures.py).
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';

const F = JSON.parse(fs.readFileSync(new URL('./fixtures.json', import.meta.url)));
const RAIZ = process.argv[2];
const AVISO = '<div style="position:fixed;bottom:0;left:0;right:0;z-index:99999;background:#8a5a00;color:#fff;font:600 12px Roboto,sans-serif;padding:4px 10px;text-align:center">MAQUETA PARA CAPTURAS · respuestas JSON generadas desde PostgreSQL de verificación; no es la API ASP.NET Core en ejecución</div>';

const pag = (items, q) => {
  const pagina = Number(q.get('pagina') ?? 1), tam = Number(q.get('tamanoPagina') ?? 20);
  return { items: items.slice((pagina - 1) * tam, pagina * tam), pagina, tamanoPagina: tam, totalRegistros: items.length, totalPaginas: Math.max(1, Math.ceil(items.length / tam)) };
};
const num = (q, k) => (q.get(k) ? Number(q.get(k)) : null);
const json = (res, status, cuerpo, tipo = 'application/json') => { res.writeHead(status, { 'Content-Type': tipo }); res.end(JSON.stringify(cuerpo)); };

function api(req, res, url) {
  const q = url.searchParams, r = url.pathname;
  let m;
  if (r === '/api/bodegas') return json(res, 200, F.bodegas.filter((b) => q.get('activa') == null || String(b.activa) === q.get('activa')));
  if (r === '/api/productos') {
    const t = (q.get('texto') ?? '').toLowerCase();
    return json(res, 200, pag(F.productos.filter((p) => (!t || (p.nombre + p.sku).toLowerCase().includes(t)) && (q.get('activo') == null || String(p.activo) === q.get('activo')) && (num(q, 'categoriaId') == null || p.categoriaId === num(q, 'categoriaId'))), q));
  }
  if ((m = r.match(/^\/api\/productos\/(\d+)$/))) return json(res, 200, F.productos.find((p) => p.productoId === +m[1]));
  if (r === '/api/clientes') {
    const t = (q.get('texto') ?? '').toLowerCase();
    return json(res, 200, pag(F.clientes.filter((c) => !t || (c.identificacion + c.nombreRazonSocial).toLowerCase().includes(t)), q));
  }
  if ((m = r.match(/^\/api\/clientes\/(\d+)$/))) return json(res, 200, F.clientes.find((c) => c.clienteId === +m[1]));
  if (r === '/api/inventario') return json(res, 200, pag(F.stock.filter((s) => (num(q, 'productoId') == null || s.productoId === num(q, 'productoId')) && (num(q, 'bodegaId') == null || s.bodegaId === num(q, 'bodegaId')) && (q.get('soloDisponibles') !== 'true' || s.cantidadDisponible > 0)), q));
  if (r === '/api/inventario/movimientos') return json(res, 200, pag(F.movimientos.filter((x) => (num(q, 'productoId') == null || x.productoId === num(q, 'productoId')) && (num(q, 'pedidoId') == null || x.pedidoId === num(q, 'pedidoId')) && (!q.get('tipo') || x.tipo === q.get('tipo'))), q));
  if (r === '/api/pedidos') return json(res, 200, pag(F.pedidos.filter((p) => (!q.get('estado') || p.estado === q.get('estado')) && (num(q, 'clienteId') == null || p.clienteId === num(q, 'clienteId'))), q));
  if ((m = r.match(/^\/api\/pedidos\/(\d+)$/))) return F.detalle[m[1]] ? json(res, 200, F.detalle[m[1]]) : json(res, 404, { status: 404, title: 'Recurso no encontrado', detail: `Pedido ${m[1]} no existe.`, codigo: 'NO_ENCONTRADO' }, 'application/problem+json');
  if ((m = r.match(/^\/api\/pedidos\/(\d+)\/reservar$/)) && req.method === 'POST') {
    // Mismo resultado que devuelve PostgreSQL para el pedido 5 (NOVA-LAP-001 ya reservada por el pedido 4).
    const p = F.detalle[m[1]], d = p.detalles[0], s = F.stock.find((x) => x.productoId === d.productoId && x.bodegaId === p.bodegaId);
    return json(res, 409, { title: 'Stock insuficiente', status: 409, codigo: 'STOCK_INSUFICIENTE', traceId: '00-maqueta-01', instance: r,
      detail: `Stock insuficiente para ${d.sku} (${d.descripcionSnapshot}): solicitado ${d.cantidad}, disponible ${s.cantidadDisponible}. No se reservo ningun producto del pedido.`,
      producto: { productoId: d.productoId, sku: d.sku, nombre: d.descripcionSnapshot, bodegaId: p.bodegaId, cantidadSolicitada: d.cantidad, cantidadDisponible: s.cantidadDisponible } }, 'application/problem+json');
  }
  if ((m = r.match(/^\/api\/facturas\/pedido\/(\d+)$/))) { const f = Object.values(F.facturas).find((x) => x.pedidoId === +m[1]); return f ? json(res, 200, f) : json(res, 404, { status: 404, codigo: 'NO_ENCONTRADO', detail: 'Factura del pedido no existe.' }); }
  if ((m = r.match(/^\/api\/facturas\/(\d+)$/))) return json(res, 200, F.facturas[m[1]]);
  return json(res, 404, { status: 404, codigo: 'NO_ENCONTRADO', detail: 'Ruta no disponible en la maqueta.' });
}

http.createServer((req, res) => {
  const url = new URL(req.url, 'http://x');
  if (url.pathname === '/health') { res.writeHead(200, { 'Content-Type': 'text/plain' }); return res.end('Healthy (maqueta)'); }
  if (url.pathname.startsWith('/api/')) return api(req, res, url);
  let archivo = path.join(RAIZ, url.pathname);
  if (!archivo.startsWith(RAIZ) || !fs.existsSync(archivo) || fs.statSync(archivo).isDirectory()) archivo = path.join(RAIZ, 'index.html');
  const tipos = { '.js': 'text/javascript', '.css': 'text/css', '.html': 'text/html', '.woff2': 'font/woff2', '.woff': 'font/woff', '.ico': 'image/x-icon' };
  let cuerpo = fs.readFileSync(archivo);
  if (archivo.endsWith('index.html')) cuerpo = cuerpo.toString().replace('</body>', AVISO + '</body>');
  res.writeHead(200, { 'Content-Type': tipos[path.extname(archivo)] ?? 'application/octet-stream' });
  res.end(cuerpo);
}).listen(4300, () => console.log('maqueta en http://localhost:4300'));
