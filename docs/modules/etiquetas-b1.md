# Impresión directa de etiquetas NIIMBOT B1

Estado: conector del 02/12/2026 y reorganización/diseño del 03/12/2026 implementados y desplegados en v1.5.0 el 03/12/2026. [Registro de producción](../deployment/produccion-v1-5-0-20261203.md). Conector integrado comprobado con impresoras simuladas; no se hicieron impresiones físicas. El usuario confirmó previamente la impresión del driver Bluetooth en iPhone con Bluefy. Esa prueba previa no acredita todavía esta integración ni el transporte USB físico.

Hotfix de nombres largos desplegado en v1.5.1: el nombre se adapta visualmente sin bloquear por su longitud un perfil que admite los demás elementos. [Registro de producción](../deployment/produccion-v1-5-1-20261203.md). Aceptación funcional y física pendiente.

## Selección de variantes v1.6.0 en rama

La ampliación [Gestión de productos](gestion-productos-v1-6.md#selección-de-variantes-en-etiquetas)
añade selección explícita de tallas/colores desde el producto buscado o escaneado,
miniaturas y calzado compacto M6/W8. Conserva copias, snapshots, preparación
expresa y contratos de impresión siguientes; no modifica diseño, lector,
transporte ni firmware. Todavía no está integrada ni desplegada.

## Flujo y cantidades

En `/productos/etiquetas` se conserva el buscador/scanner, la selección por Producto, las copias manuales, los snapshots históricos y las exportaciones Excel/PDF. La pantalla principal prioriza búsqueda, scanner, selección y copias. «Impresión directa» prepara el lote si hace falta y abre un diálogo nativo adaptable a móvil; Excel/PDF y la revisión general siguen en la página. No cambia inventario, precios, reservas ni firmware.

«Según existencias» y «Usar existencias disponibles del lote» consultan inventario físico libre: estado Disponible, fecha de ingreso presente y sin reserva. No cuentan mercancía vendida, en tránsito ni reservada. El operador puede editar después la cantidad. Un producto sin existencias queda en cero y exige quitarlo o indicar una cantidad manual; no se inventa una copia. Se conservan los límites de 1–1000 copias por producto y 500 productos. El conector limita además el total a 65535, por el contador del protocolo.

El diálogo reúne Bluetooth/USB, estado, vista previa exacta, total, progreso, revisión e impresión. Densidad y desplazamientos están en «Ajustes técnicos», inicialmente plegado. Se ajustan densidad (1–5, inicialmente 3) y desplazamientos horizontal/vertical (−5 a 5 mm). Cualquier ajuste invalida la revisión anterior. «Revisar vista previa B1» obtiene todas las imágenes y muestra copias por producto y total. El operador debe marcar que revisó el resultado antes de habilitar «Imprimir etiquetas». Durante conexión, revisión o envío se bloquean los controles que cambian el lote. Se muestran estado, progreso y errores. Cerrar voluntariamente o pulsar Escape conserva selección, copias, conexión, vista revisada y ajustes mientras permanezca el lote; devuelve el foco al botón de apertura. Durante conexión, revisión o envío también se bloquean cierre y Escape. Densidad, desplazamientos y último transporte elegido se guardan en localStorage por navegador/dispositivo, con valores predeterminados si el almacenamiento falla o contiene datos inválidos. No se guardan confirmaciones de revisión ni se conecta o imprime automáticamente tras recargar. Cambiar selección, cantidades o perfil exige preparar otro lote y revisar de nuevo. La confirmación manual se conserva para Excel/PDF; la finalización directa y su registro se describen a continuación.

## Finalización y nuevo lote

Al marcar la confirmación física y registrar manualmente la impresión, la pantalla espera el éxito de `ConfirmarImpresionAsync` y limpia producto seleccionado/buscador, filas, cantidades, lote y vistas previas. Reinicia la confirmación y la clave de preparación para poder comenzar otro lote; conserva el snapshot y la fecha de impresión en el historial.

En impresión directa, solo la finalización exitosa del trabajo completo por el controlador inicia ese mismo registro. Mientras se registra, los controles y el cierre siguen bloqueados. Al confirmar el servidor el registro, el diálogo se cierra automáticamente y se aplica la misma limpieza. No hace falta una segunda confirmación manual. Esta finalización del controlador no certifica la salida física ni la calidad óptica de cada adhesivo.

Un error, desconexión, envío parcial o registro rechazado/sin respuesta no limpia la selección, cantidades, lote, vista previa ni revisión. La reserva persistente y el bloqueo local contra reenvíos se mantienen, incluso si todas las etiquetas se enviaron pero no se confirmó el registro. No se repite automáticamente la impresión ni el registro. La vía manual permite registrar el resultado tras comprobarlo físicamente; el servicio conserva su confirmación idempotente. La limpieza exitosa tampoco modifica las preferencias locales de densidad, desplazamientos y transporte; la conexión se cierra al desmontar el diálogo del lote finalizado.

## Diseño y geometría

La B1 usa exclusivamente 50 × 30 mm a 203 dpi, con salida monocroma de 384 × 240 puntos. Reutiliza `DisenoEtiquetas`, las fuentes DejaVu incorporadas y la composición de SVG/PDF: nombre en negrita y atributos debajo alineados a la izquierda, isotipo original Virtuosa Store simplificado a contorno negro en la esquina superior derecha, precio destacado o «Consultar precio» a la izquierda encima de una división fina y Code 128 centrado con su código interno exacto legible justo debajo. La variante vectorial `wwwroot/branding/virtuosa/icon-outline.svg` deriva de `icon-white.jpg`, conserva corona, perfil, cabello y hojas sin fondo oscuro y se incorpora como recurso al renderizador compartido. No se modifican los originales de marca.

Los 50 mm nominales corresponden a aproximadamente 400 puntos, mientras el cabezal tiene 384 puntos (48,05 mm imprimibles). El raster centra el plan original recortando ocho puntos de margen por lado; no comprime barras ni cambia sus módulos de dos puntos. Conserva zonas silenciosas de diez módulos a ambos lados. El servidor aplica los desplazamientos, redondeados al punto más cercano, y rechaza el lote completo si se recorta tinta o la zona silenciosa del código. Por ello algunos ajustes dentro del rango permitido pueden rechazarse según el contenido y el margen. La vista previa B1 es el PNG binario exacto que reciben ambos transportes, sin otro escalado. SVG/PDF y sus perfiles configurables usan el mismo plan de texto, contornos, división y barras.

Se reserva espacio para los atributos completos, el precio (10 pt), logo, división, barras y código inferior (6,5 pt). El nombre se muestra completo si cabe en hasta dos líneas; reduce moderadamente su fuente de 8 a 6 pt en pasos de 0,5 pt. Solo si aún no cabe, se abrevia a 6 pt con puntos suspensivos (…), por límites de grafema Unicode, en una o dos líneas según el espacio restante. Su longitud visual por sí sola no bloquea un perfil que admite los demás elementos y al menos una línea legible. Los atributos envuelven completos y conservan su mínimo de 6 pt: nunca se truncan para favorecer el nombre. Se mantienen las validaciones de texto admitido, perfiles, atributos, precio, código y geometría; si esos elementos no caben se informa el motivo y se bloquean SVG/PDF/B1. Excel, el nombre original y los snapshots conservan los datos íntegros; la abreviación solo afecta al plan de renderizado compartido. El PDF conserva una página por producto, sin expandir copias.

## Transportes y navegador

Bluetooth usa [iscarelli/niimbot-web-bluetooth](https://github.com/iscarelli/niimbot-web-bluetooth), versión npm 2.6.0, con su fuente y ritmo de envío sin modificar. Se utiliza la API global publicada del paquete npm fijado; no se presupone la fábrica de instancias que existe en revisiones posteriores del repositorio. Se identifica B1 (modelo 4096), 203 dpi, tarea `b1`. Se envía una imagen por producto con sus copias nativas. Se consulta el estado antes de cada imagen sin reconexión automática propia. Se rechazan B1 Pro y otros modelos.

USB usa [MultiMote/niimbluelib](https://github.com/MultiMote/niimbluelib), paquete `@mmote/niimbluelib` 0.49.1. Se conecta mediante Web Serial al USB 3513:0002, verifica modelo B1 y cabezal de 384 puntos, desactiva el heartbeat automático y utiliza la tarea B1 del SDK con total y copias por página. El total se confirma al finalizar; los contadores de progreso del dispositivo no certifican por sí solos que el adhesivo haya salido correctamente. Se rechaza un cierre de tarea con respuesta negativa. Si durante la espera final el contador deja de avanzar durante 60 segundos, se detienen las consultas y se informa resultado incierto, sin enviar otro cierre ni reintentar. No hay comandos de calibración, avance manual ni actualización de firmware.

Los selectores nativos se abren desde eventos JavaScript locales para conservar el gesto del usuario; no dependen de un viaje previo por SignalR. Se requieren contexto seguro (HTTPS, con la excepción local de desarrollo del navegador) y las APIs concretas. La detección habilita únicamente los transportes disponibles. En iOS sin Web Bluetooth se indica abrir la misma dirección en Bluefy y permitir Bluetooth; Safari iOS no ofrece esta conexión. En escritorio se muestran instrucciones para navegadores con las APIs necesarias. No se instala software en el servidor ni se abre automáticamente un puerto ya autorizado.

Los dos controladores se distribuyen como assets locales, con licencias MIT y licencias transitivas incluidas. Las versiones son exactas y la integridad de paquetes queda fijada en `package-lock.json`; `scripts/sync-etiquetas-vendor.mjs` genera los assets, también dentro de la generación habitual de CSS. No se cargan SDK desde un CDN. No se modifica firmware ni se intenta evadir RFID: el firmware y consumible instalados pueden rechazar trabajos, lo que se informa como error.

## Duplicados y resultado incierto

Antes de enviar un trabajo se decodifican todas las imágenes. A continuación el navegador solicita una reserva persistente en el servidor, autenticada y protegida por antiforgery. El servidor vuelve a validar snapshot, colisiones de código, perfil, densidad y recortes. Registra un `ComandoFinanciero` inmutable con clave única `etiquetas-b1:{loteId:N}`, actor, fecha y ajustes. Se reutiliza la persistencia existente, sin migración. La clave es global por lote, independiente del usuario, pestaña, transporte y ajustes; dos solicitudes no pueden autorizar el mismo lote.

Una vez solicitado ese registro, cualquier fallo, desconexión o pérdida de respuesta bloquea el reenvío del lote. También permanece bloqueado tras recarga, cambio de navegador o reconexión. No hay reintento automático, reanudación ni botón que elimine el registro. Un doble clic concurrente no inicia otro envío. No se envía un cierre adicional de tarea USB en el manejo de error, para evitar órdenes nuevas cuando el estado es desconocido.

Esto evita reenviar automáticamente un lote potencialmente ejecutado; no constituye una garantía física de «exactamente una vez». La impresora puede haber aceptado datos antes de perder la conexión y los ACK no permiten reconstruir con certeza cuántas etiquetas salieron. Ante un resultado incierto, el operador debe revisar físicamente las etiquetas y preparar explícitamente **otro lote con las cantidades restantes**, incluso si finalmente no salió ninguna. El registro previo no se libera ni siquiera cuando el fallo pudo ocurrir antes del primer envío: se prioriza evitar duplicados. Preparar deliberadamente otro lote permite reimpresión y exige esa comprobación humana.

## Verificación y aceptación pendiente

Pruebas automatizadas del área cubren raster de 384 puntos, equivalencia de módulos con SVG, desplazamientos y rechazo de recortes, existencias libres/cero, perfil/densidad, snapshot desactualizado, acceso, Excel conservado y reserva persistente. JavaScript simula doble clic, respuesta de reserva perdida, reconexión/cambio de transporte, fallos parciales, gesto local y cantidades. La simulación USB ejecuta los generadores reales de paquetes, encoder y tarea B1 del paquete instalado; no solo compara un mock con otro.

`tests/etiquetas-b1.browser.mjs` abre el módulo con circuito Blazor, Identity y base sintética. Sustituye ambos SDK y APIs del navegador antes de conectar, prueba preview/cantidades/densidad, éxito, desconexión, persistencia del bloqueo, antiforgery y móvil/escritorio. No utiliza puertos físicos ni Bluetooth real. Los artefactos locales se guardan en `.artifacts/etiquetas-b1/` y no se versionan. La simulación no demuestra el rendimiento, alineación, densidad óptica ni legibilidad real del código.

Quedan pendientes, únicamente con autorización previa del usuario, la aceptación física de esta integración en B1 HW 5.10/FW instalado por Bluetooth/Bluefy y USB, la alineación con rollo original 50 × 30 mm y la lectura del Code 128 con el scanner. No se ha validado físicamente impresión masiva ni se afirma compatibilidad con rollos genéricos. La documentación de investigación del firmware es independiente de este conector.

Validación ejecutada el 02/12/2026 sobre datos sintéticos:

| Comprobación | Resultado |
| --- | --- |
| Compilación de solución .NET | Correcta, sin advertencias ni errores |
| Suite .NET completa | 1174 aprobadas, 0 fallidas |
| Suite JavaScript | 9 archivos aprobados, 0 fallidos; 12 casos nuevos B1 |
| Instalación limpia y generación de assets/CSS | Correctas; bundle reproducible incluso en ruta con `#` |
| QA navegador | Bluetooth/USB simulados, existencias y agotados, errores, CSRF, recarga, APIs reales importables e interfaz 390/1440 px |
| Hardware físico | No utilizado; aceptación pendiente de autorización |

Validación del ajuste del 03/12/2026, con datos sintéticos:

- Compilación de solución correcta, sin advertencias ni errores. VSTest no puede abrir su socket en este entorno; las pruebas se ejecutan mediante el controlador xUnit en proceso, sin cambiar permisos.
- Suite completa: **1179 aprobadas, 0 fallidas** mediante xUnit en proceso; incluye **43 pruebas del área**: cantidades, selección y reapertura sin crear otro lote, Excel/PDF, persistencia del bloqueo, códigos exactos, dimensiones/zonas silenciosas y nombres largos sin solapamientos con precio o logo.
- Pruebas JavaScript correctas (9 archivos, incluidos los 12 casos del conector); instalación desde caché con scripts de instalación omitidos por restricciones del proceso y generación habitual de CSS/assets correcta. No se modificaron dependencias ni el lockfile.
- PDF renderizado e inspeccionado y PNG binario B1 inspeccionado a 384 × 240: nombres largos, mayúsculas acentuadas, texto sin espacios, atributos presentes/ausentes, precio y «Consultar precio». Se reforzó el contorno del isotipo para conservar trazos a 203 dpi. En la muestra comparada a 203 dpi, el PDF y el PNG directo coinciden al 100 % en la banda de barras y al 98,49 % en toda el área imprimible; el suavizado de texto/contornos difiere entre renderizadores.
- QA del diálogo ampliado en `tests/etiquetas-b1.browser.mjs` para cierre/Escape, foco, selección/conexión/revisión conservadas, preferencias tras recarga y tamaños 320/390/1440. **No ejecutado en navegador:** el aislamiento bloquea VSTest y Chromium (sockets no permitidos). El QA responsive y el flujo completo con circuito quedan pendientes de un entorno compatible. La comprobación histórica del 02/12 no certifica el diálogo ni el diseño posteriores.
- Sin impresiones físicas ni cambios de permisos; aceptación óptica/física continúa pendiente.

Validación de la finalización manual/directa del 03/12/2026, con datos sintéticos:

- Compilación de la solución correcta, sin advertencias ni errores. Suite completa: **1189 pruebas .NET aprobadas, 0 fallidas**, incluidas **53 pruebas del área aprobadas**, con diez nuevas variantes de registro manual/directo: respuesta pendiente, éxito, buscador con selección o texto sin seleccionar, nuevo lote, rechazo, excepción y respuesta perdida después de persistir. Se conserva el bloqueo persistente. VSTest sigue bloqueado por sockets; ejecución con xUnit en proceso.
- Suite JavaScript correcta (9 archivos); los **15 casos B1** pasan también en proceso e incluyen finalización única tras envío completo, espera del registro con controles ocupados y conservación ante errores, desconexión, impresión parcial o registro sin respuesta.
- QA de navegador ampliado para cierre automático, limpieza, historial, preferencias conservadas y registro manual en 390/1440 px. **No ejecutado:** VSTest no puede crear sockets y Chromium falla al arrancar por la misma restricción. Sigue pendiente comprobar el flujo completo con circuito y la interfaz móvil/escritorio en un entorno compatible.
- Sin impresiones físicas ni cambios de permisos; no se modificaron dependencias, persistencia ni transportes.

Validación del hotfix de nombres largos del 03/12/2026, con datos sintéticos:

- Build de la solución correcto, sin advertencias ni errores, con MSBuild en un solo proceso. VSTest se intentó con el filtro de Etiquetas y sigue bloqueado por sockets; el controlador xUnit en proceso aprobó **67 casos del área**, incluidos **14 nuevos**: nombre completo en una/dos líneas, reducción previa al truncado, mínimo de 6 pt, palabras sin espacios, grafemas Unicode, una sola línea disponible, perfiles a 203/300/600 dpi, atributos completos y rechazo de desbordamientos ajenos al nombre. Verifica que nombre original, Excel y snapshot permanecen intactos y que generar salidas no registra impresión.
- Suite .NET completa: **1203 aprobadas, 0 fallidas, 0 omitidas** mediante xUnit en proceso, con el directorio de contenido Web explícito en el controlador local.
- Suite JavaScript: **9 archivos aprobados**, incluidos los 15 casos del conector B1, tras instalación de los paquetes fijados desde caché sin scripts de instalación. No cambian dependencias ni assets.
- Nueve muestras SVG/PDF/PNG B1 generadas e inspeccionadas. Renderizado SVG mediante librsvg y PDF mediante Poppler, ambos a 203 dpi, centrados en los mismos 384 × 240 puntos: **100 % de coincidencia en la banda de barras** con el PNG B1; entre **97,59 % y 99,05 %** en el área completa por diferencias de rasterizado de texto/contornos. La composición, los atributos y el código coinciden. Los cortes respetan grafemas; la cobertura de glifos sigue siendo la de DejaVu existente, sin añadir soporte para emojis ausentes de esa fuente.
- QA de navegador móvil/escritorio intentado a 390/1440 px, bloqueado al arrancar Chromium por el aislamiento (`Operation not permitted`). No acredita el flujo con circuito. Sin impresiones físicas; la aceptación física histórica sigue pendiente.
