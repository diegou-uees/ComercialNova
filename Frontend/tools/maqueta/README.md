# Maqueta para capturas y auditoría de accesibilidad

**No es la API de Comercial Nova.** Se usó solo para generar las capturas de `docs/capturas` y ejecutar `axe-core`
en un entorno donde la API ASP.NET Core no podía compilarse (sin acceso a NuGet).

- `generar_fixtures.py`: lee una base PostgreSQL creada con los scripts originales y produce `fixtures.json`
  con la forma exacta de los DTO (camelCase).
- `servidor-maqueta.mjs`: sirve `dist/comercial-nova-web/browser` y responde `/api` con esos JSON.
  Todas las páginas muestran una franja que indica que se trata de una maqueta.
- `capturas.mjs`, `accesibilidad.mjs`: Chrome sin interfaz (`puppeteer-core`, `axe-core`).

Para verificar la integración real, ejecute la API y `npm start` (ver README principal).
