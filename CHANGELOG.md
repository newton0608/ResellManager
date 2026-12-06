# Changelog

Las fechas siguientes corresponden a creación de tags; no son fechas exactas de despliegue. Las GitHub Releases pueden publicarse después usando esos mismos tags, por lo que la fecha de una Release tampoco debe confundirse con la fecha de despliegue.

## v1.6.0 — Gestión de productos (sin publicar)

- Precio e imagen principal desde un producto: alcance seguro individual, grupo
  activo o subconjunto explícito, con revisión de afectados y conservación de galería.
- Selección múltiple en listado para precio, portada, archivo o borrado de errores
  sin dependencias; restauración desde archivados y exclusión de operaciones nuevas
  y catálogo público, conservando historial financiero y códigos emitidos.
- Lotes atómicos, revisión de elegibilidad, versiones e idempotencia; auditoría de
  precios, compensación de imágenes y miniaturas con limpieza por referencias.
- Gestión centralizada de grupos con pestañas y conteos globales, selección de
  miembros, sugerencias sin vínculo automático, renombrado y disolución segura.
- Vista cotidiana individual/agrupada, contexto de variantes bajo filtros,
  miniaturas existentes y precios comunes o rango sin sincronización implícita.
- Selección de variantes desde Etiquetas con copias independientes, deduplicación,
  agotados manuales, cancelación segura y revalidación sin impresión automática.
- Alta de varias variantes desde un producto, sin copiar stock/historial/código
  comercial; copia opcional de galería con compensación y códigos internos nuevos.
- Tallas de calzado convencional/hombre/mujer/unisex con dos campos decimales
  exactos y presentación M6/W8, taxonomía estable validada por servidor y búsqueda
  por ambas tallas. Límites con contadores y conservación explícita de históricos.
- Migraciones aditivas y pruebas SQLite de integridad, concurrencia y regresión.
  [Contrato y límites de aceptación](docs/modules/gestion-productos-v1-6.md).

## Unreleased

Gestión de productos v1.6.0 está implementada en rama y descrita arriba; todavía sin publicar.

## v1.5.1 — tag del 04/12/2026 UTC (03/12/2026 en Guatemala)

Referencia: `3287af2a2d7e6100fbc701a0bb771e6ba3b14fb5`, árbol idéntico al candidato `d0f45df`. Desplegado el 03/12/2026 a las 23:41:06 en Guatemala mediante PR #35, sin migraciones. [Registro de producción](docs/deployment/produccion-v1-5-1-20261203.md). Aceptación funcional y física del hotfix pendiente.

- Hotfix de etiquetas: nombres largos en el diseño compartido de vista previa, PDF y B1 con hasta dos líneas, reducción de 8 a 6 pt y puntos suspensivos como último recurso. Reserva espacio para los demás elementos y conserva sus validaciones; mantiene íntegros atributos, datos, Excel y snapshots. Desplegado y verificado técnicamente; aceptación funcional y física pendiente. [Contrato y validación](docs/modules/etiquetas-b1.md#diseño-y-geometría).

## v1.5.0 — tag del 04/12/2026 UTC (03/12/2026 en Guatemala)

Referencia: `8bc5cb31bf1884124fd4066abd919e678eac7750`, árbol idéntico a `5c9f1ca` usado para construir la imagen desplegada el 03/12/2026 a las 22:59:44 en Guatemala. PR #31 y #32 fusionados. [Registro de producción](docs/deployment/produccion-v1-5-0-20261203.md). Aceptación general comunicada por el responsable; impresión física integrada pendiente.

- Etiquetas: el registro manual exitoso limpia selección, copias, lote y vista previa. La impresión directa completa registra el resultado y solo tras éxito cierra el diálogo y limpia la pantalla; conserva estado y protección contra duplicados ante errores o envíos parciales, y mantiene preferencias locales. [Contrato](docs/modules/etiquetas-b1.md#finalización-y-nuevo-lote).
- Etiquetas: búsqueda, selección y cantidades como flujo principal; impresión directa en diálogo adaptable con estado, vista previa, total y ajustes técnicos plegables. Conserva selección/conexión al cerrar y preferencias locales por dispositivo. Diseño único SVG/PDF/B1 con nombre/atributos a la izquierda, precio destacado, logo Virtuosa de contorno negro, división y código interno exacto legible debajo de las barras; mantiene 384 puntos imprimibles, Excel y protección contra duplicados. [Contrato y validación](docs/modules/etiquetas-b1.md).

- Docker: incluye el script de sincronización de etiquetas en la etapa Node antes de generar CSS, evitando `MODULE_NOT_FOUND`.

- Etiquetas: impresión directa opcional NIIMBOT B1 por Bluetooth/Bluefy y USB, con diseño actual de 50 × 30 mm/203 dpi adaptado al cabezal de 384 puntos, vista previa exacta, copias según existencias libres, densidad y desplazamientos. Reserva persistente por lote evita reenvíos ante doble clic, desconexión o recarga; conserva Excel/PDF y confirmación física manual. Verificada con simuladores; aceptación física integrada pendiente. [Contrato](docs/modules/etiquetas-b1.md).

- Movimientos: «Revertir ajuste» abre un diálogo accesible con original/cliente, importe inverso fijo, motivo, revisión del saldo y confirmación explícita; conserva filtros/borrador, informa éxito/error y bloquea doble envío y reversiones ya conocidas por servidor.
- Virtuosa: selector de variantes con tarjetas compactas desplazables, miniaturas propias, atributos diferenciadores estructurados, precio individual y activa destacada; agotadas sin enlace con rótulo sobre imagen/placeholder. Miniaturas públicas reutilizan WebP existentes manteniendo elegibilidad y privacidad. QA responsive y pruebas .NET de estas correcciones pendientes por sockets denegados en el aislamiento.

- Apertura global única de cartera mediante captura/CSV, ajustes y reversiones auditables, acceso con cualquier cuenta Identity autenticada y estado de cuenta con exportación XLSX/PDF.
- Apertura: selección de clientes por nombre/teléfono sin escribir ID ni recapturar su identidad, modo cliente nuevo y limpieza de captura conservando el borrador; controles, archivo, plantilla CSV, textos largos y paginación adaptados a móvil, sin ocultación global de contenido. QA responsive pendiente de ejecución fuera del entorno aislado.
- Retirada la autorización administrativa temporal de apertura, ajustes/reversiones y flujo completo de anulación CF, incluidas exportaciones; se conservan autenticación real, auditoría, validaciones financieras, estados y transacciones. La concesión por IDs sigue vigente para costos.
- Venta Directa transaccional e idempotente con Consumidor Final, datos opcionales, pagos mixtos, cambio y anulación aprobada con devolución real y clasificación de unidades.
- Precios móviles y filtros administrativos, variantes vinculadas, fichas agotadas por enlace directo y «Consultar precio» en Virtuosa Store.
- Códigos de Producto cortos `PRO-000001` ampliables, preferentemente por Id, con migración EF atómica, mapeo/alias inmutables y scanner compatible; conserva inventario y relaciones.
- Etiquetas por Producto: Excel NIIMBOT con encabezados en fila 1, una fila por producto con Copias numéricas enteras y cantidades editables (1–1000, total automático); atributos descritos, Q0 como «Consultar precio» y vista previa/PDF compartidos 50 × 30 mm con Code 128 (el diseño inicial sin texto inferior fue sustituido por el ajuste del 03/12/2026 descrito arriba). Valida márgenes y legibilidad antes del PDF; la impresión y lectura físicas NIIMBOT/iPhone permanecen pendientes.
- Etiquetas: scanner reutilizado junto al buscador manual; selección local por códigos actuales/fabricante/alias, sin duplicar filas ni incrementar copias al repetir una lectura y conservando el lote al cancelar o fallar.
- Costos desconocidos, migración acotada con respaldo/auditoría y notas de corrección con informes originales/revisados, sin utilidad ficticia.

Implementado y desplegado en v1.5.0. [Contratos y límites](docs/modules/operaciones-financieras-y-productos.md).

## v1.4.1 — tag del 22/10/2026

Referencia: `5e16db03067fa4f4c93227cb59ce713c4cf255c1`, exactamente el commit que originó la imagen desplegada el 22/10/2026 a las 19:11:59 UTC (13:11:59 en Guatemala). Integración mediante [PR #30](https://github.com/newton0608/ResellManager/pull/30). [Registro de producción y aceptación](docs/deployment/produccion-hotfix-productos-20261022.md). El cierre documental posterior no cambia el código ejecutado.

- Productos: listado administrativo con scroll infinito en lotes de 20, paginación SQL por cursor, búsqueda/categoría globales y reintento sin perder resultados.
- Productos: miniaturas WebP de 240 px en el listado y fotografía grande en detalle; caché privada con URLs versionadas, ETag y reintento acotado con fallback.
- Generación reanudable de miniaturas para fotografías existentes, sin cambiar originales ni esquema de datos.
- Regresión de navegación por nombre y botón en móvil/escritorio. Tras el despliegue, Pablo confirmó la mejora de velocidad y que el fallo de navegación desapareció; hotfix aceptado en producción. La causa original no se determinó de forma aislada.

## v1.4.0 — tag del 18/10/2026 UTC (17/10/2026 en Guatemala)

Referencia: `691b1ad6fe76e31dcdbe9889f5fb19fccc178c50`, exactamente el código desplegado el 17/10/2026 a las 22:23 en Guatemala. [GitHub Release](https://github.com/newton0608/ResellManager/releases/tag/v1.4.0) · [Registro de producción, respaldo y verificaciones](docs/deployment/produccion-v1-4-0-20261017.md). La versión global es `v1.4.0`; «V2.1» identifica el bloque funcional del scanner, no una release global `v2.1.0`.

- Correcciones de scanner V2.1 integradas en `develop` y `main` tras validación física confirmada por el usuario en iPhone 14 Plus con Brave (17/10/2026): compilación Razor compatible con SDK 10.0.112 y comprobación de código registrado durante el alta asistida con galería manual. CSS regenerado; regresión automatizada con circuito Blazor real. [Cierre técnico](docs/auditorias/scanner-v2-1-cierre-tecnico-20261017.md); aceptación física y límites registrados. Despliegue posterior confirmado en el registro de producción de `v1.4.0`.

- Scanner operativo V2.1 integrado en `develop` y `main`: lector en Venta Directa, Inventario y Nueva compra; agrupación de unidades por acción con precio común y selección asistida de producto. El usuario confirmó haber probado los tres flujos en dispositivo real; sin registro reproducible de versiones exactas por flujo. El despliegue de la combinación corregida se verificó el 17/10/2026.

Base `v1.3.0` (`b9ab4ee`); integrada a `main` mediante PR #17 y a `develop` mediante PR #16. V1.4 fue desplegada inicialmente en producción el 12/10/2026, todavía sin tag ni GitHub Release propios en ese momento; el cierre global `v1.4.0` etiqueta la combinación posterior con el scanner V2.1. El hotfix visual de este apartado se integró mediante PR #20 (merge `23be9e3`) y se desplegó en producción el 12/10/2026 (hora Guatemala), con 944/944 pruebas .NET satisfactorias, imagen Docker validada y respaldo consistente previo.

- API administrativa de importación temporal de productos y galerías: validación sin escrituras, detección de duplicados, acceso local con token de caducidad corta, deshabilitada por defecto y sin creación de inventario. **Integrada mediante PR #22 y #23; desplegada el 15/10/2026, conservando el hotfix del catálogo.**

- Hotfix visual: las tarjetas del catálogo no renderizan «Imagen no disponible» detrás de fotografías con transparencia; el fallback permanece para imágenes ausentes o fallidas.
- Galería de cero a ocho fotos, portada y orden, edición autenticada y migración que preserva referencias históricas.
- Visor público con zoom/pinch/pan, swipe, teclado, foco y fallback.
- Subcategorías de dos niveles y filtro de marca combinable con búsqueda/categoría y URLs compartibles.
- Reconexión discreta exclusiva de Virtuosa e indicador Disponible verde.
- Consulta WhatsApp opcional con número/origen canónico configurables, sin crear pedidos.
- Portada incremental por categorías raíz: bloques de tres carruseles con hasta diez productos y «Ver todos».
- Listados reales de dieciséis en dieciséis, opciones públicas paginadas independientes y marca Unicode filtrada en SQLite antes de limitar; endpoint de array compatible.
- Chips de subcategorías, URLs con filtros e historial restaurables, carga incremental con alternativa manual y reintento que conserva resultados.
- Selectores administrativos raíz/hija en Producto y alta desde Compra, con validación de pertenencia en servidor sin columnas nuevas.
- Progreso real de preparación/transferencia por foto, reintento sin duplicados y guardado atómico rotulado sin contador simulado.
- Reconexión pública mínima sincronizada con cambios de layout, navegación mejorada e historial; modal administrativo conservado. Diagnóstico distingue defecto local corregido de captura física aún sin causa confirmada.
- Validación inicial histórica en [V1.4](docs/modules/catalogo-v1-4.md); cierre propio y QA exploratorio parcial satisfactorio en iPhone (navegación, fotografías de cámara y galería); permanecen verificaciones físicas específicas de los [ajustes UX](docs/modules/catalogo-v1-4-ajustes-ux.md).

## v1.3.0 — base etiquetada del 06/10/2026

Referencia: `b9ab4ee`. Conserva las ampliaciones previamente registradas como main posterior a v1.2.1:

- Búsqueda asistida al agregar Producto: coincidencia local primero y fallback externo Open Facts → UPCitemdb, con revisión explícita antes de copiar datos al formulario.
- Importación reversible de datos externos sin importar precios ni crear categorías; la imagen externa queda pendiente hasta Guardar producto.
- Descarga de imágenes con límites, validación de contenido, seguimiento manual de redirecciones y mitigaciones SSRF; persistencia final en el almacenamiento WebP administrado existente.
- Preview de imagen externa segura, prioridad de imagen manual y regresiones de extremo a extremo para endpoints administrativos y catálogo público.
- La cadena vulnerable de desarrollo `braces/micromatch` fue retirada mediante el override compatible de `@parcel/watcher`; `npm audit` quedó en 0 vulnerabilidades en la validación documentada.
- Validación física posterior confirmó lectura en vivo con **Brave en un iPhone 14 Plus**. Esta evidencia no certifica por sí sola la regresión específica de Safari del caso de v1.2.0.

## v1.2.1 — tag del 05/10/2026 (fecha Git en UTC)

Referencia: `835a487`; commit de integración del 04/10/2026.

- Hotfix de scanner integrado a main/develop: Quagga2 local para códigos 1D,
  pruebas ópticas/JS y conservación de bytes del vendor entre plataformas.
- La validación física en iPhone/Safari sigue pendiente según
  [scanner](docs/29_BarcodeScanner.md); no confundir QA emulado con equipo real.

## v1.2.0 — tag del 03/10/2026

Referencia: `7cca3e5`.

- Base migrada a .NET 10 (commit `cb2c38d`).
- [Imagen principal](docs/24_ImagenPrincipalProducto.md) y catálogo público de
  [Virtuosa Store](docs/modules/catalogo.md), separado de administración y sin
  carrito, checkout o pedidos web.
- [Compras GTQ/USD](docs/28_MonedasDeCompra.md), con tipo aplicado congelado y
  sugerencia opcional de Banco de Guatemala. No incluye landed cost.
- Migración visual a Tailwind/componentes compartidos; scanner anterior
  sustituido posteriormente por el hotfix v1.2.1.

## v1.1.0 — tag del 27/09/2026

Referencia: `832c172`.

- [Medidas y presentación opcionales de Producto](docs/23_MedidasYPresentacionProducto.md)
  en modelo, contratos, validación, persistencia y captura administrativa.

Estos apartados se reconstruyeron desde tags, historial y código durante la
auditoría del 05/10/2026. No son builds/tests nuevos ni confirmación de despliegue.

## v1.0.1 — tag del 20/09/2026

Referencia: `97da64e`.

- Corrección de claves duplicadas de Blazor en venta directa.
- Hosting productivo con Docker/Compose y Caddy, configuración de proxy confiable, rutas persistentes, Data Protection e IP estable de la aplicación.
- Hardening del login y cabeceras de seguridad; checklist de producción con validaciones del VPS separadas de lo implementado en código.
- Script de backup consistente de SQLite, comprobantes y Data Protection, con SHA-256, reinicio, comprobación de liveness, bloqueo de ejecuciones concurrentes y retención automática.
- Servicio y timer systemd para la ejecución diaria del backup.

Estado operativo confirmado por el responsable del proyecto para la sincronización del 21/09/2026: producción con dominio/HTTPS, cuentas Identity separadas y pruebas de cliente, compra y venta directa; backup manual y restore real verificados; timer instalado, activo y con al menos una ejecución correcta. Las copias siguen en el mismo VPS. Copia automática externa y validación completa del rollback de aplicación continúan pendientes. Esta confirmación no identifica la imagen exacta desplegada ni certifica todos los controles de seguridad. Véase el [runbook operativo](docs/deployment/deployment.md).

## v1.0.0 — tag del 15/09/2026

Referencia: `3f2d264`.

- Autenticación privada con Identity, sin autorregistro, y módulos de clientes, productos/categorías y proveedores.
- Compras con comprobantes privados; inventario físico, recepción parcial por compra y conservación de reservas vigentes. Pérdidas previas a recepción, irreversibles en V1 y con liberación de reserva.
- Pedidos y reservas opcionales al confirmar; ventas completas desde pedido y Venta Directa; pagos/abonos con saldo global y cancelaciones protegidas.
- Dashboard operativo; UX responsive, búsquedas, confirmaciones, filtros e historiales mensuales plegables. ClienteDetalle carga actividad mensual bajo demanda y separa pendientes actuales.
- Corrección final: completar una venta libera todas las reservas del pedido, incluidas las sustituidas, sin cambiar estados físicos de unidades no vendidas. Recepción rechaza mezclar compras.
- Cierre funcional y sus verificaciones históricas registrados en [Fase 5.10](docs/18_Fase510_CierreV1.md). Sus pendientes describen aquella fase y no el estado operativo posterior.

## 0.1.0

- Se crea el repositorio.
- Se agrega la documentación inicial.
