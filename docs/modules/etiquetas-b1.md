# Impresión directa de etiquetas NIIMBOT B1

Estado: implementación del 02/12/2026, sin despliegue. Conector integrado comprobado con impresoras simuladas; no se hicieron impresiones físicas. El usuario confirmó previamente la impresión del driver Bluetooth en iPhone con Bluefy. Esa prueba previa no acredita todavía esta integración ni el transporte USB físico.

## Flujo y cantidades

En `/productos/etiquetas` se conserva el buscador/scanner, la selección por Producto, las copias manuales, el diseño, los snapshots históricos y las exportaciones Excel/PDF. Después de preparar el lote aparece la impresión directa opcional. No cambia inventario, precios, reservas ni firmware.

«Según existencias» y «Usar existencias disponibles del lote» consultan inventario físico libre: estado Disponible, fecha de ingreso presente y sin reserva. No cuentan mercancía vendida, en tránsito ni reservada. El operador puede editar después la cantidad. Un producto sin existencias queda en cero y exige quitarlo o indicar una cantidad manual; no se inventa una copia. Se conservan los límites de 1–1000 copias por producto y 500 productos. El conector limita además el total a 65535, por el contador del protocolo.

Se elige Bluetooth o USB, se ajustan densidad (1–5, inicialmente 3) y desplazamientos horizontal/vertical (−5 a 5 mm). Cualquier ajuste invalida la revisión anterior. «Revisar vista previa B1» obtiene todas las imágenes y muestra copias por producto y total. El operador debe marcar que revisó el resultado antes de habilitar «Imprimir etiquetas». Durante conexión, revisión o envío se bloquean los controles que cambian el lote. Se muestran estado, progreso y errores. La confirmación física existente sigue siendo manual; ninguna respuesta del SDK marca automáticamente el lote como físicamente impreso.

## Diseño y geometría

La B1 usa exclusivamente 50 × 30 mm a 203 dpi, con salida monocroma de 384 × 240 puntos. Reutiliza `DisenoEtiquetas`, las fuentes DejaVu incorporadas y la composición de SVG/PDF: nombre, atributos descritos, precio o «Consultar precio» y Code 128 sin texto inferior.

Los 50 mm nominales corresponden a aproximadamente 400 puntos, mientras el cabezal tiene 384 puntos (48,05 mm imprimibles). El raster centra el plan original recortando ocho puntos de margen por lado; no comprime barras ni cambia sus módulos de dos puntos. Conserva zonas silenciosas de diez módulos a ambos lados. El servidor aplica los desplazamientos, redondeados al punto más cercano, y rechaza el lote completo si se recorta tinta o la zona silenciosa del código. Por ello algunos ajustes dentro del rango permitido pueden rechazarse según el contenido y el margen. La vista previa B1 es el PNG binario exacto que reciben ambos transportes, sin otro escalado. SVG/PDF y sus perfiles configurables siguen disponibles con sus reglas anteriores.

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
