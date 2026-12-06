# Movimientos financieros CF y operaciones de productos

**Estado:** implementado y desplegado en v1.5.0 el 03/12/2026. [Registro de producción](../deployment/produccion-v1-5-0-20261203.md). La validación y los límites de aceptación se registran al final de esta guía.

Esta ampliación incorpora apertura de cartera, ajustes auditables y venta a Consumidor Final, junto con operaciones de precios, variantes, etiquetas y costos desconocidos. Los contratos funcionales se conservan en [Movimientos y CF](requisitos-movimientos-ajustes-y-consumidor-final.md) y [Productos y Catálogo](requisitos-productos-catalogo-etiquetas-costos.md). El catálogo sigue siendo de lectura y este desarrollo no añade FEL, carrito ni pagos online.

## Autorización y acceso

Desde el ajuste del 02/12/2026, cualquier cuenta Identity autenticada puede preparar/confirmar la apertura única, consultar movimientos, ajustar y revertir ajustes, solicitar/decidir anulaciones CF, registrar sus reembolsos y recepciones y completarlas. También puede exportar apertura, movimientos, estado de cuenta y ventas CF en XLSX/PDF. Estas operaciones no dependen de una concesión administrativa ni de configuración adicional; mantienen las validaciones financieras, estados, transacciones e idempotencia existentes. Las demás autorizaciones no cambian: corregir o migrar costos sigue exigiendo autorización administrativa explícita en backend.

`SeguridadOperaciones:AdministradoresIds` se conserva exclusivamente para las operaciones administrativas de costos. Es una lista de identificadores exactos de cuentas Identity existentes, obtenidos por el responsable de administración mediante las herramientas de Identity. En variables de entorno se representa como `SeguridadOperaciones__AdministradoresIds__0`, `__1`, etc. No se concede permiso a la primera cuenta, por correo coincidente ni a todos los usuarios por defecto. La autenticación consulta el usuario Identity existente y exige identificador de cuenta y sesión reales; un ámbito sin petición o circuito autenticado devuelve acceso denegado. Solo costos comprueba además la concesión configurada.

La configuración se proporciona fuera del repositorio. No se incluye un sistema general de roles, permisos configurables o administración de usuarios. Las exportaciones requieren sesión, verifican acceso en servidor y responden sin caché; los identificadores de responsables proceden de la cuenta autenticada, nunca del formulario.

## Apertura de cartera

`/clientes/apertura`, accesible desde Clientes y Movimientos, administra un único borrador global. La captura manual y la importación CSV preparan deudas sin alterar el saldo. Los clientes nuevos se crean al confirmar, dentro de la misma transacción que los movimientos de apertura.

La captura inicia en **Cliente existente** y reutiliza `ClienteBuscador` para buscar por nombre completo o teléfono y seleccionar un resultado, sin introducir un ID ni volver a capturar datos personales. `FilaAperturaInput` recibe ID, nombres, apellidos y teléfono del `ClienteDto` seleccionado; solo se capturan deuda y observación. Editar la búsqueda invalida la selección anterior. **Limpiar selección** permite buscar otro cliente conservando deuda y observación. **Cliente nuevo** habilita nombre, apellido y teléfono manuales y envía la fila sin ID; conserva el cotejo por teléfono del servidor, sin forzar un alta si ya existe una coincidencia.

Cambiar de modo descarta la identidad capturada y conserva deuda/observación. **Limpiar captura** y agregar una fila correctamente reinician la captura en Cliente existente, incluida la búsqueda, sin borrar las filas del borrador. Recargar recupera las entradas guardadas, también las importadas; el CSV sigue reemplazando el lote completo. El buscador conserva su manejo de teclado (Tab/Enter para elegir, Escape para cerrar resultados). La plantilla CSV ajusta sus líneas y los controles, textos y paginación se adaptan al ancho disponible; las correcciones de estilos se limitan a esta página, sin ocultación global de desbordamientos.

La plantilla es UTF-8 con encabezado `clienteId,telefono,nombre,apellido,deuda,observacion`, separador coma y punto decimal sin separadores de miles. Acepta campos entre comillas y comillas escapadas. El archivo se limita a 1 MB; el lote admite hasta 10,000 filas. La vista previa muestra identidad, deuda, error u omisión por fila, total y páginas de 50 filas.

Se coteja ID cuando se proporciona; en otro caso se busca teléfono normalizado a dígitos. Las coincidencias ambiguas requieren un ID explícito. Nombres coincidentes no fusionan clientes. Se validan teléfono, nombre, importes y longitudes, y se rechazan clientes/teléfonos duplicados en el lote. Q0 se omite; los importes negativos o con más de dos decimales no pueden confirmarse.

La confirmación exige la versión exacta del borrador, filas resueltas, autenticación y ausencia de actividad financiera previa. La existencia de ventas, pagos o movimientos bloquea la operación. El corte es el día de confirmación en Guatemala y se conserva la hora UTC, autor, versión del lote y referencia por fila. El saldo inicial se identifica como «Saldo inicial / Deuda anterior a ResellManager».

Apertura, movimientos, clientes nuevos y resultado idempotente se confirman juntos. Una apertura confirmada no puede editarse ni repetirse; una corrección posterior utiliza ajustes. La migración no crea compras, pedidos, ventas, cobros ni inventario. Que el negocio haya informado ausencia de ventas y abonos no sustituye la comprobación del servidor.

## Movimientos ajustes y saldo

`/movimientos` ofrece filtros por cliente, fechas, tipo y referencia y páginas acotadas. El buscador compartido selecciona clientes por nombre o teléfono, tanto en filtros como al crear ajustes. La ficha del cliente incluye movimientos de cuenta y acceso al historial completo. El saldo actual es global y se mantiene independiente del rango mostrado.

La regla compartida es ventas registradas de clientes identificados menos pagos globales, más apertura, ajustes y compensaciones. CF queda fuera de la cartera. Ficha, búsqueda/listado, pagos, Dashboard y cancelación ordinaria utilizan esa fuente. El listado calcula saldos por conjunto de clientes, sin una consulta por cada fila.

Los cargos originales de ventas y sus cancelaciones se muestran como hechos vinculados. Las cancelaciones históricas sin fecha conocida se identifican expresamente; no se inventa su hora o autor. Los movimientos nuevos de apertura, ajuste y reversión conservan importe firmado, fecha efectiva, registro UTC, responsable, motivo y origen.

Un ajuste positivo aumenta deuda; uno negativo la reduce. El backend presenta saldo anterior y resultado antes de confirmar y vuelve a calcularlos al aplicar. No se aceptan saldo a favor ni sobreabonos. El importe tiene precisión de dos decimales y los ajustes no generan ventas, cobros o cambios de stock.

Solo los ajustes pueden revertirse desde este módulo. Se conserva el original, la compensación, motivo y vínculo único; una segunda reversión no produce efecto. La apertura se corrige mediante ajuste; ventas, pagos y devoluciones conservan sus procesos propios. El contexto EF rechaza modificaciones o eliminación de movimientos aplicados y comandos, incluidos los distintos overloads de guardado.

La corrección de aceptación del 02/12/2026 abre «Revertir ajuste» inmediatamente en el diálogo modal compartido, con título accesible, fondo inerte, foco contenido, Escape/cancelación y retorno del foco al origen. Muestra cliente, identificador, fecha, motivo e importe originales e importe inverso fijo. El motivo de reversión es obligatorio; revisar consulta al servidor el saldo anterior, cambio y saldo resultante, y un segundo paso exige «Confirmar reversión». Cancelar en cualquiera de los pasos no escribe. Los errores permanecen dentro del diálogo con los datos; el envío se bloquea mientras está en curso y los reintentos conservan clave y contenido. El éxito anuncia el resultado y recarga la misma página/filtros sin borrar el borrador independiente de «Crear ajuste».

`MovimientoDto.Revertido` se obtiene por la existencia de una compensación en servidor, independientemente del rango, tipo, referencia o página consultados. El historial deshabilita «Ajuste revertido» y conserva original/vínculo. Es información de lectura: una revisión obsoleta sigue sujeta a la validación transaccional del backend, que no cambia.

## Venta Directa y Consumidor Final

El comprador se elige entre CF, inicial, y cliente existente. Los datos opcionales de nombre y apellido CF pertenecen a esa venta y no crean cuenta corriente ni clientes. Cambiar comprador conserva artículos, lotes y precios; una selección de cliente recibida por URL se mantiene.

La creación de pedido técnico, venta, snapshots por unidad, cobros e inventario se realiza en un caso de uso transaccional de backend. `Pedido.ClienteId` es opcional exclusivamente para el pedido técnico de Venta Directa CF; los pedidos manuales y otras operaciones requieren cliente. Toda venta mantiene `PedidoId` obligatorio y único.

Los cobros CF pertenecen a la venta concreta. Admiten varios métodos y la suma aplicada debe coincidir con el total. Efectivo entregado y cambio se distinguen del importe aplicado; solo efectivo permite excedente. El cobro insuficiente, los importes negativos y las combinaciones inconsistentes se rechazan en servidor. Las ventas con cliente mantienen sus abonos globales separados.

Se conservan scanner, búsqueda manual, lotes por acción y selección de unidades físicas. El registro revalida unidades disponibles, ausencia de reserva incompatible y ausencia de venta activa. CF no puede cerrarse mediante el servicio ordinario de ventas sin sus cobros, ni cancelarse mediante la cancelación ordinaria.

## Anulación completa CF

La venta permite solicitar una anulación; `/ventas/anulaciones-cf` reúne las últimas solicitudes y enlaza cada venta. La solicitud guarda motivo, fecha y responsable. Pendiente o rechazada no cambia venta, cobros ni inventario. Una solicitud aprobada registra responsable autenticado y motivo, sin presumir que el dinero ya se devolvió.

El campo persistido y del DTO `AdministradorId` conserva su nombre por compatibilidad y registra la cuenta autenticada que decide, sin implicar rol ni permiso administrativo. No se exige una cuenta distinta entre solicitud y decisión.

La devolución efectiva guarda importe, método, fecha, hora de registro, referencia y responsable. Puede usar un medio distinto al cobro original; los registros no pueden superar lo pendiente. La anulación completa conserva los cobros originales y la trazabilidad de cada reembolso.

Cada recepción registra unidad, condición, observación, fecha y autor. La unidad recibida queda `DevueltaEnRevision`, fuera de venta. Para finalizar deben estar devueltos todos los importes y recibidos todos los artículos. Entonces la venta queda cancelada, su pedido cancelado y las unidades aptas vuelven a `Disponible`; las no aptas quedan `NoApta`. Ambos estados nuevos son distintos de `Perdida`, cuyo contrato anterior se conserva.

La operación no completa efectos externos: una transferencia bancaria debe haberse efectuado antes de registrarla. Una devolución pendiente puede continuarse sin borrar sus hechos ni repetir dinero o unidades. Esta entrega no habilita anulaciones parciales.

## Concurrencia e idempotencia

Los nuevos comandos usan claves persistentes y huella de operación, contenido y autor. Repetir el mismo comando recupera su resultado; reutilizar la clave con otro contenido se rechaza. Los abonos enviados desde su formulario también conservan su clave durante reintentos.

Las escrituras financieras se revalidan dentro de transacciones SQLite. El cierre de apertura comprueba actividad bajo esa misma protección. No se añade un bloqueo global en memoria. La serialización de escrituras propia de SQLite no equivale a una solución de escalado distribuido.

Estado de unidad, FK de reserva y estados de pedido/venta actúan como tokens EF de concurrencia. Un servicio con una lectura obsoleta no puede reservar o reescribir el estado de una unidad que otra venta consumió. Los conflictos se rechazan y los flujos requieren recargar datos; no se sustituyen unidades ni se reduce silenciosamente la cantidad.

## Precios y variantes

Productos conserva paginación en SQLite. «Sin precio asignado» y los filtros de marca, modelo, color, talla, presentación y rangos ml/g se aplican antes de limitar; el cursor incorpora contexto de filtros. El panel avanzado inicia contraído. Los rangos solo coinciden con artículos que tienen la medida correspondiente.

«Asignar precio» abre el diálogo compartido, con imagen principal grande y datos de lectura. El precio sugerido comercial es su único campo editable. El servidor exige precio positivo, valida el precio previo y registra el cambio con autor y hora. Al guardar se mantiene el contexto; si el producto deja de cumplir «Sin precio asignado», se retira y puede continuar la carga incremental. Cancelar o fallar no modifica el listado como si hubiera éxito.

Los grupos vinculan productos existentes, con un grupo máximo por producto y atributos diferenciadores. Color, talla, presentación y medidas se leen de los maestros, sin duplicarlos en el vínculo; los atributos adicionales se guardan separadamente. La firma del grupo evita combinaciones indistinguibles y se revalida al editar los maestros. Mover a otro grupo exige desvincular explícitamente. Ningún vínculo fusiona fotos, stock, códigos, costos o ventas.

## Lecturas públicas

Los listados y carruseles siguen publicando solo unidades físicamente disponibles, libres de reserva y de venta activa. Cada variante disponible mantiene su tarjeta individual.

El detalle y sus imágenes pueden consultarse por URL directa cuando el producto conserva evidencia de inventario recibido, aunque esté agotado. Los maestros sin unidades recibidas no se hacen públicos por conocer su ID. Las fichas agotadas muestran «Agotado» y no ofrecen contacto que aparente disponibilidad. Se mantienen inaccesibles los datos administrativos y las referencias de almacenamiento.

El selector público usa tarjetas compactas en una fila con desplazamiento horizontal contenido y borde borgoña Virtuosa. Cada tarjeta presenta miniatura y precio propios (o «Consultar precio») y únicamente los atributos que difieren entre las opciones públicas del grupo; omite atributos comunes, incluido «Presentación: Unidad» cuando coincide. Incluye color, talla, medidas y atributos extra variables mediante `AtributosEstructurados`, nunca separando el texto legado `Atributos`. Los campos anteriores y el constructor de `VarianteDto` se conservan; se añaden datos opcionales estructurados y `TieneImagenPrincipal`, sin entidades ni referencias de almacenamiento.

Las disponibles enlazan su detalle y la activa lleva `aria-current="page"` y borde reforzado. Las agotadas conservan atributo y precio, con «Agotado» superpuesto sobre su miniatura propia o el placeholder del catálogo; carecen de enlace. Una ficha agotada abierta por URL también identifica su opción activa. El selector se omite con cero o una opción pública. Nunca se toma una imagen de otra variante; una imagen fallida utiliza el mismo placeholder. El endpoint público de portada admite `?miniatura=true`, con la misma elegibilidad de inventario recibido y validación de pertenencia de ruta. Reutiliza las WebP de 240 px existentes, con fallback al original si aún no hay miniatura; no genera archivos en la lectura ni habilita endpoints administrativos.

Las agotadas no se descubren como tarjetas en listados/carruseles. El detalle incorpora código interno comercial y metadatos mínimos de variantes; no incorpora unidades, reservas, costos, proveedores o teléfonos de clientes.

Q0 o precio no definido se presenta como «Consultar precio». El contacto reutiliza configuración WhatsApp y origen canónico existentes; incluye identificación de producto, variante y enlace. No modifica stock ni crea pedidos.

## Etiquetas

Actualización 03/12/2026: pantalla centrada en selección/cantidades y diálogo adaptable de impresión directa, con preferencias locales y conservación al cerrar voluntariamente. La finalización manual/directa limpia la pantalla tras registro exitoso; en directa cierra automáticamente el diálogo. Los errores y envíos parciales conservan el estado y la protección contra duplicados. Diseño compartido SVG/PDF/B1 con isotipo de contorno negro, precio destacado, división y código exacto legible debajo. [Contrato vigente y límites](etiquetas-b1.md). Sustituye la composición inicial sin texto inferior.

Actualización 02/12/2026: [impresión directa opcional NIIMBOT B1](etiquetas-b1.md) por Bluetooth/Bluefy y USB, vista previa de 384 puntos, existencias libres, ajustes y reserva persistente contra reenvíos. Implementación comprobada con simuladores; aceptación física de la integración pendiente. Excel/PDF y confirmación manual se conservan. La evidencia citada del ajuste 30/11 conserva su alcance histórico; no valida el diseño posterior del 03/12.

`/productos/etiquetas` permite seleccionar productos, preparar y revisar, exportar Excel para NIIMBOT o descargar PDF válido y confirmar manualmente una impresión realizada. El ajuste incremental del 30/11/2026 permite editar las copias en cada fila del borrador, inicialmente 1 y entre 1 y 1000 enteros por producto, hasta 500 productos. El total visible suma las copias y bloquea la preparación si alguna cantidad no es válida. Editar una cantidad o la selección después de preparar exige volver a preparar; no modifica el lote histórico. Preparar y descargar no marcan impresión ni modifican inventario; la impresión directa completa sigue el registro descrito en el contrato vigente y tampoco modifica inventario. Los controles de acceso existentes se conservan.

El XLSX de etiquetas tiene cinco encabezados en la primera fila: `Nombre`, `Atributos`, `Precio`, `CodigoInterno`, `Copias`. Mantiene el orden y formato de los cuatro campos anteriores, y una fila por producto sin duplicarla por cantidad, sin metadatos, fechas ni observaciones iniciales. Los cuatro campos originales son texto y el código se conserva exacto; **Copias es una celda numérica entera**, no texto. Este formato es exclusivo de etiquetas: los reportes financieros conservan sus metadatos y estructura.

El mismo buscador de productos conserva nombre parcial, código interno actual, fabricante y alias históricos. A su lado, el mismo componente `BarcodeScanner` usado en los otros módulos resuelve una coincidencia local exacta mediante `IConsultaProductoCodigoBarras`. El resultado queda seleccionado y el operador pulsa «Agregar al lote», con una copia inicial. Un repetido se informa sin otra fila ni incremento de cantidad; las copias existentes se editan en su fila. Cancelar, no encontrar o detectar ambigüedad conserva el lote y la selección anterior. No se consultan proveedores externos ni se crean productos.

Excel y el snapshot conservan el nombre y los atributos completos. El diseño compartido SVG/PDF/B1 adapta visualmente los nombres largos según el [contrato de etiquetas](etiquetas-b1.md#diseño-y-geometría): hasta dos líneas, reducción de 8 a 6 pt y puntos suspensivos como último recurso. Los atributos presentes llevan descripción y valor (`Color: Azul`, `Talla: M`, `Capacidad: 100 ml`, `Peso: 500 g`, `Presentación: 2 L`, `Aroma: Lavanda`). Se combinan maestros y atributos adicionales de variantes, omitiendo vacíos y duplicados; el maestro prevalece. El precio positivo se escribe `Q150.00`; cero o ausencia comercial se muestra como «Consultar precio».

En NIIMBOT se vinculan Nombre/Atributos/Precio a texto y CodigoInterno a un objeto Code 128 con el código interno exacto legible debajo. **Copias se vincula a la cantidad de impresiones**, capacidad confirmada por el usuario en NIIMBOT; no se imprime como texto en la etiqueta. El código legible reproduce el valor codificado en barras. No se crea un segundo identificador: usa el [código corto actual de Producto](../15_CodigosYCanalesVenta.md), con alias para etiquetas antiguas. No se añade decodificador ni consulta externa operativa.

Vista previa SVG y PDF comparten un plan geométrico medido y una fuente DejaVu incorporada con su licencia; no dependen de fuentes instaladas. El perfil inicial es **50 × 30 mm, margen 2 mm y 203 dpi**. Cada página tiene nombre, atributos existentes, precio destacado a la izquierda, logo de contorno, división y barras centradas con código legible debajo. El encoder combina Code 128 B para el prefijo y C para pares numéricos, conservando el contenido exacto y su checksum. Usa módulos de dos puntos, zonas silenciosas de diez módulos por lado, márgenes redondeados a puntos de impresora y barras de al menos 8 mm. Los símbolos reutilizan la tabla MIT verificada contra Quagga2.

El texto se distribuye en líneas y adapta su tamaño dentro de mínimos legibles (6 pt para nombre/atributos, 10 pt para precio y 6,5 pt para código); los atributos íntegros se conservan si caben y el candidato v1.5.2 los adapta según el [contrato de etiquetas](etiquetas-b1.md#diseño-y-geometría), con prioridad talla/color/aroma y truncado señalado. No se comprimen barras. La longitud visual del nombre o de los atributos admitidos no bloquea por sí sola la salida. Si precio, código o geometría mínima legible no caben en el perfil, se muestra el motivo y se bloquea el PDF completo antes de escribirlo. El Excel conserva los datos íntegros para preparar otro diseño en NIIMBOT. Hay perfiles configurables, sin prometer que cualquier longitud quepa en 50 mm.

Los lotes nuevos conservan el formato de snapshot versión 2 con nombre, atributos, precio, código y copias por producto, sin migración ni reescritura de datos anteriores. El total es la suma de las copias. Los lotes versión 2 ya emitidos conservan sus cantidades originales (1 en el formato anterior); el PDF conserva una página por producto y no expande copias. Los lotes versión 1 y resultados idempotentes anteriores siguen consultables con sus datos originales; no se reescriben. La acción explícita «Actualizar productos del lote» prepara otro lote con datos actuales y conserva las cantidades por producto antes de exportar o confirmar impresión. Un cambio de datos también exige nueva versión. Exportar nunca confirma una impresión.

La base de códigos cortos y diseño de etiquetas fue comprobada por el usuario en Preview. El ajuste del 30/11 no cambió migraciones, códigos ni composición; la composición posterior del 03/12 se describe en el contrato vigente enlazado arriba. La exportación Excel existente funcionó en NIIMBOT y el usuario confirmó vincular cantidades a una columna. La importación e impresión físicas del archivo actualizado con Copias quedan pendientes del usuario. La evidencia técnica y la limitación anterior de 117 mm para PRO-GUID se conservan como históricas en el [registro de validación](../auditorias/movimientos-ajustes-cf-productos-20261123.md).

## Costos originales y revisiones

Compra, unidad y detalle de venta distinguen costo conocido/desconocido mediante `CostoConocido`. El importe original se conserva; Q0 declarado desconocido no participa en el cálculo como costo cero. El costo estimado no es una modalidad admitida. Los costos desconocidos permiten compra, recepción, precio y venta.

Una nota registra costo real, valor previo, fecha de conocimiento, registro UTC, responsable, motivo y referencia. Cuando existen ventas de la unidad, la nota se vincula a sus líneas. Las correcciones no sobrescriben su snapshot original. Una venta posterior toma el costo conocido vigente como su propio snapshot. La nota de costo no modifica la deuda del cliente.

`/costos` consulta notas y utilidad original o revisada a una fecha/hora de corte UTC. Se separan utilidad calculable, líneas sin costo e importe de ventas afectadas; la revisión identifica notas aplicadas. El Dashboard ofrece el estado revisado y distingue inventario de valor parcial. El contrato escalar anterior rechaza presentar una utilidad completa cuando faltan costos.

Los informes XLSX/PDF conservan periodo, generación, corte y versión original/revisada. Una consulta posterior no reescribe archivos ya emitidos ni archiva automáticamente copias oficiales en servidor. No se introduce cierre contable/fiscal de periodos.

La conversión de Q0 históricos utiliza un alcance explícito de unidades, administrador, motivo y clave idempotente, mediante `ICostosService.MigrarHistoricosAsync`. Comprueba costos y referencias, exige las unidades completas de cada detalle de compra y bloquea ambigüedades o correcciones previas. Crea respaldo SQLite privado, verifica `quick_check`, conserva SHA-256 y registra alcance anterior/nuevo; verifica las unidades modificadas antes de confirmar. Los datos ajenos y Q0 genuinos no se convierten por una regla global. Esta migración es independiente de la apertura de cartera; su aplicación sobre datos reales requiere preparar y validar el alcance en el entorno correspondiente.

## Exportaciones y validación

Historial global, estado de cuenta por cliente, apertura y ventas CF incluyen XLSX y PDF en esta entrega. La consulta exportada usa los filtros aplicados y no la página visible. El historial y el reporte CF limitan el conjunto a 100,000 registros; si se excede, solicitan acotar filtros en vez de truncar silenciosamente. Los textos de usuario se escriben como texto de Excel, nunca como fórmulas.

Las pruebas del área cubren apertura, abonos, ajustes, reversión, acceso autenticado sin concesión administrativa, rechazo de anónimos, doble comando desde conexiones independientes, atomicidad CF, solicitudes/reembolsos/recepciones, costos y cortes históricos, filtros, variantes y formatos de exportación. `AperturaCarteraUiTests` añade casos de identidad real seleccionada, cliente nuevo, limpieza/cambio y recuperación del borrador CSV. El QA financiero incluye selección por nombre/teléfono, teclado, reset, archivo y textos largos, errores CSV y páginas de 50 filas a 320/390/1440 px. Su ejecución y bloqueos se distinguen en el registro enlazado debajo. La regresión recorre migraciones EF reales y conserva los casos históricos como evidencia de sus contratos anteriores, adaptando los que verificaban reglas sustituidas explícitamente.

El [registro de validación](../auditorias/movimientos-ajustes-cf-productos-20261123.md) recoge las pruebas técnicas y comprobaciones responsive de esta implementación. Permanecen como límites operativos la prueba física del scanner con etiquetas nuevas, impresora/NIIMBOT y la ejecución revisada de la migración de costos sobre la población real. Al cerrar se debe revisar expresamente la API pública y los enlaces directos a fichas agotadas, según REG-AC-02.


Las dos correcciones de aceptación del 02/12/2026 están implementadas, con build y JavaScript correctos; la ejecución de pruebas .NET/HTTP y QA responsive 320/390/1440 sigue pendiente por sockets denegados en este aislamiento. No se certifica aceptación visual ni se da por completada la revisión con el responsable de REG-AC-02. [Evidencia y casos preparados](../auditorias/movimientos-ajustes-cf-productos-20261123.md#correcciones-de-aceptación-de-reversión-y-variantes--02122026).
