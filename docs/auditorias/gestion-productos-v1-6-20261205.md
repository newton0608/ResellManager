# Validación de Gestión de productos v1.6.0 — 05/12/2026

Implementación local sobre `develop` / `origin/develop` `fc5fa61`, en
`feature/gestion-productos-masiva`. `main` estaba dos commits detrás de
`develop` al iniciar. Se ejecutó fetch y se comprobó el árbol limpio inicial.
No se incorporó ni modificó otro worktree. Sin commit, push, PR, tag o despliegue.
El [contrato funcional](../modules/gestion-productos-v1-6.md) distingue esta
implementación de la versión publicada y del hotfix independiente v1.5.2.

## Integridad y cobertura

`ProductoGestionTests`, `ProductoGestionIntegridadTests`, `ProductoGestionUiTests`
y `ProductoGestionHttpTests`, además de `ProductosListadoTests`, comprueban:

- Precio individual, grupo, subconjunto y selección sin grupo común; Q0,
  validación decimal, auditoría con actor y snapshots de pedido/venta intactos.
- Versiones obsoletas, rechazo de duplicados, claves repetidas o reutilizadas,
  atomicidad ante un miembro bloqueado y escrituras desde conexiones separadas.
- Todos los estados físicos, pedidos pendientes, reservas, FK reales, alias,
  auditoría de precio y referencias JSON de etiquetas, incluso JSON con espacios.
- Llamadas directas a recepción, transición manual y vinculación/desvinculación
  de variantes bloqueadas para archivados, incluso con datos logísticos anteriores.
- Archivo/restauración, colisiones de identificadores, conservación del grupo,
  exclusión de variantes activas/públicas y búsquedas ordinarias.
- Borrado de errores sin referencias, grupo vacío y códigos retirados inmutables;
  secuencia SQLite sin reutilización y revisión de FK después de migrar/borrar.
- Imágenes compartidas, conservación de fotos secundarias, miniaturas de cada
  producto, limpieza de la última referencia y compensación ante fallos de
  archivos o de persistencia después de preparar/confirmar fotografías.
- Saldos, costos y precios históricos intactos; cancelación histórica válida
  conservada, sin habilitar una nueva venta sobre un archivado.
- Alcance visual inicial individual, elección explícita sin inferir color,
  revisión antes de enviar, bloqueo de doble envío, estado tras error,
  conservación del cursor/filas cargadas y limpieza de selección al completar.
- HTTP con TestServer: detalle, portada, miniatura y galería públicas por URL
  directa antes/después del archivo, respuestas sin caché y rechazo de acciones
  de gestión sin cuenta autenticada.

Las bases de prueba son SQLite en memoria o archivos temporales sintéticos.
`GestionProductos` se prueba desde la migración anterior real, con aplicación
repetida, valores existentes activos por defecto, snapshot sin cambios pendientes,
triggers de protección y `foreign_key_check`. No se usa una BD de producción.
La fixture histórica de códigos utiliza el modelo de sus columnas originales;
la huella compara los campos históricos y la prueba nueva valida separadamente
las columnas/tabla aditivas, sin relajar la preservación de importes o relaciones.

## Ejecución y entorno

- Build de solución con .NET SDK 10.0.115; resultado final registrado abajo.
- JavaScript: `npm run test:js`, sin cambios al scanner ni firmware.
- CSS: `npm run css:build`, con las herramientas versionadas existentes. La
  regeneración de vendors conserva su contenido; no incorpora un hotfix de etiquetas.
- La restauración estándar encontró `NU1900`: la red deniega consultar el índice
  de NuGet/vulnerabilidades. Se restauró desde los paquetes locales con
  `--ignore-failed-sources -p:NuGetAudit=false`, solo en el comando. No se cambiaron
  referencias, versiones, advertencias del proyecto ni configuración persistente.
- `npm ci` encontró `EPERM` en la verificación de esbuild mediante `spawnSync`.
  Se completó la instalación offline con `--ignore-scripts` desde una copia local
  de la caché y se ejecutaron después los comandos reales de CSS y JavaScript.
- `dotnet test ResellManager.sln --filter ...` no pudo iniciar VSTest por
  `SocketException (13)` en su canal TCP local. La alternativa usa el motor real
  de xUnit 2.5.3 dentro del proceso (`XunitTestFramework`, descubrimiento y
  ejecución de casos/teorías, fixtures y aserciones originales), con ejecución
  secuencial y sin omisiones. El lanzador temporal se ejecuta desde el directorio
  de salida de pruebas para que WebApplicationFactory lea el manifiesto de
  content roots generado por MSBuild. TestServer comprueba HTTP sin abrir TCP.
- `npm run qa:productos` no pudo arrancar por ausencia de Playwright. Una sonda
  independiente confirmó además `EPERM` al escuchar en `127.0.0.1`. No se cambian
  expectativas para simular un navegador ni se acredita aceptación visual.

## Resultados finales

- Build final: correcto, sin advertencias ni errores.
- Regresión final con todas las guardas: **1.233 casos correctos, 0 fallos, 0 omitidos**, ejecutados por el motor xUnit en proceso (596,15 s).
- Área de gestión/listado/galería: 56 casos correctos, sin fallos ni omisiones.
- El barrido completo previo a las últimas guardas directas: 1.232 casos correctos,
  sin fallos ni omisiones. Encontró antes un defecto de recuperación de galerías
  ante respuesta de commit fallida: la versión esperada no incorporaba la escritura
  de galería. Se corrigió la implementación y se conservó la prueba original.
- JavaScript: 9 archivos de pruebas correctos. CSS generado correctamente.
- `git diff --check`, espacios de archivos nuevos y rutas/enlaces revisados: correctos.

Evidencia local excluida de Git: `.artifacts/gestion-productos-v1-6-20261205/`.
Conserva el lanzador xUnit usado, la generación EF de la migración y las salidas
finales de compilación, pruebas, CSS/JS y comprobaciones de entorno/diff. Los
archivos de prueba versionados constituyen la cobertura durable de esta entrega.

## Aceptación pendiente

En un entorno con navegador y puerto local habilitados: recorrer a 320, 390 y
1440 px el listado con scroll, selección y filtros; detalle individual con grupo,
subconjunto por color y selección arbitraria; revisar precio Q0, reemplazo de
portada con secundarias, confirmación de archivo/borrado y restauración. Comprobar
teclado, foco del diálogo, límites del viewport, contador, limpieza de selección,
error/reintento y actualización de imágenes/precios. Las aserciones de render y
estado no sustituyen esa verificación visual.

No quedan decisiones de negocio abiertas para el alcance implementado. Unidades
NoApta siguen siendo existencias y bloquean archivar; no se inventa su descarte.
Alias/auditorías/lotes impiden borrado y permiten archivo cuando no hay pendientes.
La limpieza física fallida conserva el archivo y registra error; no elimina una
referencia cuya persistencia no pueda verificarse. La migración no se ha aplicado
a datos reales y el rollback destructivo está expresamente bloqueado.
