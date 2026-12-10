#!/usr/bin/env bash
# Demuestra los dos controles de concurrencia contra un PostgreSQL desechable:
#   1. veinte vendedores piden la última unidad al mismo tiempo y solo uno la reserva;
#   2. dos empleados guardan el mismo producto y el segundo recibe VERSION_DESACTUALIZADA.
# La base de prueba se crea al empezar y se borra al terminar, aunque se corte con Ctrl+C.
#
# Uso: ./demo-concurrencia.sh          solo las pruebas de concurrencia, con el detalle de cada intento
#      ./demo-concurrencia.sh todas    todas las pruebas del backend
set -euo pipefail
cd "$(dirname "$0")"

compose=(docker compose -f docker-compose.pruebas.yml)
trap '"${compose[@]}" down -v >/dev/null 2>&1 || true' EXIT

if [ "${1:-}" = "todas" ]; then
  "${compose[@]}" run --rm --build pruebas
else
  "${compose[@]}" run --rm --build pruebas \
    --filter "FullyQualifiedName~Concurrencia|FullyQualifiedName~VeinteVendedores" \
    --logger "console;verbosity=detailed"
fi
