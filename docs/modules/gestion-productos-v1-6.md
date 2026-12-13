# Gestión de productos v1.6.0

**Estado: gestión de productos implementada en rama, sin integración ni despliegue; ampliación de Inventario aprobada el 13/12/2026, pendiente de implementación y validación.** Sustituye para
Producto la política de baja pendiente de la decisión 025. La validación técnica
y las limitaciones de QA se registran en [la auditoría inicial](../auditorias/gestion-productos-v1-6-20261205.md)
y [la ampliación validada](../auditorias/gestion-productos-v1-6-ampliacion-20261205.md).
Clientes conserva su decisión pendiente anterior.

## Alcance y confirmación

Desde el detalle de un producto se pueden cambiar puntualmente el precio o la
imagen principal. El alcance inicial es **Solo este producto (predeterminado)**.
Si pertenece a un grupo, se puede elegir todo el grupo activo o seleccionar sus
miembros explícitamente. No se infiere el color, no se propagan cambios futuros
y no se modifican nombre, atributos, categoría, códigos ni inventario.

El listado conserva sus filtros aplicados y paginación incremental en SQLite.
Permite seleccionar entre 1 y 500 productos distintos, de cualquier grupo o sin
grupo, para precio, portada, archivo o eliminación. El contador identifica la
selección; las cargas siguientes la conservan. Aplicar otros filtros la limpia.
Completar una operación limpia la selección y actualiza las tarjetas afectadas,
sin reiniciar el cursor ni las tarjetas restantes. Un fallo de actualización del
listado se informa como operación aplicada que requiere recargar, nunca como un
fallo de persistencia. «Ver solo archivados» habilita restauración y revisión de
eliminación, sin mezclar estados en un lote.

Antes de confirmar se muestran todos los afectados: nombre, código, talla,
color, precio actual y elegibilidad individual. Se indica el precio nuevo o la
portada que se sustituye y las consecuencias de archivar/eliminar. Los productos
no elegibles bloquean el lote completo. La revisión no cambia datos. Confirmar
revalida las reglas en servidor, dentro de una transacción SQLite; todos cambian
o ninguno. No existe aplicación parcial silenciosa ni expansión implícita de
los IDs recibidos por su pertenencia a un grupo.

`IProductoGestionService` es el contrato de revisión y aplicación; la UI reutiliza
`ConfirmacionOperacion`, `ImagenProducto`, los estilos y el almacenamiento
existentes. No se añaden roles: requiere una cuenta Identity autenticada.

## Precio, historial y concurrencia

Se admite Q0 o mayor con hasta dos decimales y el límite monetario vigente. Q0
significa «Consultar precio». Se modifica solamente `Producto.PrecioSugerido`;
los precios de pedido y venta, costos, saldos y utilidad históricos no cambian.
Cada cambio efectivo guarda anterior/nuevo, cuenta y UTC en
`CambioPrecioProducto`, también cuando procede del formulario general de edición.
Una edición sin cambio de precio no añade una entrada de precio.

`Producto.Version` es un token EF que cambia con las escrituras de producto o
su galería. La revisión conserva la versión por ID y la confirmación rechaza
cualquier versión obsoleta. El formulario general conserva también su versión
inicial; la persistencia EF rechaza escrituras concurrentes. Un nuevo pedido,
reserva o existencia posterior a la revisión se revalida aunque no cambie la
versión del maestro. Las transacciones SQLite serializan las escrituras; no se
introduce un bloqueo global en memoria ni se promete escalado distribuido.

La clave de comando y la huella del actor, selección, versiones, acción, precio
y SHA-256 de imagen permiten recuperar una confirmación repetida. Reutilizar una
clave para otro contenido falla. Los comandos confirmados preservan resultado
e identidad/hora; la baja conserva además el código y el ID del maestro eliminado.
El diálogo bloquea cambios y envíos simultáneos durante revisión/guardado. Ante
un error conserva el alcance y permite reintentar el mismo comando.

## Portada, galería y archivos

«Sustituir imagen principal» reemplaza únicamente la fotografía que era portada.
Mantiene su posición e ID de galería cuando existe, y conserva las secundarias.
Si no había portada incorpora una fotografía dentro del máximo existente de
ocho. No es una operación de eliminación de toda la galería.

El servicio usa preparación/confirmación de galería del almacenamiento actual:
validación de contenido y tamaño, orientación, WebP y miniatura de 240 px. Guarda
una copia propia por producto, con las rutas administradas existentes; no crea
referencias cruzadas nuevas a carpetas de otra variante. No cambia los endpoints
ni la validación de pertenencia. Los archivos que ya estaban compartidos se
conservan mientras cualquier portada o galería los referencie, incluidos los
productos archivados. Las URLs versionadas de portada siguen su contrato:
una versión anterior no sirve la portada nueva bajo la versión antigua.

Si falla la preparación, confirmación o persistencia, se revierte el lote y se
compensan archivos nuevos sin referencias, incluidos sus derivados. Los archivos
anteriores se limpian únicamente después de comprobar referencias persistidas;
si no se puede comprobar o limpiar se conservan y se registra el fallo. Una
confirmación cuyo resultado sea incierto jamás autoriza borrar una imagen
referenciada; su comando permite recuperar el resultado. Los temporales se
limpian incluso ante cancelación. No se borran fotos al archivar.

Las lecturas JSON públicas ya usan `no-store`; no hay una caché de precios en
servidor que invalidar. Las portadas administrativas cambian de versión con la
ruta; las tarjetas afectadas se refrescan tras aplicar. El catálogo público
vuelve a consultar la fuente vigente en sus siguientes lecturas.

## Archivo y restauración

Bloquean tanto archivo como eliminación:

- Cualquier reserva física pendiente, incluso si el pedido quedó cerrado.
- Detalles de pedidos Pendiente o Confirmado.
- Unidades Comprada, EnTransito, Disponible, Vendida (entrega pendiente),
  DevueltaEnRevision o NoApta. Solo Entregada y Perdida son estados terminales
  que permiten revisar el archivo, sin borrar las unidades.
- Solicitudes de anulación CF Pendiente o Aprobada que involucren al producto.

Se informa el motivo y no se realizan ajustes automáticos de unidades, pedidos,
pagos o reservas. Una unidad NoApta todavía es física: esta entrega no inventa
un procedimiento para desecharla. La devolución/anulación histórica puede
continuar por su flujo existente.

Archivar conserva imágenes, grupo, códigos y relaciones. El producto deja de
aparecer en búsquedas ordinarias, selectores operativos, variantes activas,
preparación de etiquetas y todo acceso público, incluida ficha/imagen directa.
El detalle administrativo, compras, ventas, pedidos y finanzas históricos siguen
resolviendo sus datos. No hay filtro EF global que oculte maestros del historial.
Las operaciones nuevas validan el estado tanto en los servicios como al guardar;
la migración añade defensas SQLite para altas de relaciones y reservas. Los
lotes de etiquetas existentes conservan sus snapshots, pero quedan desactualizados
si contienen archivados y no habilitan una nueva exportación/impresión.

Restaurar es explícito y mantiene identidad, precio, galería y grupo; no crea
stock ni reservas. Rechaza colisiones con códigos internos, alias o códigos de
barras de otros productos, según las reglas de identificación existentes. Los
archivados siguen ocupando sus identificadores. Una colisión heredada debe
resolverse antes de restaurar; no se renumera automáticamente ni se crea otra
identidad.

## Eliminación definitiva

Solo se ofrece tras revisar un producto creado por error, sin unidades, compras,
pedidos, ventas, cambios de precio, alias históricos ni otras FK. Se recorren las
FK reales del modelo EF, excluyendo exclusivamente galería y vínculo de variante;
cualquier nueva FK futura bloquea por defecto. También se comprueba la presencia
en los snapshots JSON de lotes de etiquetas. Las FK restrictivas permanecen;
no se amplían cascadas destructivas. Una auditoría de precio o un alias ya es
una dependencia conservada y requiere archivar, aunque no existan ventas.

Se retira únicamente su vínculo de variante y sus filas de fotografías; se
recogen exclusivamente los grupos afectados que queden vacíos. Los demás grupos
y variantes no cambian. La limpieza física de fotografías sigue la comprobación
global de referencias descrita arriba. El registro inmutable
`CodigosProductosRetirados` conserva código interno, ID, actor y UTC sin FK al
maestro borrado. La secuencia SQLite y la validación de identificadores evitan
reutilizar códigos internos emitidos. Los alias no se borran ni se reasignan;
su FK bloquea la eliminación.

## Persistencia y límites de aceptación

`20261205190823_GestionProductos` es aditiva: `Archivado=false`, `Version=0` para
todos los productos existentes, tabla de identificadores retirados y triggers
de protección. No recalcula importes ni toca historial financiero, unidades o
fotografías existentes. El snapshot EF está sincronizado. La recuperación a una
aplicación anterior requiere respaldo previo compatible; el downgrade destructivo
se rechaza para no perder estados ni identificadores retirados. No se ha aplicado
a producción.

Las pruebas cubren alcance individual/grupo/subconjunto/independiente, historial,
FK, estado físico, bloqueos, restauración, búsquedas y catálogo, conflictos y
reintentos desde conexiones independientes, archivos compartidos, compensación,
miniaturas, render y estado del diálogo, y migraciones sobre SQLite sintético.
La aceptación visual móvil/escritorio y el recorrido en navegador real permanecen
pendientes mientras el entorno no permita ejecutarlos. No se certifican con
aserciones de markup; véase [evidencia](../auditorias/gestion-productos-v1-6-20261205.md).

## Tallas, taxonomía y límites de captura

La clasificación estable pertenece a `Categoria.TipoProducto` (`General` o
`Calzado`). Una subcategoría hereda Calzado de su raíz; también puede marcarse
como Calzado bajo una raíz general. Se configura en Categorías, sin depender del
nombre ni de IDs de una base particular. La migración aditiva deja todas las
categorías anteriores como General: no deduce ni reclasifica datos históricos.
La clasificación debe revisarse explícitamente en cada base antes de usar las
reglas de calzado. Renombrar una categoría no cambia su semántica.

El servidor resuelve la categoría persistida y su raíz en altas, edición,
importación y variantes. `ProductoInput.EsCalzado` se conserva por compatibilidad,
pero no decide la validación. El campo persistido de producto es una copia de
compatibilidad; las lecturas administrativas derivan la regla de la taxonomía.

Calzado admite `Convencional`, `Hombre`, `Mujer` y `Unisex`. Convencional usa
`Talla`; los otros tipos usan `TallaHombre` y/o `TallaMujer` separados, decimales
exactos almacenados como texto decimal en SQLite. Unisex es un solo producto,
código, precio y stock; `M6/W8` es su presentación generada. No convierte sistemas
ni calcula una talla desde otra. Las entradas solo admiten números positivos,
enteros o con un decimal, punto o coma; se normalizan sin float. No se aceptan
letras, prefijos M/W, barras, signos, exponentes ni separadores de miles. Ropa,
accesorios y equipo de protección conservan talla alfanumérica opcional.

Nuevas altas y valores modificados aplican: Nombre 150, Marca 60, Modelo 80,
Color 40 y talla alfanumérica 15 caracteres. El formulario muestra contador y
mensajes; servidor e importación comparten validación. No se recortan los valores
históricos. Un campo que ya excedía el límite puede conservarse exactamente en
una edición no relacionada; cambiarlo exige corregirlo dentro del límite.
Una talla convencional histórica no numérica puede conservarse intacta en su
categoría original; su corrección o cambio de categoría exige validación vigente.
No se convierte masivamente ni se interpreta un texto histórico como dos tallas.

Cambiar categoría conserva los campos de talla visibles en el borrador. Cambiar
el tipo de talla con datos exige confirmación antes de reemplazar sus campos;
corregir la talla junto con la categoría requiere confirmación explícita al
guardar. Cancelar conserva el producto persistido. El alta individual, la edición
y el alta de variantes usan el mismo modelo y editor de tallas.

## Crear variantes desde un producto

«Agregar variante» en detalle y administración abre un borrador con datos
comerciales editables, talla por capturar y código comercial vacío. Permite hasta
50 nuevas tallas en una confirmación. Se revisa el modelo y su posible sufijo de
talla; nunca se renombra el origen. Cada fila recibe un nuevo código interno del
asignador existente. No copia unidades, compras, pedidos, reservas ni historial.
El código comercial opcional debe ser nuevo; se comparan sin espacios extremos
y sin distinguir mayúsculas. Nunca se copia el del origen.

Se confirma el grupo existente del origen, o se crea un grupo nuevo que contiene
al origen y las nuevas variantes. El servidor revalida versión del origen,
revisión del grupo, categoría, talla/color y firmas, códigos y duplicados. Una
clave persistente recupera el resultado de un reintento. Todos los productos,
vínculos y resultado se confirman en una transacción; no hay alta parcial.

Copiar fotografías es opcional. Se conserva portada y orden de la galería del
origen, preparando copias propias con el almacenamiento seguro y miniaturas
existentes. Un fallo revierte la creación y compensa archivos nuevos sin
referencias; nunca elimina fotos del origen ni de otra variante. Si no se puede
comprobar la persistencia, conserva el archivo y registra el problema.

## Vista cotidiana agrupada y administración

Productos alterna vista individual y agrupada por modelo conservando los filtros
aplicados. Cada grupo explícito actúa como maestro visual; no vincula artículos
por coincidencia de nombre o modelo. Los productos sin grupo también aparecen.
El maestro muestra miniatura, nombre del grupo, marca/categoría si homogéneas,
precio común o rango exacto, cantidad de variantes y existencias libres sin
sumar un producto dos veces. Q0 sigue significando Consultar precio.

Un filtro de talla, código o color encuentra los miembros coincidentes y conserva
el contexto completo de su grupo, indicando cuántos coinciden. El cambio de vista
conserva la carga de cada vista; aplicar otros filtros reinicia sus cursores.
Una operación actualiza la caché individual e invalida el resumen agrupado: al
volver a este último se recalcula su carga desde la primera página con los
mismos filtros. No se presentan precios o portadas anteriores como vigentes. Expandir permite
revisar talla compacta, color, código, precio y existencias por producto, editar
individualmente o seleccionar productos explícitos. Los accesos rápidos reutilizan
los diálogos de precio/imagen, alta de variante y selección de etiquetas. Ni
expandir ni compartir grupo sincroniza precios o stock.

La navegación compartida móvil/escritorio contiene Productos → Grupos de
variantes, hacia `/productos/grupos`. Esta administración es independiente de la
vista cotidiana: pestañas Grupos / Sin grupo / Con grupo, búsqueda por nombre,
código, marca o modelo, categoría y filtro explícito de archivados. Los contadores
globales indican productos activos agrupados, sin grupo y grupos con miembros
activos; no se presentan como conteos de los filtros ni de páginas cargadas.

Sin grupo permite multiseleccionar y revisar creación de grupo o incorporación a
uno existente. El grupo destino se busca en servidor y se confirma su lista
completa. Con grupo informa el nombre y enlaza su edición. No mueve miembros de
otro grupo silenciosamente. La pantalla existente conserva gestión individual,
edición centralizada, renombrado y disolución sin eliminar ni renombrar productos.
Las sugerencias por nombre/marca/modelo son propuestas sin vínculo automático.

Las lecturas se filtran/paginan en SQLite. La vista agrupada limita a 20 maestros
por página y consulta únicamente sus miembros para el resumen; expandir es una
lectura expresa. Los cursores pertenecen a los filtros aplicados. Los DTOs cargan
referencias de miniaturas y existencias por conjuntos, sin consultas por fila ni
descargas del original. `ImagenProducto` conserva endpoint, versión, caché,
lazy loading y fallback; no se genera otra copia de miniatura.

Guardar conserva una clave de comando para recuperar una confirmación repetida
sin crear otro grupo; cambiar contenido no reutiliza esa clave.
Guardar/renombrar/disolver revalida una revisión del nombre, miembros, versiones
y atributos dentro de una transacción. Un cambio concurrente requiere recargar;
no se adopta una lista obsoleta como si fuera vigente. Se revisan archivados,
duplicados y colisiones de firmas. Disolver retira vínculos, preservando datos,
imágenes y existencias de todos los productos.

## Inventario agrupado y filtros avanzados

**Estado: requisitos aprobados el 13/12/2026; pendientes de implementación y QA
en v1.6.0 (no constituyen una v1.6.1).** El objetivo es consultar rápidamente
cuántas existencias hay de un modelo y cómo se distribuyen entre sus variantes,
sin recorrer una tarjeta por cada unidad física. El contrato funcional y los
criterios de aceptación están en [Inventario](inventario.md#ampliación-v160-inventario-agrupado-y-filtros-avanzados).
Se mantienen las reglas vigentes de inventario, recepción, costos, reservas y
scanner; esta ampliación no cambia existencias ni relaciones de productos.

## Selección de variantes en Etiquetas

Buscar o escanear conserva el comportamiento individual por defecto. Los
productos agrupados ofrecen «Ver/agregar variantes»; los no agrupados no muestran
esa acción. El selector usa ProductoId, miniatura, código, atributos y existencias.
Solo el actual es la selección inicial; no agrega otras variantes agotadas por
defecto. Permite selección parcial, todo disponible, todo el grupo con inclusión
expresa de agotados, y ninguno. Los archivados se excluyen.

Cada variante admite copias manuales de 1 a 1000 o «según existencias», mediante
el servicio vigente. Cero se muestra claramente y exige una cantidad manual o
retirar la selección. Ya agregados se identifican y conservan sus copias editadas;
no se duplica ni incrementa nada silenciosamente. Aceptar revalida grupo y
productos en servidor, agrega solo los nuevos y conserva la selección previa.
Cancelar no cambia filas, copias ni preparación anterior. Elegir variantes jamás
prepara ni imprime automáticamente. El límite conjunto sigue siendo 500 productos.

Las búsquedas de Etiquetas muestran miniaturas incluso sin grupo, reutilizando
el buscador existente. Las tallas nuevas se describen como `M6/W8` en los atributos
del snapshot. No se reescriben snapshots anteriores ni se cambia el diseño
impreso, lector, transporte, protocolo o firmware. La evidencia y los límites de
aceptación de esta ampliación se registran en [la auditoría complementaria](../auditorias/gestion-productos-v1-6-ampliacion-20261205.md).
