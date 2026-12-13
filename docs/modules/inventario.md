# Inventario y recepción

**Ampliación implementada en rama, sin despliegue:** [Movimientos, CF y operaciones de productos](operaciones-financieras-y-productos.md) describe los contratos nuevos y los límites de validación.


**Estado: implementado.** Una unidad física conserva compra, producto, costo e
historial. Su estado físico y su reserva comercial son dimensiones distintas.

## Contratos y documentación canónica

- [Estados y transiciones](../architecture/domain-rules.md#unidadinventario).
- [Reservas](../architecture/domain-rules.md#reservas-y-apartados): asociación
  nullable con DetallePedido; liberar una reserva no cambia el estado físico.
- [Recepción](../architecture/domain-rules.md#compras-y-recepción): actualiza
  unidades existentes, permite parcialidad y no mezcla compras en una confirmación.
- La pérdida previa a recepción es irreversible en el flujo actual; no inventes
  recuperación, reembolsos ni ajustes automáticos.
- El listado Disponible y el Dashboard filtran estado físico. Eso no equivale
  a disponibilidad comercial pública, que también exige unidad libre de reserva
  y de venta registrada; consulta [Catálogo](catalogo.md) para publicación.
- **Scanner operativo V2.1 implementado; aceptación física en iPhone 14 Plus + Brave registrada:** [scanner operativo en Venta
  Directa e Inventario](scanner-operativo-v2-1.md). En Inventario una lectura
  confirmada busca exclusivamente un Producto local por `CodigoBarras` y, si
  existe, abre `/productos/{id}`; no cambia unidades, estados ni reservas.

## Productos archivados

Los selectores de unidades para nuevas ventas/reservas y la cola de recepción excluyen productos archivados. Recepciones y transiciones manuales también los rechazan por llamada directa. La baja no altera unidades ni reservas y bloquea existencias; anulaciones/devoluciones históricas conservan sus reglas. [Gestión v1.6.0 en rama](gestion-productos-v1-6.md).

## Ampliación v1.6.0: inventario agrupado y filtros avanzados

**Estado: requisitos aprobados el 13/12/2026; pendientes de implementación y
validación.** Forma parte de [v1.6.0](gestion-productos-v1-6.md), aún sin publicar.
Los requisitos siguientes amplían la consulta administrativa; no sustituyen
las reglas físicas ni comerciales vigentes.

### Vistas y presentación

- **INV-16-01.** La vista agrupada es la predeterminada. Cada grupo explícito de
  variantes ocupa una sola tarjeta o fila adaptable con nombre del grupo,
  una miniatura, total de existencias y desglose textual compacto por variante.
  Un producto sin grupo ocupa su propia tarjeta. No se crean vínculos ni se
  infiere agrupación por nombres, marcas, modelos o fotografías coincidentes.
- **INV-16-02.** Reutilizar la portada/miniatura existente y su alternativa visual
  si no hay fotografía, sin duplicar archivos ni repetir la miniatura por cada
  variante. Preferir una portada de un miembro visible del grupo; si no dispone
  de imagen, usar otra portada del grupo o el fallback existente.
- **INV-16-03.** El desglose muestra talla, color, aroma u otros atributos
  diferenciadores ya registrados, con su cantidad de existencias. Si no bastan
  para distinguir miembros, mostrar nombre o código interno. Las tallas
  numéricas se ordenan naturalmente (6, 6.5, 7, 7.5, 8), respetando el formato
  de calzado convencional, hombre, mujer o unisex del contrato vigente.
- **INV-16-04.** Mostrar con texto y color de alerta las variantes agotadas,
  incluyendo productos activos sin unidades físicas registradas. No confundir
  una variante agotada con una variante que no cumple un filtro. La vista
  agrupada sin filtros incluye productos activos con cero existencias.
- **INV-16-05.** Cada grupo se puede expandir para consultar sus variantes y
  sus unidades individuales, con códigos de producto/unidad, estado, ingreso,
  origen, costos y reservas. Se conservan los accesos y las confirmaciones
  existentes para historial/corrección de costos, recepción, reservas y
  transiciones físicas autorizadas, sin aplicar acciones a todo el grupo.
- **INV-16-06.** El selector agrupada/individual conserva el contexto aplicado.
  La vista individual mantiene el listado por unidad física y sus acciones,
  añade la miniatura del producto y permite la inspección histórica. La
  agrupada no presenta artículos archivados como existencias comercializables;
  sus unidades históricas siguen consultables en la vista individual.

### Cantidades y resumen superior

- **INV-16-07.** Las existencias físicas del resumen y de las tarjetas cuentan
  unidades en estado Disponible, incluidas las reservadas. Mostrar por separado
  las reservadas dentro de ese conjunto y las libres para venta, aplicando
  para estas últimas la regla comercial vigente: producto activo, unidad
  Disponible, sin reserva ni venta registrada. No contabilizar unidades
  Compradas, EnTransito, Vendidas, Entregadas, Perdidas, NoApta o
  DevueltaEnRevision como existencias disponibles. Sus estados permanecen
  consultables sin reinterpretarlos como stock libre.
- **INV-16-08.** El resumen superior muestra productos/grupos (un maestro por
  grupo y por producto sin grupo), variantes/productos registrados sin
  duplicaciones, existencias físicas disponibles, reservadas, libres para
  venta y variantes agotadas. Agotado significa cero unidades libres para
  venta; una variante con stock físico íntegramente reservado no es libre
  para venta, pero conserva visible su cantidad física y reservada.
- **INV-16-09.** Los totales de los maestros son la suma de sus variantes
  coincidentes, sin contar dos veces una unidad ni un ProductoId. El resumen
  refleja todos los resultados de los filtros aplicados, no solo la página
  cargada ni los grupos expandidos. Sin filtros se identifica como resumen
  general; con filtros, como resumen de resultados. Si un filtro por código
  de unidad o estado físico selecciona solo parte de las unidades de una
  variante, indicar que el conteo corresponde a la selección; no inferir
  agotamiento a partir de una selección parcial.

### Búsqueda y filtros avanzados

- **INV-16-10.** Mantener búsqueda principal por nombre, código de producto,
  código de unidad y talla; añadir código de barras y categoría, conservando
  el filtro de estado físico, sus opciones y el acceso del Dashboard por
  parámetro de estado. La búsqueda por código de barras sigue siendo local y
  el scanner conserva su navegación al detalle del producto.
- **INV-16-11.** Incorporar el mismo patrón de panel de
  [Filtros avanzados de Productos](requisitos-productos-catalogo-etiquetas-costos.md#72-panel-de-filtros-avanzados),
  contraído por defecto: marca, modelo, color, talla, presentación comercial,
  contenido en ml desde/hasta y peso en gramos desde/hasta. Conservar el filtro
  Sin precio asignado (Q0). Mostrar atributos existentes según su aplicabilidad,
  incluidos aroma cuando esté registrado como atributo y la talla estructurada
  de calzado. No inventar campos de producto para filtrar.
- **INV-16-12.** Añadir filtros propios del inventario: reservadas, libres
  para venta, productos agotados y unidades sin costo registrado. Sin costo
  registrado usa el indicador vigente de costo conocido, no el precio de venta
  ni un costo cero válido. Los filtros se combinan con los de producto y
  estado físico; las combinaciones incompatibles deben devolver un resultado
  vacío explicable, no ignorar criterios silenciosamente.
- **INV-16-13.** Los filtros de producto seleccionan variantes coincidentes
  dentro de sus grupos; los de unidad seleccionan unidades coincidentes dentro
  de ellas. Una variante no coincidente no aporta a los totales filtrados.
  El filtro de agotados se evalúa sobre el stock comercial completo de cada
  producto activo, incluso sin unidades registradas; no sobre la ausencia de
  resultados de otros filtros. La vista individual no fabrica filas de unidad
  para un producto agotado sin historial; identifica esa limitación y permite
  consultarlo en la vista agrupada.
- **INV-16-14.** Los filtros se aplican en servidor, reutilizando los contratos
  y validaciones de Productos cuando corresponda (rangos de medidas válidos,
  unidades y tallas). Mantener indicadores de filtros aplicados, Buscar,
  Limpiar y reintento. Cambiar de vista, expandir o completar una operación
  conserva los filtros aplicados y actualiza resultados y totales; limpiar
  elimina todos los criterios. No mezclar respuestas de búsquedas anteriores.

### Límites y criterios de aceptación

- **INV-16-15.** La consulta usa grupos, atributos, miniaturas y relaciones
  de inventario existentes. No requiere modificar el modelo persistente ni
  introducir migraciones para esta ampliación. No cambia códigos, costos,
  precios, estados, reservas, ventas, recepción, historial, catálogo público,
  etiquetas ni pertenencia a grupos. Consultar, filtrar o expandir no escribe
  datos. Las lecturas por conjuntos y la carga acotada de detalles evitan
  consultas por unidad/grupo y descargas de fotografías originales.
- **INV-16-16.** Diseño adaptable a móvil y escritorio: los textos y controles
  no se desbordan; las cantidades se distinguen por etiqueta, no solo por
  color; el panel y los detalles se abren y cierran con controles accesibles.

| ID | Escenario de aceptación |
| --- | --- |
| INV-16-AC-01 | Un grupo con 2 pares talla 6, 3 talla 7, 3 talla 8 y 0 talla 9 muestra una miniatura, total 8 y cuatro cantidades; un artículo sin grupo aparece una sola vez. |
| INV-16-AC-02 | Variantes de 6, 6.5, 7, 7.5 y 8 aparecen en orden; una variante sin foto conserva fallback y una sin historial muestra cero. |
| INV-16-AC-03 | Con 8 unidades Disponibles, de las cuales 2 reservadas y 6 libres, y otras vendidas, entregadas, en tránsito o perdidas, se muestran 8 físicas, 2 reservadas y 6 libres; las demás no inflan stock. Una variante completamente reservada muestra cero libres sin ocultar su stock físico. |
| INV-16-AC-04 | Filtrar categoría, marca y talla devuelve solo variantes coincidentes; combinar con estado/reserva y código individual devuelve cantidades consistentes. Los totales cubren todo el resultado, aun con carga parcial. |
| INV-16-AC-05 | Agotados incluye productos activos con cero libres, incluso sin unidades; un filtro de código o estado que no encuentra stock no convierte un producto con stock libre en agotado. Sin costo no confunde costo cero conocido con desconocido; sin precio encuentra Q0. |
| INV-16-AC-06 | Alternar vistas, expandir, recibir unidades o realizar una transición permitida conserva filtros y actualiza cantidades. Limpiar restablece todos los filtros. Las confirmaciones y reglas vigentes se mantienen. |
| INV-16-AC-07 | El filtro por estado desde Dashboard y el scanner local siguen funcionando; los históricos archivados siguen consultables sin incorporarse a existencias comercializables. |
| INV-16-AC-08 | En móvil y escritorio el panel inicia cerrado, la miniatura no se repite por variante, los controles no se desbordan y no se pierden filtros al cambiar de vista. |
| INV-16-AC-09 | No se crean ni modifican unidades, productos, imágenes, reservas ni ventas al consultar; las pruebas de consulta y las regresiones de inventario, filtros y grupos pasan. La aceptación visual se registra por separado. |

## Dónde trabajar y validar

[InventarioService](../../src/ResellManager.Infrastructure/Services/CompraInventarioServices.cs),
[RecepcionCompraService](../../src/ResellManager.Infrastructure/Services/RecepcionCompraService.cs)
y [SeleccionOperativaService](../../src/ResellManager.Infrastructure/Services/SeleccionOperativaService.cs)
concentran las operaciones/consultas. UI en `Pages/Inventario.razor` y
`Components/Inventario/` de Web.

Pruebas existentes en [ResellManager.Tests](../../tests/ResellManager.Tests/):
`InventarioModuloTests`, `ReservaInventarioTests`, `RecepcionPerdidasTests`,
`UnidadesPerdidasTests`, `SeleccionOperativaTests` y
[ScannerOperativoTests](../../tests/ResellManager.Tests/ScannerOperativoTests.cs).
La evidencia histórica y la aceptación física posterior se registran en el
[contrato operativo](scanner-operativo-v2-1.md#aceptación-física-e-integración-posteriores--17102026).
La concurrencia fuerte por unidad sigue [planificada en V2.3](../19_V2_Pendientes.md#concurrencia-de-reservas-de-inventario);
deshabilitar botones no la implementa.
