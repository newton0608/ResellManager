# V2 — Pendientes y mejoras futuras

Cierre 03/12/2026: la ampliación financiera y de productos, incluidas etiquetas y migración de códigos, está desplegada en v1.5.0. Los estados históricos de implementación en rama se conservan como antecedentes; la impresión física integrada y las funciones futuras no quedan certificadas. [Registro](deployment/produccion-v1-5-0-20261203.md).

Actualización 03/12/2026: diálogo adaptable de impresión directa, preferencias locales por dispositivo y rediseño unificado con logo de contorno y código legible implementados en rama. La finalización manual/directa limpia la pantalla solo tras registro exitoso y cierra automáticamente el diálogo directo; conserva estado ante fallos. [Contrato y límites de verificación](modules/etiquetas-b1.md); aceptación física sigue pendiente.

Este documento reúne planificación posterior al alcance original V1. Algunas piezas se adelantaron y ya existen en la base auditada el 05/10/2026; se distingue su estado para no repetir implementaciones.

**Actualización 02/12/2026 — etiquetas:** [conector B1 Bluetooth/USB](modules/etiquetas-b1.md) implementado con vista previa, cantidades por existencias, ajustes y bloqueo de reenvíos. Verificado con simuladores; pendiente aceptación física integrada autorizada. La validación previa del driver Bluetooth/Bluefy fue confirmada por el usuario.

**Actualización 22/11/2026 — implementación en rama, sin release:** apertura y movimientos auditables, CF con anulación completa, XLSX/PDF financieros, precios, variantes, fichas agotadas, etiquetas y costos con revisión histórica ya tienen implementación. Ver [contrato y límites](modules/operaciones-financieras-y-productos.md). **Actualización 29/11/2026:** códigos cortos/mapeo/alias, Excel NIIMBOT sin Copias y PDF/vista previa 50 × 30 mm implementados en rama. **Ajuste incremental 30/11/2026:** copias individuales editables, total automático, columna Copias numérica en Excel y scanner existente en Etiquetas; sin cambios a migración/códigos/diseño. La referencia anterior «sin Copias» corresponde al formato histórico. La prueba física NIIMBOT/iPhone, el despliegue autorizado de la conversión de códigos con respaldo y la aplicación acotada de costos históricos permanecen pendientes operativos; los objetivos generales V2 siguientes no se dan por completados en conjunto.

La intención es evitar que V2 se convierta en una sola entrega demasiado grande. Por ello se divide conceptualmente en cuatro bloques:

- **V2.1 — Productividad y experiencia de uso**.
- **V2.2 — Operación del negocio**.
- **V2.3 — Escalabilidad y multiusuario**.
- **V2.4 — Canal público / tienda en línea**.

El orden puede ajustarse después de observar el uso real de V1, pero esta división sirve como guía de planificación.

---

# V2.1 — Productividad y experiencia de uso

Objetivo: reducir tiempo operativo y mejorar los flujos más frecuentes sin cambiar todavía la base del negocio.

## Imágenes de productos

**Foto principal ya implementada**: [contrato actual](24_ImagenPrincipalProducto.md). La galería de hasta 8 fotos, portada, zoom y subcategorías están **implementados y publicados en `v1.4.0`**, con [despliegue verificado](deployment/produccion-v1-4-0-20261017.md); ver [especificación V1.4](modules/catalogo-v1-4.md). Los puntos siguientes conservan el alcance original de V2.1 (especialmente imágenes en flujos operativos) y no deben repetir lo implementado en V1.4.

- Producto ya muestra su imagen en listado/detalle y el catálogo público la reutiliza cuando corresponde. Sigue pendiente incorporarla donde aporte valor en Inventario, Venta Directa y otros buscadores operativos.
- Usar almacenamiento persistente; no guardar imágenes en la base de datos como blobs por defecto. Evaluar object storage para producción.
- Miniaturas administrativas desplegadas y aceptadas en `v1.4.1` el 22/10/2026: WebP de 240 px, caché privada versionada y generación reanudable
  para fotos existentes. Compresión/formatos/límites ya existen; ver
  [contrato vigente](24_ImagenPrincipalProducto.md#miniaturas-administrativas-y-caché).
  Su adopción en el catálogo público y otros consumidores queda pendiente.
- Listado administrativo de Productos con scroll infinito implementado en el
  mismo hotfix `v1.4.1`, desplegado y aceptado en producción: lotes de 20, límite SQL, búsqueda/categoría y
  reintento. Ver [contrato actual](modules/productos.md#listado-administrativo-incremental).
- Permitir reemplazo y eliminación seguros, con limpieza de archivos sin referencias.
- Mostrar un fallback cuando no exista imagen.
- Validar contenido, permisos de acceso y privacidad; evitar exponer archivos no autorizados.

La foto principal tiene implementación y migración existentes; no volver a crearlas siguiendo esta planificación. La galería múltiple ya existe en V1.4; object storage sigue como optimización futura y las miniaturas administrativas están desplegadas y aceptadas en `v1.4.1`; ver [registro de producción](deployment/produccion-hotfix-productos-20261022.md). La [iteración UX V1.4 implementada](modules/catalogo-v1-4-ajustes-ux.md) añade selección administrativa raíz/hija, progreso real por foto al preparar/transferir, escaparate y paginación pública acotada. Su guardado atómico conserva spinner sin contador; están publicados en `v1.4.0` y desplegados, manteniendo pendientes las verificaciones físicas específicas del catálogo. Estos ajustes no forman parte de una entrega de V2.1.

## Búsqueda asistida externa al agregar Producto

**Ya implementada antes de iniciar V2.1.** En `/productos/nuevo`, un código escrito o confirmado por el scanner comprueba primero coincidencia local y luego puede consultar Open Facts y UPCitemdb. El resultado se revisa antes de importarse, puede deshacerse y nunca guarda el producto por sí solo. La imagen externa aceptada se descarga únicamente al guardar y se incorpora al almacenamiento administrado si pasa sus validaciones. Ver [contrato vigente](modules/productos-lookup-codigo-barras.md).

Esta ampliación no equivale a la integración operativa del lector en Venta Directa o Inventario y no debe volver a implementarse como parte de V2.1.

## Lectura de códigos de barras con la cámara

**Estado histórico: implementación inicial y ajustes tras Preview completados y validados
automáticamente (06/10/2026); QA físico final pendiente.** `ProductoForm`,
`VentaDirectaForm`, `Inventario` y `CompraNueva` reutilizan `BarcodeScanner`.
Motor, formatos y privacidad permanecen en [Scanner](29_BarcodeScanner.md);
comportamiento, criterios y evidencia actual en el
[contrato V2.1](modules/scanner-operativo-v2-1.md#ajustes-implementados-y-validados--06102026).

**Estado posterior — 17/10/2026:** scanner integrado en `develop` (`0c7cead`).
La validación del 06/10 es histórica. El bloqueo de compilación identificado en
el [diagnóstico inicial](auditorias/scanner-v2-1-integration-audit-20261017.md) y
la regresión integrada quedaron resueltos/verificados e integrados en `develop`
y `main` tras la aceptación física; ver [cierre técnico](auditorias/scanner-v2-1-cierre-tecnico-20261017.md).
El usuario confirmó la validación física en iPhone 14 Plus con Brave; versiones exactas y desglose de casos no comunicados. El scanner operativo corregido está desplegado desde el 17/10/2026 y publicado dentro de la versión global `v1.4.0`; ver [registro de producción](deployment/produccion-v1-4-0-20261017.md). Esto no completa los demás objetivos V2.1.

Venta Directa presenta lotes independientes por acción, con códigos físicos,
precio común por unidad y subtotal en formulario/revisión; persistencia y
revalidación siguen por unidad. Inventario conserva su navegación local.
Nueva compra selecciona el Producto local sin alterar cantidad/costo y permite
alta asistida explícita para un código inexistente, regresando al detalle de
origen sin perder la Compra ni el comprobante. El lookup externo se limita a
ese subflujo de alta; no se dispara desde el escaneo operativo.

- [x] Agrupación por lote de agregado en formulario y revisión de Venta Directa.
- [x] Scanner en Nueva compra y alta asistida opcional para código inexistente.
- [x] Pruebas y QA responsive ampliados para ambos ajustes.
- [x] Integración del scanner operativo en `develop` el 17/10/2026.
- [x] Cerrar compilación, regresión integrada y sincronización del CSS según el
  [cierre técnico](auditorias/scanner-v2-1-cierre-tecnico-20261017.md), integrado en `develop` y `main`.
- [x] Validación física de la rama corregida confirmada por el usuario en iPhone
  14 Plus con Brave el 17/10/2026; metadatos disponibles y límites en el cierre técnico.

## Analítica de uso y telemetría de producto

Incorporar medición del uso real de la aplicación para orientar futuras decisiones de UX con datos y no únicamente con intuición.

### Eventos útiles a evaluar

- páginas o módulos visitados;
- uso de acciones rápidas del Dashboard;
- inicio y finalización de Venta Directa;
- inicio y finalización de registro de pedidos;
- inicio y finalización de pagos/abonos;
- búsquedas de clientes y productos;
- frecuencia de uso por módulo;
- errores funcionales controlados;
- tiempos aproximados de operaciones relevantes;
- reconexiones o fallos técnicos que afecten la experiencia.

### Privacidad

La analítica no debe enviar información comercial sensible innecesaria. Evitar en los eventos:

- nombres de clientes;
- teléfonos;
- saldos individuales;
- notas privadas;
- nombres concretos de productos cuando no sean necesarios;
- montos individuales de ventas o pagos salvo que exista una razón analítica explícita y segura.

Preferir eventos genéricos como:

```text
QuickActionClicked / RegisterPayment
OperationCompleted / DirectSale
SearchPerformed / Customer
```

Antes de elegir una herramienta externa, evaluar si una telemetría propia y mínima es suficiente para el número real de usuarios de ResellManager.

## Mejoras de UX guiadas por uso real

Usar los datos anteriores y la observación directa de la operación para ajustar:

- acciones rápidas del Dashboard;
- accesos más frecuentes;
- orden de módulos;
- campos que casi nunca se utilizan;
- pasos redundantes en formularios;
- búsquedas y selección de clientes/productos.

Las decisiones deben priorizar los flujos que realmente ahorran tiempo a la usuaria.

---

# V2.2 — Operación del negocio

Objetivo: ampliar los procesos comerciales que V1 dejó deliberadamente fuera o simplificados.

## Informes del negocio

Incorporar un módulo formal de **Informes** para analizar la operación real del negocio a partir de los datos acumulados en ResellManager.

Los informes son distintos de la analítica de uso de la aplicación: aquí el objetivo es responder qué está pasando en el negocio, no cómo se utiliza la interfaz.

### Informes previstos inicialmente

- ventas por período;
- utilidad por período;
- cuentas por cobrar;
- clientes con mayor saldo pendiente;
- productos más vendidos;
- inventario actual;
- valor de inventario al costo;
- compras por período;
- compras por proveedor;
- compras por origen;
- pagos/abonos recibidos por período;
- pedidos pendientes o activos.

### Criterios de diseño

- reutilizar la lógica de negocio y consultas existentes cuando corresponda;
- permitir filtros por rangos de fecha cuando tenga sentido;
- mostrar totales y detalles de forma entendible para la usuaria;
- evitar duplicar fórmulas ya definidas en Dashboard o servicios de negocio;
- diferenciar claramente utilidad comercial, deuda, inventario y flujo de pagos;
- priorizar informes que respondan preguntas reales del negocio.

### Exportación

Historial, estado de cuenta, apertura, CF y utilidad original/revisada ya tienen XLSX/PDF en la ampliación en rama. Evaluar las exportaciones adicionales de los informes generales V2 cuando estos se implementen.

La exportación avanzada no es requisito para la primera entrega de V2.2 y puede implementarse posteriormente si aporta valor real.

## Devoluciones y cambios

La anulación completa CF está implementada en rama con autenticación Identity, reembolsos y recepción apta/no apta. Siguen pendientes los cambios, devoluciones parciales y de otras ventas; el flujo futuro debe complementar el existente.

Debe preservar:

- historial de la venta original;
- trazabilidad de unidades físicas;
- impacto correcto en inventario;
- impacto correcto en saldo del cliente;
- costos y utilidad histórica;
- motivo del cambio o devolución.

No se debe resolver eliminando ventas o reescribiendo historial.

## Comisiones de catálogo

Cuando el negocio confirme las reglas reales de cada proveedor:

- configurar comisión por proveedor y/o categoría;
- definir la base exacta del cálculo;
- automatizar el cálculo de comisión cuando corresponda;
- guardar snapshot del porcentaje y/o monto aplicado en cada operación para preservar el histórico aunque la configuración cambie después.

## Edición avanzada de pedidos

Evaluar e implementar según necesidad real:

- edición de detalles de pedidos;
- eliminación controlada de detalles;
- reactivación de pedidos cancelados si el negocio realmente la necesita;
- historial más detallado de cambios y reservas.

Estas operaciones deben respetar reservas, inventario, ventas existentes y estados terminales.

## Variantes y calzado v1.6.0

Implementados en rama, sin despliegue: administración centralizada, vista agrupada
cotidiana, altas de variantes y selección de impresión por talla/color, con
miniaturas existentes. Calzado estructurado, taxonomía de categoría validada en
servidor, límites de caracteres y compatibilidad histórica tienen contrato en
[Gestión de productos](modules/gestion-productos-v1-6.md). El QA visual y la
aceptación física siguen pendientes; no se da por completada V2 en conjunto.

## Desactivación segura de clientes y productos

**Producto implementado en rama v1.6.0, sin despliegue; Cliente pendiente.**
La revisión de la [decisión 025](11_DecisionesDeDiseño.md#025-preservar-clientes-y-productos-con-historial)
permite archivo/restauración y borrado excepcional de productos sin dependencias.
[Contrato vigente y límites de QA](modules/gestion-productos-v1-6.md). Cliente
conserva pendiente la desactivación/reactivación, sin baja física desde la aplicación.

Para Cliente falta definir el tratamiento de deuda y operaciones activas, búsquedas/listados, operaciones nuevas y reglas exactas de reactivación. Producto se rige por el contrato enlazado.

## Evolución futura del canal Web

`CanalVenta.Web` existe conceptualmente, pero V1 no implementa ecommerce.

La tienda pública básica se planifica como etapa final V2.4, separada de V2.2. Esta decisión sustituye la consideración anterior de tienda opcional fuera del compromiso de V2.

---

# V2.3 — Escalabilidad y multiusuario

Objetivo: preparar ResellManager para varios usuarios, mayor concurrencia y una operación más crítica.

## Concurrencia de saldo por cliente

La ampliación financiera ya revalida escrituras en transacciones SQLite e incorpora claves idempotentes persistentes. El aislamiento por cliente y escalado distribuido descritos a continuación siguen como trabajo general V2.

Revisar las operaciones que afectan el saldo global de un cliente como sección crítica lógica:

- registrar venta;
- registrar pago/abono;
- cancelar venta.

La solución futura debe:

- impedir operaciones simultáneas incompatibles sobre el mismo cliente;
- evitar un bloqueo global cuando dos clientes distintos puedan procesarse de forma independiente;
- incluir protección a nivel de aplicación y persistencia/transacción;
- evitar depender de temporización o velocidad relativa de procesos;
- garantizar progreso y evitar espera indefinida.

## Concurrencia de reservas de inventario

Se incorporaron tokens EF en estados y FK de reserva y una prueba de escritura obsoleta tras CF. La matriz simultánea completa y la solución distribuida descritas a continuación siguen pendientes.

Proteger la reserva por `UnidadInventarioId` para impedir doble reserva simultánea.

Debe contemplar al menos:

- dos intentos de reservar la misma unidad;
- reserva vs. cancelación de reserva;
- cancelación de pedido vs. reserva concurrente;
- protección de persistencia además de la validación actual del backend.

El bloqueo debe ser por unidad, no global.

## Usuarios, roles y permisos

Si el negocio evoluciona a varios trabajadores o usuarios:

- administrar usuarios desde la aplicación;
- crear/deshabilitar cuentas;
- restablecer acceso;
- asignar roles;
- restringir operaciones según permisos;
- mantener trazabilidad de quién realizó operaciones importantes cuando aporte valor real.

El sistema general de roles sigue como IDEA futura sin diseño en esta entrega. Desde el 02/12/2026, apertura, ajustes/reversiones y anulación CF con sus exportaciones permiten cualquier cuenta Identity autenticada, sin autorización administrativa temporal. La lista explícita de IDs Identity administradores se conserva solo para corregir o migrar costos; no completa este módulo general.

## Robustez de Venta Directa

**Implementada en la ampliación en rama:** `IVentaDirectaService` confirma pedido técnico, venta, detalles, unidades y cobros CF junto al resultado idempotente, en una transacción. Conserva `Venta.PedidoId` obligatorio y único. El escalado a múltiples instancias y otros motores exige validación específica; no es una garantía distribuida.

## Telemetría técnica

Separar la telemetría técnica de la analítica de producto.

Evaluar herramientas o estándares como OpenTelemetry / Application Insights o equivalentes para observar:

- excepciones;
- tiempos de respuesta;
- consultas lentas;
- consumo de recursos;
- disponibilidad;
- errores de infraestructura;
- comportamiento de múltiples instancias.

La finalidad es responder "qué parte del sistema está fallando o lenta", no "qué usa más la usuaria".

---

# V2.4 — Canal público / tienda en línea

Etapa final prevista de V2: ofrecer una tienda pública básica usando ResellManager como única fuente de verdad.

Alcance inicial:

- catálogo público, categorías, búsqueda y detalle de producto;
- imagen del producto cuando exista, con fallback cuando no tenga;
- disponibilidad derivada del inventario real, sin mantener inventario duplicado para la web;
- carrito o selección de productos y captura de datos del cliente;
- creación de una solicitud/pedido dentro de ResellManager reutilizando sus reglas y servicios actuales;
- revalidación de disponibilidad al procesar la solicitud, sin asumir que consultar un producto equivale a reservarlo.

No se requieren inicialmente pago en línea, cuentas completas de cliente, promociones complejas, integración automática con la API de WhatsApp ni logística avanzada. Pueden evaluarse después; no son requisitos de la tienda básica V2.4. Un enlace simple `wa.me` con mensaje prellenado para consultar un producto está **implementado y publicado en `v1.4.0`**, con despliegue verificado, según [el contrato](modules/catalogo-v1-4.md); no constituye integración automática ni crea pedidos.

**Estado actual:** catálogo de lectura, escaparate por raíces, navegación por hijas, búsqueda/marca, páginas de productos y opciones públicas independientes ya existen en V1.4: [Catálogo público](modules/catalogo.md). Galería/zoom, disponibilidad y consulta WhatsApp conservan el carácter de lectura. La ampliación está publicada en `v1.4.0`, con [producción verificada](deployment/produccion-v1-4-0-20261017.md); las verificaciones físicas específicas del catálogo siguen pendientes. Carrito/selección y pedidos web continúan como planificación V2.4; no están implementados ni autorizados por este roadmap, y pagos online tampoco existen. Dominios y rutas canónicas se describen en [Dominios](deployment/domains.md).

---

# Fuera de compromiso automático de V2

Estas ideas siguen siendo posibles expansiones, pero no se consideran obligatorias para completar V2 salvo que el negocio las justifique:

- ecommerce avanzado más allá de la tienda pública básica prevista en V2.4;
- integración automática con WhatsApp;
- integración automática con Facebook;
- OCR;
- funciones de IA;
- predicciones o forecasting;
- numeraciones humanas más cortas;
- exportaciones avanzadas más allá de los informes principales;
- otras integraciones externas.

Antes de incorporar cualquiera de estas funciones se debe comprobar que resuelva un problema real y que su costo de mantenimiento sea razonable.

---

# Criterio general para planificar V2

V1 debe utilizarse primero en el negocio real. La prioridad de V2 debería decidirse combinando:

1. problemas observados durante uso real;
2. frecuencia de los flujos;
3. tiempo que cada mejora puede ahorrar;
4. riesgo del problema actual;
5. complejidad de implementación y mantenimiento.

El objetivo de V2 no es agregar funciones por cantidad, sino hacer que ResellManager sea más rápido, seguro y útil conforme crezca el negocio.
