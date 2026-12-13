# Roadmap

## v1.6.0 — Gestión de productos e inventario (ampliación pendiente)

Precio y portada por alcance explícito, selección múltiple, archivo/restauración
y borrado excepcional sin dependencias implementados. Incluye administración de
variantes, vista individual/agrupada, selección de variantes en Etiquetas,
miniaturas reutilizadas, alta de variantes y calzado estructurado con taxonomía
estable y límites de captura; migraciones aditivas y pruebas de integridad. [Contrato y QA pendiente](docs/modules/gestion-productos-v1-6.md).
Ampliación de Inventario aprobada el 13/12/2026, pendiente de implementación y QA:
vista agrupada predeterminada, miniatura por grupo, desglose de existencias,
resumen, vista individual y filtros avanzados combinables.
[Requisitos y aceptación](docs/modules/inventario.md#ampliación-v160-inventario-agrupado-y-filtros-avanzados).
Sin integración, publicación ni despliegue; independiente del hotfix v1.5.2.

Hotfix 03/12/2026 desplegado en v1.5.1; aceptación funcional/física pendiente: nombres largos ajustados visualmente en el diseño común SVG/PDF/B1. [Contrato](docs/modules/etiquetas-b1.md#diseño-y-geometría).

Actualización 03/12/2026: diálogo adaptable de impresión directa, preferencias locales por dispositivo y rediseño unificado con logo de contorno y código legible implementados y desplegados en v1.5.0. La finalización manual/directa limpia la pantalla solo tras registro exitoso y cierra automáticamente el diálogo directo; conserva estado ante fallos. [Contrato y límites de verificación](docs/modules/etiquetas-b1.md); aceptación física sigue pendiente.

Resumen de planificación desde una V1 productiva. Versión global actual: **`v1.5.1`** (`3287af2`), con [producción verificada técnicamente el 03/12/2026](docs/deployment/produccion-v1-5-1-20261203.md). Los bloques V2/V3 son planificación; solo las piezas marcadas explícitamente como implementadas, como el scanner V2.1, están entregadas.

Actualización 02/12/2026 de etiquetas: [impresión directa opcional B1 por Bluetooth/Bluefy y USB](docs/modules/etiquetas-b1.md) implementada, con existencias libres, preview 384 puntos, ajustes y bloqueo persistente de reenvíos. Verificada con simuladores; sigue pendiente la aceptación física autorizada de esta integración.

## Ampliación financiera y de productos en producción

Implementados apertura única de cartera, Movimientos y Ajustes, CF con pagos mixtos y anulaciones, exportaciones, precios móviles, variantes, fichas agotadas, etiquetas y costos desconocidos con correcciones trazables. [Contrato y límites de aceptación](docs/modules/operaciones-financieras-y-productos.md). Actualización 29/11/2026: implementados códigos cortos con alias/migración EF, Excel NIIMBOT con una fila por producto y diseño compartido PDF/vista previa 50 × 30 mm. Mejora incremental 30/11/2026: copias individuales con columna numérica en Excel y scanner reutilizado en Etiquetas; base anterior comprobada por el usuario en Preview, sin modificar migración ni diseño. Actualización 02/12/2026: retirada la autorización administrativa temporal de apertura, ajustes/reversiones, anulación CF y sus exportaciones; cualquier cuenta Identity autenticada puede operar, conservando auditoría y validaciones. Costos conserva su autorización. Desplegado en v1.5.0; las tres migraciones EF, incluida la conversión de códigos, se aplicaron y verificaron. Siguen pendientes la impresión/lectura física integrada y la operación de migración de costos desconocidos si corresponde, distinta de las migraciones EF. [Respaldo y recuperación](docs/deployment/deployment.md#migración-de-códigos-de-producto).

Las correcciones de aceptación del 02/12/2026 (diálogo de reversión y tarjetas públicas de variantes) están implementadas en esta ampliación; su [validación .NET/HTTP y responsive](docs/auditorias/movimientos-ajustes-cf-productos-20261123.md#correcciones-de-aceptación-de-reversión-y-variantes--02122026) permanece pendiente por límites del aislamiento.

## V1 — Sistema interno en producción

Sistema privado actual: clientes, productos/categorías, proveedores, compras/comprobantes, inventario/recepción, pedidos/reservas, ventas/pagos y Dashboard.

El cierre funcional y técnico se conserva como registro histórico en [Cierre V1](docs/18_Fase510_CierreV1.md). Existen los tags `v1.0.0` y `v1.0.1`, descritos en el [changelog](CHANGELOG.md); no prueban qué imagen exacta está desplegada.

Producción, dominio/HTTPS, cuentas Identity separadas y pruebas de cliente, compra y venta directa están confirmados operativamente. Backup manual y restore real fueron probados; el timer automático está activo y ya ejecutó correctamente, con retención. Las copias permanecen en el mismo VPS.

Pendientes operativos V1: copia automática externa a Raspberry/otro equipo, validación completa del rollback de versión de aplicación y verificaciones de seguridad/QA todavía sin evidencia detallada incorporada. El [runbook V1](docs/deployment/deployment.md) separa lo confirmado de lo pendiente; estas tareas no convierten el despliegue inicial en un evento futuro ni implementan V2/V3.

## V1.1 — Mejoras de Producto

**Implementada y etiquetada en Git.** Existe `v1.1.0` (`832c172`, 27/09/2026); también `v1.2.0` (`7cca3e5`, 03/10/2026) y `v1.2.1` (`835a487`, tag del 05/10/2026 UTC; commit del 04/10/2026). Los tags no prueban la versión ejecutada en producción. Medidas/presentación administrativa y captura de código de barras existen en el código.

Modelo propuesto, reglas y decisiones abiertas en [Medidas y presentación de producto](docs/23_MedidasYPresentacionProducto.md). V1.1 también incluye la captura de `Producto.CodigoBarras` con cámara durante alta y edición, conservando la entrada manual. El lector en Venta Directa, Inventario y Nueva compra está implementado e integrado en `develop` y `main`, incluidos los ajustes aprobados tras Preview: lotes independientes por acción en Venta Directa y alta asistida explícita desde códigos nuevos en Compra. Su [contrato](docs/modules/scanner-operativo-v2-1.md) conserva las validaciones históricas y la aceptación declarada por el usuario; el [cierre técnico posterior](docs/auditorias/scanner-v2-1-cierre-tecnico-20261017.md) registra compilación y regresión automatizada correctas e integración de las correcciones en `develop` y `main`. El usuario confirmó la validación física en iPhone 14 Plus con Brave el 17/10/2026; no se registraron versiones exactas ni desglose de casos. El catálogo público actual ya muestra medidas canónicas y presentación; las equivalencias visuales adicionales siguen pendientes. La evolución a tienda transaccional permanece en V2.4.

## Ampliaciones ya incorporadas al repositorio

La base etiquetada `v1.3.0` (`b9ab4ee`) incorpora imagen principal, catálogo público de Virtuosa Store, compras GTQ/USD y hotfix del scanner. Esa base contiene además la búsqueda asistida externa por código de barras para Agregar producto y su persistencia segura de imagen. Consulta el [índice](docs/README.md) y el [changelog](CHANGELOG.md). No hay todavía carrito, checkout ni pedidos web; landed cost sigue en [análisis pendiente](docs/modules/landed-cost.md) y la política de clientes/productos se actualiza en [decisión 025](docs/11_DecisionesDeDiseño.md#025-preservar-clientes-y-productos-con-historial).

## V1.4 — Experiencia de Virtuosa Store (publicada en v1.4.0; producción verificada)

Originada en `feature/catalogo-v1-4` desde `v1.3.0` e integrada mediante PR #17 a `main` y PR #16 a `develop`. Alcance canónico:
[Galería de hasta 8 fotos por producto, zoom, subcategorías de dos niveles,
filtro público por marca, reconexión discreta exclusiva de catálogo, indicador
verde de disponibilidad y consulta por WhatsApp desde el detalle con número
configurable](docs/modules/catalogo-v1-4.md). La implementación
incorpora cambios administrativos puntuales y migración EF, sin alterar la
operación comercial ni agregar carrito/checkout. La validación inicial se conserva
como histórica; los ajustes UX tienen su propio cierre de validación. El QA
exploratorio en iPhone fue satisfactorio (navegación y fotos de cámara/galería),
pero quedan verificaciones físicas específicas. El catálogo se desplegó inicialmente el 12/10/2026; la combinación con scanner operativo está publicada como `v1.4.0` y desplegada desde el 17/10/2026. [Registro operativo](docs/deployment/produccion-v1-4-0-20261017.md). El cierre de release no certifica los casos físicos pendientes.
La implementación del scanner V2.1 se incorporó posteriormente a `develop` el 17/10/2026 (`0c7cead`), conservando V1.4. Las correcciones y su validación automatizada quedaron integradas en `develop` y `main` tras la aceptación física en iPhone 14 Plus con Brave; ver [cierre técnico](docs/auditorias/scanner-v2-1-cierre-tecnico-20261017.md); el despliegue posterior quedó verificado el 17/10/2026 dentro de la release global `v1.4.0`.

**Iteración UX implementada:** portada por raíces en bloques de tres carruseles
con hasta diez productos, listados reales de dieciséis en dieciséis, opciones
públicas acotadas independientes, chips de hijas y restauración de filtros/historial.
Administración utiliza selección raíz/hija y progreso real de transferencia y
preparación, sin contador inventado en el guardado atómico. La reconexión mínima
se sincroniza con cambios de layout y navegación mejorada. El diagnóstico de
Preview no certifica su SHA desplegado ni la caché del iPhone afectado; el defecto
local reproducido quedó corregido y la causa exacta de esa captura sigue como QA
físico pendiente. Ver [contrato y validación propios](docs/modules/catalogo-v1-4-ajustes-ux.md).

## Hotfix v1.4.1 — Productos (cerrado)

Miniaturas administrativas WebP, caché privada versionada, generación reanudable para fotografías existentes y scroll infinito de 20 productos por página. Desplegado el 22/10/2026 y aceptado por Pablo: mejora de velocidad y desaparición del fallo de navegación. [Contrato](docs/modules/productos.md) · [Registro de producción](docs/deployment/produccion-hotfix-productos-20261022.md). La causa original no se determinó de forma aislada.

## V2 — Evolución planificada

- V2.1: productividad y experiencia de uso; scanner operativo, lotes de Venta Directa y consumidor de Nueva compra, con correcciones y validación automatizada integradas en `develop` y `main`. Validación física confirmada por usuario en iPhone 14 Plus con Brave; [cierre técnico y límites de evidencia](docs/auditorias/scanner-v2-1-cierre-tecnico-20261017.md).
- V2.2: operación del negocio.
- V2.3: escalabilidad y multiusuario.
- V2.4: canal público / tienda en línea básica, con la misma fuente de inventario.

Alcance, prioridades y exclusiones en [Pendientes V2](docs/19_V2_Pendientes.md). La tienda básica corresponde a V2.4, no a una V4; ecommerce avanzado no es un requisito inicial.

## V3 — Candidatos posteriores

El candidato principal es conteo físico / toma de inventario, con revisión de diferencias y ajustes explícitos, nunca automáticos por una discrepancia de conteo.

Ver [Pendientes V3](docs/20_V3_Pendientes.md). Este resumen no sustituye ni amplía los roadmaps canónicos.
