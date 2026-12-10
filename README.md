# Comercial Nova

Sistema de gestión comercial (pedidos, reservas de inventario, pagos, facturación y entregas) en tres capas:

| Carpeta | Contenido | Tecnología |
|---|---|---|
| [`Backend/`](Backend/) | API REST | .NET 8, ASP.NET Core, Dapper, Npgsql, JWT |
| [`Frontend/`](Frontend/) | Aplicación web | Angular 20, Angular Material, Chart.js |
| [`Database/`](Database/) | Respaldo de la base de datos | PostgreSQL |

La documentación detallada de cada parte está en [`Backend/README.md`](Backend/README.md) y
[`Frontend/README.md`](Frontend/README.md).

## Ejecutar con Docker (recomendado)

Levanta todo el sistema con un solo comando, sin instalar .NET, Node.js ni PostgreSQL.

### Requisitos

| Sistema operativo | Qué instalar |
|---|---|
| Linux | [Docker Engine](https://docs.docker.com/engine/install/) con el plugin Compose |
| Windows 10/11 | [Docker Desktop](https://docs.docker.com/desktop/setup/install/windows-install/) con WSL 2 (modo *Linux containers*) |
| macOS (Intel o Apple Silicon) | [Docker Desktop](https://docs.docker.com/desktop/setup/install/mac-install/) |

Compruebe la instalación con `docker compose version`.

### Pasos

1. Clone el repositorio y entre a la carpeta:

   ```bash
   git clone https://github.com/diegou-uees/ComercialNova.git
   cd ComercialNova
   ```

2. Cree el archivo `.env` a partir del ejemplo y cambie las claves:

   ```bash
   cp .env.example .env
   ```

   En Windows (PowerShell): `Copy-Item .env.example .env`.

   | Variable | Uso |
   |---|---|
   | `POSTGRES_PASSWORD` | Contraseña del usuario `postgres` del contenedor de base de datos. |
   | `JWT_CLAVE` | Clave para firmar los tokens de sesión. **Mínimo 32 caracteres**; genere una con `openssl rand -base64 48`. |
   | `WEB_PUERTO`, `API_PUERTO`, `DB_PUERTO` | Puertos publicados en su equipo (por defecto 8088, 5080 y 5433). |

   El archivo `.env` está en `.gitignore`: no lo suba al repositorio.

3. Construya y levante los contenedores:

   ```bash
   docker compose up -d --build
   ```

   La primera vez descarga las imágenes y compila el proyecto (varios minutos).

4. Abra la aplicación:

   | Servicio | URL |
   |---|---|
   | Aplicación web | <http://localhost:8088> |
   | Swagger (documentación de la API) | <http://localhost:5080/swagger> |
   | Estado de la API | <http://localhost:8088/health> |
   | PostgreSQL (DBeaver, pgAdmin, psql) | `localhost:5433`, base `comercial_nova`, usuario `postgres` |

### Usuarios de la aplicación

La base se crea a partir del respaldo `Database/dump-postgres-*`, que incluye estos usuarios:

| Usuario | Correo | Rol |
|---|---|---|
| `admin` | admin@comercialnova.example | ADMINISTRADOR |
| `andrea` | andrea@comercialnova.example | VENDEDOR |
| `carlos` | carlos@comercialnova.example | VENDEDOR |
| `bodega` | bodega@comercialnova.example | BODEGUERO |

En el inicio de sesión se puede usar el usuario o el correo. Las contraseñas se guardan cifradas
(hash de ASP.NET Core Identity); solicítelas al equipo.

### Cómo funciona

```
Navegador ──► web (nginx :80) ──/api, /health──► api (.NET :5080) ──► db (PostgreSQL :5432)
              sirve Angular                                          restaura el respaldo
```

- **db**: imagen `postgres:18`. Al iniciar con el volumen vacío ejecuta
  [`Database/restaurar-respaldo.sh`](Database/restaurar-respaldo.sh), que restaura el respaldo más reciente de
  `Database/`. Los datos persisten en el volumen `datos-postgres`.
- **api**: compila la solución con el SDK de .NET 8 y la ejecuta con la imagen `aspnet:8.0` como usuario sin
  privilegios. La cadena de conexión y la clave JWT llegan por variables de entorno.
- **web**: compila Angular en modo producción y lo sirve con nginx. nginx reenvía `/api` y `/health` a la API,
  así que el navegador usa una sola dirección y no hace falta CORS. Dentro de la imagen se usa
  `src/environments/environment.docker.ts` (`apiUrl` vacío = misma origen).

### Comandos útiles

```bash
docker compose ps                  # estado de los contenedores
docker compose logs -f api         # registros de la API (también: web, db)
docker compose stop                # detener sin borrar nada
docker compose start               # volver a iniciar
docker compose up -d --build       # recompilar después de cambiar código
docker compose down                # eliminar contenedores (los datos se conservan)
docker compose down -v             # eliminar contenedores Y datos: la próxima vez se restaura el respaldo
```

### Problemas frecuentes

| Síntoma | Solución |
|---|---|
| `Defina JWT_CLAVE en el archivo .env` | Falta el archivo `.env` (paso 2). |
| `port is already allocated` | Otro programa usa ese puerto (por ejemplo un PostgreSQL local en 5432). Cambie `WEB_PUERTO`, `API_PUERTO` o `DB_PUERTO` en `.env`. |
| La API se reinicia con `JwtNova:Clave` | `JWT_CLAVE` tiene menos de 32 caracteres. |
| Cambié el respaldo y no se cargan los datos nuevos | El respaldo solo se restaura con el volumen vacío: `docker compose down -v` y vuelva a levantar. |
| En Windows, `restaurar-respaldo.sh` falla con `\r` | El archivo se convirtió a CRLF. El repositorio lo fuerza a LF con `.gitattributes`; vuelva a clonar o ejecute `git checkout -- Database/restaurar-respaldo.sh`. |

### Pruebas

Ejecutan las pruebas del backend contra un PostgreSQL desechable, sin tocar la base de la aplicación:

```bash
docker compose -f docker-compose.pruebas.yml run --rm --build pruebas
```

Solo las de concurrencia, con el detalle de cada intento (veinte vendedores por la última unidad y dos empleados
editando el mismo producto):

```bash
./demo-concurrencia.sh
```

El script crea la base de prueba, corre las pruebas y la borra al terminar. Con `./demo-concurrencia.sh todas`
corre todas (102 al 2026-12-10). Sin el script, después de los comandos de arriba se borra la base con
`docker compose -f docker-compose.pruebas.yml down -v`.

## Despliegue en producción

Cada merge a la rama `prod` se despliega solo en el servidor con GitHub Actions
([`.github/workflows/desplegar-produccion.yml`](.github/workflows/desplegar-produccion.yml)).

## Ejecutar sin Docker

Requiere .NET 8 SDK, Node.js 20.19+ y PostgreSQL. Siga las secciones de instalación de
[`Backend/README.md`](Backend/README.md#instalación) y [`Frontend/README.md`](Frontend/README.md#instalación-y-ejecución-con-la-api).
Para la base de datos use el respaldo de `Database/` (`pg_restore`), que corresponde a la versión actual del
sistema.
