#!/bin/bash
# Lo ejecuta la imagen oficial de PostgreSQL SOLO la primera vez (volumen de datos vacio).
# Restaura el respaldo mas reciente de esta carpeta en la base $POSTGRES_DB.
set -eo pipefail

respaldo=$(ls -1 /docker-entrypoint-initdb.d/dump-postgres-* | sort | tail -n 1)
echo "Restaurando respaldo: ${respaldo}"

pg_restore \
  --username "$POSTGRES_USER" \
  --dbname "$POSTGRES_DB" \
  --no-owner \
  --no-privileges \
  --exit-on-error \
  "$respaldo"

echo "Respaldo restaurado en la base ${POSTGRES_DB}."
