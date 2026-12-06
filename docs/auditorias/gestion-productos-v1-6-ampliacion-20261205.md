# Gestión v1.6.0 — ampliación de grupos y tallas

Estado: implementación local, sin integración ni despliegue. La primera fase
conserva su evidencia de **1233 xUnit aprobadas** en
[la auditoría original](gestion-productos-v1-6-20261205.md); ese resultado histórico
no certifica por sí solo los cambios posteriores. El contrato funcional vigente
está en [Gestión de productos](../modules/gestion-productos-v1-6.md).

## Alcance revisado y decisiones

Se conserva el trabajo previo de precio/portada por selección, archivo,
restauración, borrado excepcional, protección FK y financiera. La ampliación
reutiliza ProductoId, servicios de inventario/copias, almacenamiento de galería,
miniaturas, cursores y diálogos existentes. No modifica diseño impreso, lector,
firmware, transportes B1 ni datos productivos.

- Grupos: administración centralizada y navegación, pestañas/conteos, búsqueda
  paginada, selección de miembros, sugerencias explícitas, renombrado y disolución.
- Productos: vista individual y maestros visuales de grupos, contexto bajo
  filtros, rangos de precio y stock sin duplicar; selección expresa de afectados.
- Etiquetas: variantes desde búsqueda/escaneo, cantidades independientes,
  existentes conservados, agotados manuales, cancelación sin preparación ni envío.
- Altas: variantes con datos comerciales editables, nuevos códigos, sin copiar
  stock/historial; galería opcional con compensación de copias y miniaturas.
- Tallas: convencional/hombre/mujer/unisex; decimal exacto y M6/W8, sin conversión.
  Calzado depende de taxonomía persistida en categoría/raíz, nunca de la bandera
  del cliente ni del nombre/ID de producción. General es el valor inicial seguro.
- Captura: límites 150/60/80/40/15, contadores y validación compartida; conservación
  exacta de históricos no modificados y correcciones explícitas de talla/categoría.

La clasificación de categorías debe revisarse explícitamente después de aplicar
la migración en una base futura. No existe clasificación automática de calzado
histórico ni edición SQL masiva para convertir tallas. Los límites se validan sin
recortar texto ni reconstruir tablas para imponer longitudes sobre históricos.

## Validación y entorno

La primera ronda de esta reanudación ejecutó **84 casos del área, 0 fallos y
0 omitidos**, con el framework xUnit real en proceso. Incluye las correcciones a
las pruebas de selección y migración que quedaron pendientes, límites exactos y
excedidos, históricos, clasificación padre/hija y bandera manipulada, decimales
SQLite TEXT, firmas, alta con fallo de archivos, grupos, concurrencia entre
conexiones, paginación por maestro, contexto de filtros, precios distintos y
consultas acotadas sin N+1.

La primera ejecución completa reunió 1296 casos y detectó dos listas de campos
públicos anteriores a las tallas estructuradas. Se actualizaron únicamente los
cuatro campos comerciales aprobados, conservando listas explícitas y exclusión de
costos/rutas privadas. La ejecución posterior aprobó 1299 casos, cero fallos y
cero omitidos. El cierre incorpora además una prueba de cambio de clasificación
durante la preparación de fotografías, para revalidar dentro de la transacción;
esa ronda aprobó **1300 casos, cero fallos y cero omitidos**. Se añadió después
una comprobación de invalidación de cachés entre vista individual y agrupada;
la ejecución final aprobó **1301 casos, cero fallos y cero omitidos**, incluidos
los anteriores y la actualización de ambas vistas.

VSTest falla al crear su socket local (`SocketException 13`). La alternativa usa
el mismo descubridor/ejecutor xUnit, teorías y fixtures de la solución, sin omitir
pruebas ni cambiar permisos. Los hosts HTTP de las pruebas usan TestServer y
SQLite/archivos sintéticos. El runner y logs se conservan en artefactos locales.

`npm ci --offline --ignore-scripts` completó la instalación desde caché sin
cambiar dependencias. `npm run test:js` aprobó sus 9 archivos; `npm run css:build`
completó los generadores habituales. Se conserva el CSS generado.

**QA visual pendiente:** `npm run qa:productos` no pudo importar Playwright. El
entorno sigue impidiendo sockets locales. Render/estado y HTTP en proceso son
alternativas verificables, pero no acreditan navegación con circuito, foco,
scroll, disposición 320/390/1440 px ni impresión/lectura física. No se habilita
producción ni se debilitan pruebas por esa limitación.

## Resultado de cierre

| Comprobación | Resultado |
| --- | --- |
| Build de la solución | 0 advertencias, 0 errores |
| Suite .NET completa final | **1301 aprobadas, 0 fallidas, 0 omitidas**; xUnit real en proceso |
| Migraciones sobre SQLite sintético | Aditivas, sin cambios de datos previos ni modelo pendiente; FK verificadas |
| JavaScript | 9 archivos aprobados |
| Instalación y CSS | Instalación desde caché y generadores habituales correctos |
| Revisión de diff/whitespace | Correcta, también en los 37 archivos nuevos |
| Enlaces locales | 357 revisados, sin rutas inexistentes |
| Navegador y hardware | Pendientes por límites indicados; no certificados con render/estado |

Se preservan logs, arnés xUnit y patch completo en
`.artifacts/gestion-productos-v1-6-ampliacion-20261205/` (artefactos locales
ignorados por Git). La rama es `feature/gestion-productos-masiva`, base/HEAD
`fc5fa61fa31a6e3909008904cec1581fe4a177b9`, alineada con la referencia local de
develop tras fetch. La clasificación de categorías se configura explícitamente;
la migración no interpreta nombres ni usa IDs productivos.

Cambiar vistas conserva filtros y la carga existente mientras no haya cambios.
Una operación refresca la caché individual e invalida el resumen agrupado;
volver a este último recalcula desde su primera página con los mismos filtros.
Es el límite de conservación de paginación ante cambios de datos, evitando mostrar
precios/portadas anteriores como actuales.

## Revisión futura frente a v1.5.2

No se abrió, modificó ni incorporó el worktree del hotfix. No se ejecutó una
integración; por tanto, no se afirman conflictos de merge comprobados. Estos son
los puntos concretos que deben revisarse al integrar versiones autorizadamente:

- `EtiquetasPagina.razor`: selección local, apertura de variantes, cantidades,
  bloqueo y conservación de estado deben coexistir con cualquier corrección del
  diálogo de impresión; agregar variantes nunca debe disparar preparación/envío.
- `ProductoBuscador.razor` añade miniaturas optativas sin cambiar el scanner.
  `SeleccionVariantesDialogo` reutiliza `ConfirmacionOperacion` e
  `ImagenProducto`; conservar semántica de cierre/foco del diálogo compartido.
- `AtributosEtiquetas` añade la talla compacta a snapshots nuevos, sin cambiar su
  estructura/versionado ni reescribir anteriores. Preservar las correcciones
  gráficas/geométricas del hotfix: esta feature no edita `DisenoEtiquetas`,
  controladores, JS de impresión ni firmware.
- Verificar de nuevo migraciones/snapshot, columnas aditivas y regresión completa;
  no resolver conflictos eliminando protecciones de archivados, idempotencia,
  historial o claves y revisiones de grupos.

No se ha creado commit, push, PR, tag ni despliegue. La rama conserva los cambios
locales para revisión conjunta.
