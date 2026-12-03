# Validación de movimientos ajustes CF y productos

Nota posterior (03/12/2026): las referencias de este registro al diseño sin texto legible son históricas. El [contrato vigente de etiquetas](../modules/etiquetas-b1.md) incorpora el rediseño con código interno debajo de las barras; esta evidencia previa no valida físicamente la composición nueva.

Fecha de cierre: 23/11/2026, Guatemala. Implementación en rama, sin release, merge, push ni despliegue. Contrato canónico: [operaciones financieras y productos](../modules/operaciones-financieras-y-productos.md).

## Base y recuperación

La base documental es `6889a32` de `origin/docs/requisitos-movimientos-ajustes-cf`; `origin/develop` y `origin/main` continúan en `687dd2a` tras fetch. Se conservó el árbol original de `chore/agent-workflow`, incluidos AGENTS y archivos relacionados en edición.

Un reinicio vació el worktree temporal. Los archivos se recuperaron reproduciendo únicamente sus escrituras desde el registro de esta misma sesión, sin repetir el análisis funcional ni modificar el árbol original. Se regeneraron CSS y migraciones EF desde el modelo recuperado; no se aplicaron a datos reales. Los commits locales mantienen una copia durable del trabajo. El worktree de entrega se conserva junto al proyecto en `ResellManager-movimientos-ajustes-cf`, rama `feature/movimientos-ajustes-cf-productos`, para no depender de `/tmp`.

## Verificación técnica

- .NET SDK 10.0.115 y EF Core 10.0.12, Linux Ubuntu 26.04; compilación sin advertencias ni errores.
- La comprobación EF no encuentra cambios de modelo pendientes de migración. Las pruebas web recorren migraciones reales sobre bases sintéticas; se conserva el default histórico de CanalVenta y los Q0 anteriores permanecen conocidos hasta una migración acotada.
- `npm ci`, regeneración de CSS y distribución local del scanner completadas. Pruebas JS: 8 archivos correctos, sin fallos.
- Permisos, CF y concurrencia: 32 pruebas correctas. Se verifican descargas anónimas denegadas, cuenta Identity sin concesión administrativa, comandos repetidos y escrituras obsoletas en inventario, apertura y precio.
- La primera suite tras recuperación tuvo 1086 casos correctos y 2 fallos: una fecha fija de reembolso dependía del reloj real y una petición de autenticación excedió 100 s durante la ejecución concurrente con QA. Se fijó el reloj del caso CF; ambos casos pasaron en la ejecución del área. Regresión final completa: **1089 correctas, 0 fallidas y 0 omitidas**, en 4 minutos, con máximo 4 hilos xUnit y sin navegadores simultáneos; no se alteró la configuración del producto. El registro TRX está en `.artifacts/validacion-finanzas/regresion-cierre.trx`.

## Navegador y alcance

Chromium 141.0.7390.37 con Playwright 1.56.1; instalación temporal externa al package del repositorio. La plataforma se identifica explícitamente como Ubuntu 24.04 para el binario de compatibilidad de Playwright. No se añadió una dependencia de producción.

| Validación | Evidencia y resultado |
| --- | --- |
| Finanzas y productos, circuito real | 6 flujos correctos a 390/1440 px: precio con foto y filtro preservado; apertura CSV/manual y XLSX/PDF; ajuste; CF con cambio; aprobación/reembolso por otro método/recepciones apta y no apta; nota de costo e informe; etiquetas con perfil válido. Saldo final conservado, sin errores JS. |
| Scanner óptico | 80 comprobaciones y 28 decodificaciones correctas a 320/390/768/1440 px; fixtures locales, sin cámara física. |
| Scanner, markup responsive | 84 estados correctos a 320/390/768/1440 px, con objetivos táctiles de 44 px; 3 pruebas .NET producen el HTML real. |
| Scanner con Blazor y SQLite | 5 escenarios correctos: alta con galería/subcategoría, comprobante conservado, consulta en Inventario, recepción de Compra y Venta Directa por lotes. |
| Productos | 9 comprobaciones correctas: miniaturas, navegación, errores, scroll 20 → 40 → 43, búsqueda y filtro SQL y fallback sin IntersectionObserver. El script espera los eventos del formulario para evitar un POST sobre HTML aún prerenderizado. |
| Catálogo público | 193 comprobaciones correctas con respuestas sintéticas; galerías, categorías, paginación, móvil/escritorio, contacto y reconexión. |

Informes y capturas están en `.artifacts/finanzas-productos/1795492014534`, `.artifacts/productos/1795491858636`, `.artifacts/catalogo-qa/1795491680315` y `.artifacts/scanner-operativo-interactivo/1795491683296`. Se inspeccionaron las capturas de precio, movimientos y devolución CF. Las bases, cuentas, imágenes y comprobantes utilizados son sintéticos.

El QA del markup operativo encontró objetivos táctiles pequeños en los radios nuevos; se ampliaron sus etiquetas y la del costo conocido. La comprobación mide la etiqueta clicable para radios y checkboxes con el mismo mínimo de 44 px. Resultado final: 84 estados correctos (21 a cada ancho de 320/390/768/1440 px), sin errores JS; markup de componentes reales y SQLite sintético, sin circuito vivo en esta comprobación.

## Revisión pública REG-AC-02 y límites

La revisión de código y pruebas cubre explícitamente el nuevo acceso directo al detalle e imágenes agotadas y la lista de campos públicos. Los listados conservan disponibilidad. Las variantes nunca recibidas tampoco se exponen mediante el grupo de una ficha pública. No se publican costos, proveedores, unidades, reservas, clientes ni rutas privadas. El código interno comercial y los metadatos mínimos de variantes están permitidos por los requisitos aprobados.

Antes de publicar debe revisarse la API pública y el acceso por enlace a fichas agotadas/variantes conforme a REG-AC-02. Esta revisión local no acredita su comportamiento detrás del proxy de producción ni modifica el alcance público autorizado.

Quedan fuera de esta evidencia la cámara real, Safari/iPhone y la impresión/lectura física de etiquetas NIIMBOT. La aceptación física previa del scanner V1.4 no certifica las nuevas etiquetas. Un código PRO-GUID completo necesita aproximadamente 117 mm de ancho a 203 dpi con dos puntos por módulo; no se ha declarado compatibilidad con 50 mm.

La configuración de IDs administrativos, preparación del alcance real de costos Q0, respaldo/restauración del entorno y ejecución de migraciones sobre producción son tareas operativas no ejecutadas. No se diseñó un sistema general de roles, ni cierres fiscales/contables, ni devoluciones parciales o de ventas ajenas a CF.

## Actualización de etiquetas y códigos — 29/11/2026, Guatemala

Trabajo sobre `feature/movimientos-ajustes-cf-productos`, base `704b480a00c640210780ef2102759ce7e70e3003`. Se conserva el árbol original de `chore/agent-workflow`, incluidos AGENTS/MEMORY/README y documentos relacionados; su status y diffs preparados/no preparados se comparan por SHA-256 con el inicio de esta tarea. Esta actualización no hace push, PR, merge, despliegue ni accesos a datos reales. Código y pruebas conservados en el commit local `107a3f2`.

### Resultado y estrategia

Producto usa `PRO-` + número `D6`, ampliable. La reserva usa el próximo Id nativo de SQLite en transacción, respetando sqlite_sequence; no existe un contador comercial adicional. Ante colisión con código actual, fabricante o alias, conserva el Id y utiliza un número libre superior al máximo ocupado. Código actual y mapeo histórico son inmutables. El fabricante conserva su campo independiente.

La migración EF `20261130032356_CodigosProductosCortos` resuelve primero el mapeo completo, registra anterior/nuevo/ProductoId/versión/UTC, convierte únicamente Productos.CodigoInterno y verifica cobertura, asignación, nuevas colisiones y FK en la misma transacción. Se probó una copia SQLite de un esquema anterior con productos, imágenes, variantes, compra, unidades disponible/vendida, pedido, venta, pago, lote y comando históricos. La huella de todas las tablas comerciales y campos de Producto salvo código quedó idéntica; la fuente permaneció idéntica por SHA-256. Repetir la migración no reasigna. Un trigger de fallo sintético en el segundo producto demostró rollback completo del esquema, datos y registro EF; retirar el fallo permitió reintentar correctamente.

El resolver acepta nuevo/antiguo/fabricante sin duplicar productos ni inventario; las ambigüedades preexistentes producen excepción controlada, nunca una selección silenciosa. Las búsquedas con límite y el catálogo paginado incluyen alias manteniendo la elegibilidad de maestros recibidos/disponibles y la privacidad. El [procedimiento previo de respaldo y recuperación](../deployment/deployment.md#migración-de-códigos-de-producto) exige copia consistente y ensayo aislado; el Down bloquea eliminar referencias emitidas y requiere recuperar respaldo y aplicación compatibles.

### Archivos y formatos

Excel NIIMBOT: encabezados exactos en fila 1 `Nombre`, `Atributos`, `Precio`, `CodigoInterno`; una fila por producto, celdas de texto, código exacto, sin metadatos ni Copias. Precio `Q150.00` o «Consultar precio»; atributos presentes con descripción, sin vacíos ni duplicados. Los demás reportes Excel conservan su formato.

PDF y SVG usan el mismo plan de 50 × 30 mm, margen 2 mm y 203 dpi: nombre completo, atributos presentes, precio y Code 128 B/C, sin valor del código como texto. Módulos de dos puntos, zonas silenciosas de diez módulos por lado, altura mínima 8 mm y rechazo completo del PDF si el contenido no cabe. Una fuente DejaVu normal/negrita con licencia incorporada evita métricas cero en Skia Linux sin fontconfig; el SVG usa sus contornos y el PDF su fuente embebida. Se detectó y corrigió el redondeo del MediaBox de Skia, verificando dimensiones con tolerancia inferior a 0.001 pt en pruebas. Referencia técnica del [redondeo en Skia m151](https://github.com/google/skia/blob/chrome/m151/src/pdf/SkPDFDocument.cpp) y [contornos SKFont](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.skfont.gettextpath?view=skiasharp).

UI sin selector de copias: selección, revisión compartida, Excel/PDF válido y confirmación manual. Los lotes versión 1, snapshots y resultados anteriores se conservan consultables; la actualización explícita crea otro lote versión 2 con una fila por producto. Exportar no marca impresión.

### Validación de esta actualización

- Compilación final: 0 errores y 0 advertencias. EF sin diferencias de modelo pendientes de migración.
- Área ampliada de etiquetas/migración/productos/medidas: **61 correctas, 0 fallidas y 0 omitidas**, incluida búsqueda pública por alias con límite y elegibilidad. Registro `area-cierre.trx`.
- Regresión de cierre: **1108 correctas, 0 fallidas y 0 omitidas**, en 2 min 40 s, con máximo cuatro hilos xUnit y sin navegadores simultáneos. Registro `regresion-cierre.trx`. Una ejecución anterior interrumpida por SIGTERM no produjo resultado y fue repetida; no se cambió configuración de producto.
- `npm ci`, `npm run css:build` y 140 pruebas JS correctas; se conserva el vendor fijado del scanner, sin nueva dependencia de runtime ni de navegador en package/lockfile.
- QA óptico existente: 80 comprobaciones, 28 decodificaciones a 320/390/768/1440 px, sin errores. QA markup operativo: 84 estados (21 por ancho), tres pruebas .NET de HTML real correctas.
- `npm run qa:etiquetas`: cinco escenarios completos, incluidos arranque real sobre copia de esquema anterior, alta de código corto, tres productos con/sin atributos y nombre largo, descargas XLSX/PDF, nueve escaneos (nuevo/alias/fabricante × Inventario/Venta Directa/Nueva Compra), lote antiguo y regeneración explícita. Confirmación de impresión simulada solo sobre el lote sintético; dos unidades y una venta histórica intactas.
- `npm run qa:finanzas`: seis escenarios existentes correctos, incluidas apertura/ajustes, CF, devoluciones, costos, catálogo y etiquetas actualizadas, con saldo final preservado. No se modificó lógica financiera.
- Chromium 141.0.7390.37 y Playwright 1.56.1, móvil 390 y escritorio 1440 px sin overflow ni errores JS. Inspección visual de ambas capturas y del PDF rasterizado a 203 dpi; lectura óptica del PNG generado desde el PDF con el decoder existente. No equivale a papel impreso.
- Diff completo y whitespace revisados; lista de archivos de esta actualización al final.

Evidencia local ignorada por Git: `.artifacts/etiquetas-codigos-resultados/` (build/TRX/EF/QA), `.artifacts/etiquetas-codigos-20261129/` (base sintética anterior y muestras PDF/SVG), `.artifacts/etiquetas-codigos-browser/1796011781954/` (XLSX, PDF, PNG 203 dpi, capturas, informe y copia migrada) y `.artifacts/finanzas-productos/1796011951174/`. `npm run qa:etiquetas` genera sus propios fixtures si no se indica `ETIQUETAS_QA_DIRECTORY`; requiere build previo y las variables Playwright ya documentadas. Las cuentas e imágenes de QA son sintéticas; no se registran secretos reales.

### Pendientes físicos y operativos

En NIIMBOT importar el nuevo XLSX, comprobar cuatro encabezados, una fila por producto y contenido exacto. Vincular Nombre/Atributos/Precio a texto y CodigoInterno a Code 128 con texto legible desactivado; elegir copias en NIIMBOT. Probar precio positivo/cero, atributos completos/ausentes y nombre largo sobre consumible 50 × 30 mm, márgenes, alineación y legibilidad. Si se usa PDF, imprimir al 100 % sin ajustar a página.

Escanear el papel nuevo, etiquetas antiguas y códigos de fabricante en iPhone con los tres módulos; registrar impresora, consumible, iOS, navegador y versiones. Confirmar manualmente solo impresiones efectuadas. La compatibilidad física queda pendiente del usuario; la aceptación previa del scanner no la sustituye. No se ejecutó ni se autoriza aquí la migración sobre producción, la migración de costos reales ni cambios de roles.

### Inventario de archivos modificados en esta actualización

**Aplicación, dominio, persistencia y etiquetas**

- `src/ResellManager.Application/Common/CodigosInternos.cs`
- `src/ResellManager.Application/Interfaces/IEtiquetasService.cs`
- `src/ResellManager.Domain/Entities/CodigoAnteriorProducto.cs`
- `src/ResellManager.Infrastructure/Persistence/Configurations/CodigoAnteriorProductoConfiguration.cs`
- `src/ResellManager.Infrastructure/Persistence/Migrations/20261130032356_CodigosProductosCortos.Designer.cs`
- `src/ResellManager.Infrastructure/Persistence/Migrations/20261130032356_CodigosProductosCortos.cs`
- `src/ResellManager.Infrastructure/Persistence/Migrations/ResellManagerDbContextModelSnapshot.cs`
- `src/ResellManager.Infrastructure/Persistence/ResellManagerDbContext.cs`
- `src/ResellManager.Infrastructure/ResellManager.Infrastructure.csproj`
- `src/ResellManager.Infrastructure/Resources/Etiquetas/DejaVuSans-Bold.ttf`
- `src/ResellManager.Infrastructure/Resources/Etiquetas/DejaVuSans.ttf`
- `src/ResellManager.Infrastructure/Resources/Etiquetas/LICENSE.txt`
- `src/ResellManager.Infrastructure/Services/AtributosEtiquetas.cs`
- `src/ResellManager.Infrastructure/Services/CatalogoPublicoService.cs`
- `src/ResellManager.Infrastructure/Services/Codigo128Etiquetas.cs`
- `src/ResellManager.Infrastructure/Services/CodigosProducto.cs`
- `src/ResellManager.Infrastructure/Services/DisenoEtiquetas.cs`
- `src/ResellManager.Infrastructure/Services/EtiquetasService.cs`
- `src/ResellManager.Infrastructure/Services/FuentesEtiquetas.cs`
- `src/ResellManager.Infrastructure/Services/InformeArchivos.cs`
- `src/ResellManager.Infrastructure/Services/MasterDataServices.cs`
- `src/ResellManager.Web/Components/Pages/EtiquetasPagina.razor`
- `src/ResellManager.Web/Finanzas/FinanzasEndpoints.cs`
- `src/ResellManager.Web/wwwroot/css/tailwind.css`

**Pruebas y arneses QA**

- `tests/ResellManager.Tests/AutenticacionIntegracionTests.cs`
- `tests/ResellManager.Tests/CatalogoV14MigracionTests.cs`
- `tests/ResellManager.Tests/CodigosProductosCortosTests.cs`
- `tests/ResellManager.Tests/CompraProductoFlujoTests.cs`
- `tests/ResellManager.Tests/CreacionPedidoProductoTests.cs`
- `tests/ResellManager.Tests/EtiquetasNiimbotTests.cs`
- `tests/ResellManager.Tests/FormularioUxTests.cs`
- `tests/ResellManager.Tests/ProductoMedidasTests.cs`
- `tests/ResellManager.Tests/ProductosOperacionesTests.cs`
- `tests/ResellManager.Tests/TestDatabase.cs`
- `tests/etiquetas-codigos.browser.mjs`
- `tests/finanzas-productos.browser.mjs`

**Documentación y comandos de proyecto**

- `CHANGELOG.md`
- `ROADMAP.md`
- `docs/09_Backlog.md`
- `docs/11_DecisionesDeDiseño.md`
- `docs/14_Alcance_V1.md`
- `docs/15_CodigosYCanalesVenta.md`
- `docs/18_Fase510_CierreV1.md`
- `docs/19_V2_Pendientes.md`
- `docs/25_CatalogoPublicoBackend.md`
- `docs/architecture/persistence.md`
- `docs/auditorias/movimientos-ajustes-cf-productos-20261123.md`
- `docs/deployment/deployment.md`
- `docs/modules/operaciones-financieras-y-productos.md`
- `docs/modules/productos.md`
- `docs/modules/requisitos-productos-catalogo-etiquetas-costos.md`
- `docs/modules/scanner-operativo-v2-1.md`
- `docs/planes/movimientos-ajustes-cf-y-productos.md`
- `package.json`

## Ajuste incremental de Copias y scanner — 30/11/2026

Tarea independiente sobre la base `d158aa0` de `feature/movimientos-ajustes-cf-productos`, cuya implementación anterior fue comprobada por el usuario en Preview. Código y pruebas del ajuste conservados en `f55a473`. Se implementan únicamente cantidades por producto vinculables al Excel NIIMBOT y scanner junto al buscador de Etiquetas. El usuario autorizó al terminar hacer push exclusivamente a esta misma rama. No se realiza PR, merge ni despliegue.

### Reutilización y cambios

| Ya existía | Ajuste realizado |
| --- | --- |
| `ProductoBuscador` con debounce, resultados seleccionables y `IProductoService.BuscarAsync` por nombre parcial, código actual, fabricante y alias | Se conserva su implementación y se integra con la selección del scanner. |
| `CopiasEtiquetaInput`/`FilaEtiquetaDto.Copias`, validación backend 1–1000 y escritor Excel con tipos numéricos | Se elimina la normalización a 1, se guarda la cantidad elegida por producto y se añade el entero al Excel mediante ese mismo escritor, sin tocarlo. |
| `BarcodeScanner` e `IConsultaProductoCodigoBarras`, con resolver local que rechaza ambigüedades | La página usa directamente ambos componentes existentes, sin nuevo lector ni biblioteca. El resultado queda seleccionado para agregar explícitamente. |
| Lotes snapshot versión 2, idempotencia, diseño SVG/PDF 50 × 30 mm y confirmación manual | Se conserva el formato del snapshot y los lotes anteriores; el total suma copias. El PDF sigue con una página por producto y su composición permanece igual. |

La selección admite 500 productos distintos como antes. Cada fila nueva inicia con una copia; se edita allí entre 1 y 1000 enteros, con total automático. Cantidades vacías, fraccionarias, cero, negativas o fuera de rango bloquean preparar. El servidor valida los límites. Cambiar una cantidad o producto del borrador retira la exportación preparada hasta volver a preparar; el snapshot anterior permanece intacto.

Escanear una repetición informa que el producto ya fue agregado y permite editar su fila, sin duplicarla ni incrementar copias. Cancelar el scanner, un código inexistente o uno ambiguo conserva filas, cantidades y selección previa. El componente compartido descarta resultados tardíos tras cancelar. No se agregan altas ni búsquedas externas.

Excel final: **Nombre | Atributos | Precio | CodigoInterno | Copias**, encabezados en fila 1 y una fila por producto. Se conserva orden/formato de los cuatro campos previos. Copias se escribe como entero numérico (`<v>5</v>` con tipo numérico predeterminado de XLSX), nunca como inlineStr; se vincula a la cantidad de impresiones en NIIMBOT y no a texto físico. Ejemplo de QA: tres filas con 5/3/1 copias → total 9. SVG/PDF conservan tres diseños/páginas, sin imprimir la cantidad.

La revisión del diff confirma que migraciones, entidades, formato de códigos, resolver/buscador/scanner compartidos, diseñador de etiquetas, reglas financieras, inventario, ventas, costos y variantes permanecen sin modificaciones. Los archivos de `chore/agent-workflow` se verifican por huellas de status y diffs preparados/no preparados respecto al inicio; se conservan ajenos a esta tarea. Todos los datos de pruebas son sintéticos.

### Validación de este ajuste

- Build: 0 errores y 0 advertencias. `npm ci`, CSS generado y 140 pruebas JS correctas.
- Área: **39 correctas, 0 fallidas y 0 omitidas**, incluidos nombre parcial/códigos/alias, scanner real del componente, repetidos, cancelación y resultado tardío, inexistente/ambiguo, cantidades predeterminadas/editables/inválidas, total, snapshot y XML Excel numérico. Una comparación SVG entre 1 y 1000 copias confirma diseño impreso idéntico.
- Regresión completa: **1131 correctas, 0 fallidas y 0 omitidas**, en 2 min 38 s, máximo cuatro hilos xUnit y sin navegador simultáneo. Registro `regresion.trx`.
- QA óptico compartido: 80 comprobaciones, 28 decodificaciones, cuatro anchos 320/390/768/1440, sin errores. QA markup operativo: tres pruebas .NET y 84 estados correctos.
- `npm run qa:etiquetas`: ocho escenarios completos sobre base sintética, con cuatro búsquedas manuales, selección por cámara simulada, repeticiones por código nuevo/alias/fabricante, cancelación conservando selección, código inexistente, copias 5/3/1, cantidades inválidas, XML numérico, PDF y nueve escaneos de regresión en los tres módulos operativos. Dos unidades y una venta históricas permanecen intactas; no hay errores JS ni overflow a 390/1440 px.
- `npm run qa:finanzas`: seis escenarios existentes correctos con saldo final preservado; se adapta únicamente su aserción del control de copias de etiquetas.
- Revisión visual de las capturas móvil/escritorio de selección y vista previa. Chromium 141.0.7390.37 y Playwright 1.56.1, instalación externa ya disponible; cámara y confirmación de impresión simuladas sobre datos de QA.

Evidencia local ignorada por Git: `.artifacts/etiquetas-copias-scanner-resultados/` (build, área, JS, QA y TRX completo), `.artifacts/etiquetas-copias-scanner-browser/1796098815056/` (XLSX numérico, PDF, capturas e informe) y `.artifacts/finanzas-productos/1796098974075/`. El arnés existente conserva comprobaciones de la base sintética/códigos como regresión; no se vuelve a implementar ni modificar su migración.

La importación e impresión físicas del **archivo actualizado** con vinculación de Copias en NIIMBOT quedan pendientes del usuario. La lectura de cámara real y papel no se certifica mediante fixtures ni Preview.

### Archivos de este ajuste

- `CHANGELOG.md`
- `ROADMAP.md`
- `docs/09_Backlog.md`
- `docs/19_V2_Pendientes.md`
- `docs/auditorias/movimientos-ajustes-cf-productos-20261123.md`
- `docs/modules/operaciones-financieras-y-productos.md`
- `docs/modules/productos.md`
- `docs/modules/requisitos-productos-catalogo-etiquetas-costos.md`
- `docs/modules/scanner-operativo-v2-1.md`
- `docs/planes/movimientos-ajustes-cf-y-productos.md`
- `src/ResellManager.Infrastructure/Services/EtiquetasService.cs`
- `src/ResellManager.Web/Components/Pages/EtiquetasPagina.razor`
- `src/ResellManager.Web/wwwroot/css/tailwind.css`
- `tests/ResellManager.Tests/EtiquetasNiimbotTests.cs`
- `tests/ResellManager.Tests/EtiquetasSeleccionTests.cs`
- `tests/ResellManager.Tests/ProductosOperacionesTests.cs`
- `tests/etiquetas-codigos.browser.mjs`
- `tests/finanzas-productos.browser.mjs`


## Retirada de autorización administrativa temporal — 02/12/2026, Guatemala

Base de trabajo `2f7d93e8fdb9742767a8f82a1e2b26d97c21eca9`, en la misma rama `feature/movimientos-ajustes-cf-productos`, inicialmente limpia. Las referencias locales `origin/develop` y `origin/main` coinciden en `687dd2a`; la rama tiene 17 commits adicionales. El fetch no pudo escribir `FETCH_HEAD` porque los metadatos del worktree están fuera de las rutas escribibles; la consulta remota posterior también falló por resolución DNS. La base remota actual no quedó verificada.

Cualquier cuenta Identity autenticada puede preparar/confirmar apertura, ajustar/revertir y completar el flujo de anulación CF, incluidas sus exportaciones. Se conserva la autenticación real, el actor de auditoría, la apertura única y el bloqueo por ventas/pagos/movimientos previos, las validaciones monetarias, los estados y las transacciones. `AdministradorId` conserva el nombre persistido y registra al responsable de la decisión. La lista `SeguridadOperaciones:AdministradoresIds` mantiene su efecto sobre costos; no se modificaron otras autorizaciones ni se añadieron roles, permisos, modelos o migraciones. Las comprobaciones administrativas anteriores de este registro son evidencia histórica, sustituidas para el alcance financiero indicado por el [contrato vigente](../modules/operaciones-financieras-y-productos.md#autorización-y-acceso).

Validación de esta actualización:

- Compilación de la solución con .NET SDK 10.0.115, un proceso MSBuild y reutilización de nodos desactivada: **0 advertencias y 0 errores**. La invocación inicial paralela terminó sin diagnóstico útil; la ejecución con un proceso sí completó la compilación.
- La invocación estándar de pruebas del área con `dotnet test` abortó antes de ejecutar casos por `SocketException (13): Permission denied` en la comunicación local de VSTest. Se utilizó un ejecutor temporal basado en `XunitFrontController` 2.5.3, sin sockets, con máximo cuatro hilos, conservando fixtures, descubrimiento, teorías y aserciones de xUnit. No se cambió el proyecto ni se añadieron dependencias. El host web de pruebas usa su servidor en memoria y una raíz de contenido explícita; los primeros intentos del ejecutor fallaron por ubicación/raíz del host, antes de corregir su configuración temporal.
- Área de finanzas, CF, autenticación web, concurrencia y costos: **64 correctas, 0 fallidas y 0 omitidas**. Se verifican operación sin concesión administrativa, identidad en auditoría, rechazo anónimo, exportaciones privadas XLSX/PDF, unicidad de apertura, bloqueo por cada tipo de actividad previa y conservación de restricciones de costos. Las dos comprobaciones adicionales de actor real en petición/circuito se incluyen en la regresión posterior.
- Regresión completa con el mismo ejecutor xUnit temporal, sobre los binarios de la compilación final: **1156 correctas, 0 fallidas y 0 omitidas**, sin errores del framework, en 162 segundos. Incluye recuperación del actor Identity real sin concesión administrativa tanto desde petición HTTP como desde circuito.
- JavaScript: **8 archivos de pruebas correctos**, sin fallos. El script de QA financiero también pasa la comprobación de sintaxis.
- El QA de navegador móvil/escritorio no pudo iniciar: el entorno deniega abrir un puerto local (`listen EPERM` en `127.0.0.1`). El script se adaptó para recorrer apertura, ajuste/reversión, anulación CF y ocho exportaciones sin IDs administrativos, y activar esa configuración únicamente al comenzar la regresión de costos. Esta actualización no acredita un circuito real ni validación visual responsive; quedan pendientes en un entorno con puertos locales disponibles.
- No se modificaron estilos ni assets generados. Las cuentas y bases usadas por las pruebas son sintéticas. No se hizo push, merge ni despliegue. El worktree no permite escribir los metadatos Git externos: los cambios quedan sin commit local.

Evidencia local ignorada por Git: `.artifacts/autorizacion-20261202/` conserva compilación final, aborto estándar de VSTest, resultados del área y regresión xUnit, pruebas JS, intento de QA y código del ejecutor temporal. Diff completo, enlaces locales de los documentos afectados y `git diff --check` revisados.

## UX de apertura de cartera — 02/12/2026, Guatemala

Cambios sobre `a1c4fe49751fe165735cfbd1a9b0e3dcd063264a`, en la misma rama `feature/movimientos-ajustes-cf-productos`, inicialmente limpia. Las referencias locales de main/develop coinciden en `687dd2a85db6d49a4e89e64727adcd271fa409cf`, con 18 commits adicionales en la rama. `git fetch origin` quedó bloqueado al escribir `FETCH_HEAD` en los metadatos externos de solo lectura del worktree; no se verificó la base remota actual. No se creó commit ni se hizo push, merge o despliegue.

La captura de `/clientes/apertura` reutiliza `ClienteBuscador`, envía la identidad real de la selección y separa el modo cliente nuevo. Incluye limpieza de selección/captura sin borrar el borrador. Se ajustaron mínimos de ancho, columnas, archivo, salto de líneas de la plantilla/textos y paginación. El ajuste de `box-sizing` de botones, incluidos los resultados del buscador, está aislado a esta página; no se ocultó contenido mediante overflow global. [Contrato vigente](../modules/operaciones-financieras-y-productos.md#apertura-de-cartera).

Validación técnica de esta actualización:

- `npm ci` y `npm run css:build`: correctos; CSS generado conservado, sin edición manual ni nuevas dependencias.
- `dotnet build ResellManager.sln -m:1 -nr:false`: correcto, **0 advertencias y 0 errores**, incluidos los tres casos nuevos `AperturaCarteraUiTests`. El intento inicial con paralelismo predeterminado terminó sin diagnóstico útil; la ejecución con un proceso completó la compilación.
- `npm run test:js`: **8 archivos correctos**, 0 fallidos/omitidos. `node --check tests/finanzas-productos.browser.mjs`: correcto.
- Pruebas .NET del área (apertura UI, finanzas, buscadores, clientes, autenticación y concurrencia): **bloqueadas, ningún caso ejecutado**. VSTest aborta con `SocketException (13): Permission denied` al crear su comunicación local. La invocación se repitió sobre los binarios finales con el mismo bloqueo; no se usó otro ejecutor ni se intentaron soluciones complejas. La regresión completa queda sin ejecutar en esta actualización. Los resultados de las secciones anteriores son evidencia histórica.
- `npm run qa:finanzas`, usando el módulo Playwright externo ya disponible: **bloqueado antes de arrancar aplicación o navegador**, por `listen EPERM: operation not permitted 127.0.0.1`. El arnés ahora propaga el error de reserva de puerto, en lugar de terminar con un await pendiente. No hay capturas nuevas ni certificación visual/responsive o de teclado de este cambio.
- Diff completo, referencias al comportamiento anterior, enlaces locales y `git diff --check`: revisados. No se modificaron servicios financieros, contratos, autenticación, modelos ni migraciones.

El QA financiero actualizado usa únicamente cuentas, SQLite y archivos sintéticos. Queda pendiente ejecutarlo desde una terminal normal con puertos locales y Chromium disponibles. El recorrido preparado comprueba:

- [ ] Buscar por nombre y teléfono, seleccionar con Tab/Enter sin ID ni campos personales manuales, cerrar resultados con Escape e invalidar la selección al editar la búsqueda.
- [ ] Limpiar/cambiar selección conservando deuda/observación y reiniciar la captura tras agregar; limpiar captura sin perder el borrador ni sus totales.
- [ ] Cliente nuevo con nombres/apellidos largos, captura manual y recarga del borrador sin alta anticipada; quitar una fila y confirmar el alta únicamente al cierre.
- [ ] Plantilla abierta, búsqueda/resultados, selección, cliente nuevo, archivo con nombre largo, CSV de 51 filas, ambas páginas, error de importación conservando el borrador y apertura confirmada: capturas y límites de controles/documento a **320/390/1440 px**, sin ocultación de overflow.
- [ ] Conservar autenticación real, saldo de Q1,250 del cliente original, apertura global/corte, XLSX/PDF y el resto del recorrido financiero existente. El lote final suma Q1,275 al incluir Q25 del cliente nuevo; las filas Q0 no crean clientes.

Comandos para completar la validación pendiente fuera del aislamiento, sobre la compilación final:

```bash
dotnet test ResellManager.sln --no-build --filter 'FullyQualifiedName~AperturaCarteraUiTests|FullyQualifiedName~FinanzasTests|FullyQualifiedName~BuscadoresContextualesTests|FullyQualifiedName~ClienteModuloTests|FullyQualifiedName~AutenticacionIntegracionTests|FullyQualifiedName~ConcurrenciaOperacionTests'
SCANNER_PLAYWRIGHT_MODULE=/tmp/resellmanager-etiquetas-browser/node_modules/playwright/index.mjs npm run qa:finanzas
```

Evidencia local ignorada por Git: `.artifacts/apertura-ux-20261202/` conserva los logs de compilación, JavaScript, VSTest bloqueado y QA bloqueado. Los tres casos nuevos verifican identidad real frente a datos manuales antiguos, limpieza/cambio sin perder filas y recuperación de borrador CSV con cliente nuevo, pero **solo se acredita su compilación** hasta ejecutar VSTest fuera del aislamiento.

### Revalidación desde terminal normal — 02/12/2026

- VSTest del área, sobre los binarios finales: **60 correctas, 0 fallidas, 0 omitidas**, incluidas las tres pruebas nuevas de apertura. La limitación de sockets del entorno aislado no se reprodujo desde la terminal normal.
- QA financiero completo en circuito Blazor real y base sintética: **9 escenarios correctos, 0 errores**. Se verificaron búsqueda por nombre/teléfono, navegación por teclado, selección sin recapturar identidad, nuevo cliente, limpieza, borrador, CSV, paginación, confirmación global, ajustes/reversiones, CF, exportaciones, costos y etiquetas. El control de límites del documento y de los elementos pasó a 320/390/1440 px; se conservaron 24 capturas de apertura. No implica prueba física en iPhone ni de impresión.
- Playwright 1.56.1 no admite instalar Chromium en Ubuntu 26.04; se reutilizó Chrome for Testing 155.0.8059.79 ya disponible, mediante una ruta temporal de navegador. Se fijó la cultura en-US solo para la ejecución del QA porque las aserciones monetarias existentes esperan coma de miles/punto decimal. Se ajustaron los nombres sintéticos de la prueba a los 100 caracteres que admite el formulario. No se modificó la cultura ni la lógica de producción.
- Evidencia local: `.artifacts/apertura-ux-20261202/terminal-tests.log`, `terminal-browser-final.log` y `.artifacts/finanzas-productos/1796235403459/report.json` y capturas. Los bloqueos de la sección anterior corresponden al aislamiento de Codex y quedan superados para estas pruebas de área y navegador. No se ejecutó nuevamente toda la suite .NET en esta revisión. Sin commit, push ni despliegue.

## Correcciones de aceptación de reversión y variantes — 02/12/2026

Implementadas sobre `feature/movimientos-ajustes-cf-productos`, base de esta revisión `4c050a2`, sin commit, push, merge ni despliegue. Los archivos estaban limpios al iniciar. Las referencias locales `origin/develop` y `origin/main` son antecesoras de HEAD (0 exclusivos frente a 19 de la rama); el fetch se intentó y falló porque `FETCH_HEAD` pertenece a los metadatos de otro worktree, montados en solo lectura. La comparación no certifica el estado remoto actual.

Cambios y contratos: [reversión](../modules/operaciones-financieras-y-productos.md#movimientos-ajustes-y-saldo), [selector público](../modules/operaciones-financieras-y-productos.md#lecturas-públicas) y [API pública](../25_CatalogoPublicoBackend.md). No se cambian reglas financieras, elegibilidad comercial, modelos EF, migraciones ni infraestructura. El dato de reversión aplicada procede de servidor y contempla compensaciones fuera de filtros/página; la validación transaccional sigue siendo la autoridad final.

Validación realizada en el aislamiento:

- `npm ci` y `npm run css:build`: correctos; CSS generado conservado, sin edición manual.
- `dotnet build ResellManager.sln --no-restore --disable-build-servers -m:1 -p:UseSharedCompilation=false`: correcto, **0 advertencias y 0 errores**, incluidas las pruebas nuevas. Se hizo restore en la compilación inicial. La primera compilación detectó el namespace faltante del componente y una posterior un error de sintaxis en una prueba; ambos corregidos antes de la compilación satisfactoria.
- `npm run test:js`: **8 archivos de pruebas correctos**, 0 fallidos. No cambió JS de producción.
- `node --check tests/finanzas-productos.browser.mjs`: correcto.
- `dotnet test` del área: **bloqueado antes de ejecutar casos**. Con un solo nodo llega a VSTest, que aborta por `SocketException (13): Permission denied` al crear su canal TCP. La invocación sin limitar nodos falla antes por la misma restricción de sockets en MSBuild. No se empleó ejecutor alternativo ni se acredita una suite .NET completa.
- `npm run qa:finanzas`, con el módulo Playwright externo existente: **bloqueado antes de arrancar aplicación o navegador**, `listen EPERM: operation not permitted 127.0.0.1`. No hay capturas nuevas ni aceptación visual de estas correcciones. Las validaciones anteriores de Preview/terminal pertenecen al comportamiento previo y no acreditan estos cambios.

Pruebas compiladas, todavía pendientes de ejecución:

- `ReversionAjusteTests`: render del contexto original, importe inverso fijo formateado y motivo requerido; motivo obligatorio; revisión y cancelación sin escrituras; éxito con original/compensación conservados; rechazo por saldo concurrente; doble envío bloqueado; resultado incierto con reintento de la misma clave/contenido; filtros, página, borrador y clave de creación conservados al abrir/cancelar/guardar. `FinanzasTests` verifica el indicador aplicado aun filtrando solo Ajuste con una fila.
- `CatalogoUiTests`: tarjeta propia, atributos diferentes y extra variable sin leer el texto legado, comunes omitidos, precio por opción/consulta, agotadas con y sin imagen sin enlace, activa por `aria-current` incluso agotada, y ausencia de selector con cero/una opción.
- `ProductosOperacionesTests`: proyección estructurada desde maestros/extras, precio e imagen propios y maestro nunca recibido excluido.
- `CatalogoPublicoEndpointsTests`, caso `...REG_AC_02`: campos públicos exactos, detalle agotado por URL, disponible/vendida/reservada en el mismo grupo, agotadas con y sin imagen, imágenes/miniaturas públicas con la misma elegibilidad y sin rutas privadas; maestro nunca recibido excluido de grupo, detalle e imagen. Las validaciones de imagen ausente/ruta inválida/ajena también prueban `?miniatura=true`.

QA de navegador preparado en `tests/finanzas-productos.browser.mjs`, con SQLite/cuentas/imágenes exclusivamente sintéticos:

- Reversión a **320/390/1440 px**: diálogo visible inmediatamente, límites del diálogo/documento, foco inicial y retorno, motivo vacío/error, revisión de saldos, cancelar y Escape sin efectos, borrador conservado, éxito en segundo circuito y error de otra revisión obsoleta al confirmar el mismo original, filtros conservados y segunda reversión deshabilitada.
- Selector a **320/390/1440 px**: desplazamiento local, documento sin overflow, miniatura propia/placeholder, agotadas con y sin imagen, precio/consulta y atributos distintos/extras, comunes omitidos, navegación/activa y URL directa agotada, grupo sin selector. Esta parte usa respuestas públicas sintéticas; las pruebas HTTP anteriores certifican los datos reales cuando se ejecuten. La respuesta sintética nunca sustituye la comprobación de elegibilidad del servidor.

**REG-AC-02:** se revisaron en código las proyecciones y rutas públicas de detalle/imágenes y se añadieron controles explícitos para API y acceso directo agotado. **Queda pendiente ejecutar estas pruebas y revisar junto con el responsable la API pública y las URLs de agotados en Preview; no se declara este control cerrado ni aceptado.**

Para ejecutar desde terminal normal, sobre esta compilación final:

```bash
dotnet test ResellManager.sln --no-build --filter 'FullyQualifiedName~ReversionAjusteTests|FullyQualifiedName~FinanzasTests|FullyQualifiedName~Catalogo|FullyQualifiedName~ProductosOperacionesTests|FullyQualifiedName~RevisionOperacionesTests'
SCANNER_PLAYWRIGHT_MODULE=/tmp/resellmanager-etiquetas-browser/node_modules/playwright/index.mjs npm run qa:finanzas
```

El QA existente espera cultura en-US para cifras y necesita un navegador compatible instalado/configurado mediante `SCANNER_BROWSER_CHANNEL`, como en la validación anterior de terminal. No se cambia la cultura ni el navegador de producción. Tras las pruebas del área corresponde ejecutar la suite .NET completa por afectar contratos entre módulos. Evidencia del aislamiento en `.artifacts/aceptacion-reversion-variantes-20261202/`: logs de build, pruebas bloqueadas y navegador bloqueado; no contiene datos reales.

### Validación desde terminal normal — reversión y variantes

- Compilación posterior a los ajustes de pruebas: **0 errores y 0 advertencias**. VSTest funciona fuera del aislamiento. Primera ejecución del área: 195 correctas, 2 fallidas por comparación textual de GUID (SQLite devuelve mayúsculas); se corrigieron las dos aserciones para comparar GUID tipados, conservando las comprobaciones de importe, identidad y reversión. No se modificó la lógica de producción durante esta validación.
- Reejecución de casos críticos de reversión, finanzas y HTTP REG-AC-02: **7 correctas, 0 fallidas, 0 omitidas**. Incluye campos comerciales permitidos, exclusión de maestros nunca recibidos, miniaturas propias, ausencia de datos privados, detalle agotado y coherencia con listado sobre SQLite sintético real.
- QA financiero completo en Chrome for Testing 155.0.8059.79, Playwright 1.56.1 y cultura en-US: **11 escenarios correctos, 0 errores de página**. Se corrigió el locator del filtro Tipo en el script (la etiqueta implícita incluye opciones). Diálogo de reversión validado a 320/390/1440 px, incluida concurrencia de dos circuitos. Selector de variantes validado a los tres anchos con respuestas sintéticas de la API; la prueba HTTP anterior comprueba la proyección y elegibilidad reales independientemente. Se conservaron 63 capturas. No se acredita aceptación física en iPhone ni revisión conjunta del Preview.
- Evidencia: `.artifacts/aceptacion-reversion-variantes-20261202/terminal-area.log`, `terminal-build.log`, `terminal-critical.log`, `terminal-browser-3.log` y `.artifacts/finanzas-productos/1796250372463/report.json` y capturas. La ejecución usa cuentas, imágenes y bases exclusivamente sintéticas.
- La comprobación técnica local REG-AC-02 pasó; queda pendiente revisión conjunta de API y enlaces agotados en Preview antes del cierre. Sin commit, push, merge o despliegue.
- Regresión .NET completa: **1168 correctas, 0 fallidas, 0 omitidas** con `LANG=en_US.UTF-8 LC_ALL=en_US.UTF-8 dotnet test ResellManager.sln --no-build` (4 m 32 s). Con cultura local es-ES, 1166 correctas y 2 fallidas en `PagoBusquedaRevisionTests` por conversión del límite decimal `0.01` de `RangeAttribute` en `PagoFormModel.cs`, presente antes de esta revisión. No se cambió ese módulo ni la cultura de producción; queda como hallazgo de compatibilidad regional separado. Evidencia: `terminal-suite.log` y `terminal-suite-en-US.log` en el directorio indicado.
