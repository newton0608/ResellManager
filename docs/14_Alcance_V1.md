# Alcance V1

> Este documento conserva el alcance de las fases originales V1. Para ampliaciones ya integradas (scanner, imágenes, monedas y catálogo público), consultar [índice vigente](README.md), [ROADMAP](../ROADMAP.md) y [changelog](../CHANGELOG.md). Las exclusiones de ecommerce no significan ausencia del catálogo de lectura actual.

## Estado operativo actual

ResellManager está en producción. Existen `v1.0.0` (`3f2d264`) y `v1.0.1` (`97da64e`); no se deduce de esos tags la imagen exacta desplegada. El responsable del proyecto confirmó dominio/HTTPS, cuentas Identity separadas y pruebas de cliente, compra y venta directa. La corrección de claves duplicadas de Blazor en venta directa está incluida en `v1.0.1`.

Backup manual y restore real fueron probados; el timer systemd está instalado, activo y ya ejecutó correctamente con retención automática. Las copias permanecen en el mismo VPS. Siguen pendientes copia automática externa a Raspberry/otro equipo y validación completa del rollback de versión de aplicación. Esta evidencia no certifica todos los controles de seguridad o recuperación. Detalle en el [runbook operativo](deployment/deployment.md).

## Incluye

✅ Clientes.

✅ Productos y categorías.

✅ Nueva compra permite buscar productos por nombre, CodigoBarras o CodigoInterno en un solo textbox, y registrar un producto en un panel sin perder la compra. El producto creado queda seleccionado; PRO- sigue generado en backend. Código de barras manual/opcional en V1; la captura con cámara durante alta/edición se planifica para V1.1 y el uso operativo del lector para V2.1.

✅ Proveedores.

✅ Compras y comprobantes de compra.

✅ Importaciones, compras locales, catálogo y envíos del hijo según su flujo.

✅ Unidades de inventario físicas.

✅ Recepción parcial agrupada por Compra y Proveedor: cada confirmación recibe solo unidades seleccionadas de una misma Compra, sin mezclar compras, y conserva las reservas. Las pendientes de recibir permanecen Comprada/EnTransito; las marcadas Perdida se contabilizan aparte.

✅ Seis estados físicos de inventario: `Comprada`, `EnTransito`, `Disponible`, `Vendida`, `Entregada` y `Perdida`.

✅ Como ampliación posterior a la entrega original de inventario, una unidad `Comprada` o `EnTransito` puede marcarse `Perdida`, previa confirmación y sin reversión en V1. Se libera su reserva y se conservan unidad, compra, costo e historial. No puede recibirse, reservarse o venderse después ni se considera recibida; no hay reembolso ni ajuste contable automático.

✅ Reservas/apartados separadas del estado físico.

✅ Reserva explícita al crear pedido mediante unidades del producto Comprada, EnTransito o Disponible, sin reserva ajena. Tras aceptar, la única opción puede autoseleccionarse; con varias se elige hasta la cantidad solicitada y se permite continuar sin reservar. Pedido + detalles + reservas se persisten únicamente al confirmar, en una transacción con revalidación. Catálogo no reserva inventario físico.

✅ Pedidos.

✅ Pedido normal con código automático `PED-<GUID>` y Venta desde pedido con `VEN-<GUID>`, estables durante los reintentos del formulario. Producto recibió originalmente `PRO-<GUID>` generado en backend, sin captura manual. La actualización aprobada del 29/11/2026 en rama incorpora `PRO-000001` ampliable y migración/alias, con Id y datos comerciales conservados; no está desplegada. Editar no cambia el código. [Contrato vigente de códigos](15_CodigosYCanalesVenta.md).

✅ Nuevo pedido manual solo permite Importación, Catálogo y Apartado, con validación también en el servicio. `TipoPedido.VentaDirecta` permanece en dominio, reservado al flujo específico Venta Directa que genera su Pedido automáticamente con CanalVenta.Presencial.

✅ `CanalVenta` requerido en `Pedido`, separado de `TipoPedido`, visible en creación, listado y
detalle. No se duplica en `Venta`; los pedidos históricos se migran a `Otro` y Venta Directa usa
`Presencial` automáticamente.

✅ Ventas completas asociadas a pedidos.

✅ Al completar una venta se liberan todas las reservas del pedido en la misma transacción, incluidas las sustituidas/no utilizadas, conservando el estado físico de las unidades no vendidas. Un pedido Completado termina sin reservas activas.

✅ Venta presencial directa mediante creación automática de un `Pedido` de tipo `VentaDirecta`
con código `PED-VD-<GUID>` y una `Venta` con código `VEN-VD-<GUID>`. Ambos códigos técnicos se generan
sin captura de la usuaria; toda venta conserva un `PedidoId` y no existe venta sin pedido.

✅ Ventas de catálogo siempre sin `UnidadInventario`: Pedido → Venta → Deuda/Pago.

✅ Pagos y abonos globales por cliente.

✅ Cálculo automático de saldo.

✅ Cancelación protegida de ventas antes de entrega, conservando detalles históricos. Una unidad liberada puede revenderse mediante otro pedido; nunca participa simultáneamente en dos ventas `Registrada`. `EstadoVenta` solo admite `Registrada` y `Cancelada`.

✅ Dashboard de negocio real en `/`, protegido por autenticación, con total adeudado, valor y unidades
de inventario disponible, pendientes de entrega, utilidad por periodo, métricas tipadas por canal, últimos
pagos y últimas ventas.

Las definiciones V1 del Dashboard son explícitas: deuda = ventas `Registrada` menos pagos; inventario
disponible = suma de `UnidadInventario.Costo` y conteo donde el estado es `Disponible`; pedidos activos
= `Pendiente + Confirmado`; ventas recientes = solo `Registrada`; pedidos por canal = todos excepto
`Cancelado`; ventas y monto por canal = solo `Registrada`, con monto de `DetalleVenta.PrecioFinal`.
La utilidad usa `DetalleVenta.PrecioFinal - DetalleVenta.CostoUnitario` en un rango inclusivo.

Pendiente de entregar cuenta únicamente unidades físicas `Vendida`; no se deriva de pedidos activos. `DashboardDto.PedidosActivos` se conserva con su definición original aunque ya no ocupa una tarjeta principal. Acciones rápidas: Registrar abono (`/pagos`), Venta directa (`/ventas/nueva?modo=directa`), Registrar pedido (`/pedidos/nuevo`) y Buscar cliente (`/clientes`).

Los enlaces contextuales admiten `/clientes?saldo=pendiente` (Saldo > 0 provisto por backend), `/pedidos?estado=activos` (Pendiente + Confirmado) y `/inventario?estado=disponible` o `estado=vendida`. Sin query se conservan todos los registros; cada filtro tiene una forma visible de quitarse. No se recalcula saldo en Razor.

✅ `Producto.PrecioSugerido` como referencia editable al vender.

✅ Código de barras opcional en `Producto`.

✅ Autenticación completa y protección de rutas implementadas en Fase 5.1.

✅ Aplicación privada, sin autorregistro público y con autorización basada en usuario autenticado.

✅ Shell visual responsive con sidebar, topbar, drawer móvil y área principal de contenido.

✅ Navegación base implementada para los módulos de V1, con Dashboard real como página principal.

✅ Módulo Blazor de clientes implementado en Fase 5.3: listado, búsqueda, registro, edición,
detalle, consulta del saldo calculado por el backend e historial de ventas y pagos/abonos,
con presentación responsive.

✅ ClienteDetalle separa pendientes actuales (sin límite de antigüedad, excluyendo reservas de pedidos Cancelado/Completado) de Ventas y Pagos. Ambas secciones cargan meses con actividad bajo demanda, independientemente y mediante SQL; el saldo global no depende de los meses mostrados.

✅ Módulos Blazor de productos y categorías implementados en Fase 5.4: listado de ambos,
búsqueda de productos, registro, edición y detalle de producto, selección de categorías reales,
precio sugerido claramente identificado y presentación responsive.

✅ Módulo Blazor de inventario implementado en Fase 5.5: listado, búsqueda, filtro por estado,
recepción de mercancía y transiciones físicas manuales autorizadas, con estado y reserva
presentados por separado y diseño responsive.

✅ Módulo Blazor de pedidos y reservas implementado en Fase 5.6: listado, creación con múltiples
detalles, consulta, adición de detalles, reserva y liberación de unidades físicas, y cancelación
de pedidos con liberación atómica de reservas. Los pedidos de catálogo no usan inventario y la
presentación conserva separados el estado físico y la reserva.

✅ Módulos Blazor de ventas y pagos/abonos implementados en Fase 5.7: listado y detalle de ventas,
registro completo desde pedido físico o de catálogo y venta presencial directa con pedido automático,
códigos técnicos de pedido y venta directa generados automáticamente, cancelación delegada al backend,
selección de unidades disponibles compatibles, costo de catálogo capturado manualmente, saldo consultado
desde `IClienteService`, registro de pagos globales por cliente
e historial, con doble submit protegido y presentación responsive.

✅ Módulos Blazor de compras y proveedores implementados en Fase 5.8: listados responsive,
registro de proveedores, compra con múltiples detalles y código `COM-<GUID>` automático, detalle,
reglas de origen delegadas a `CompraService` y comprobante opcional real JPG/JPEG, PNG, WebP o PDF.
Los archivos se validan hasta 10 MB, se almacenan fuera de SQLite con ruta relativa y nombre
`CMP-<GUID>`, y solo se consultan mediante un endpoint autenticado.

✅ Catálogo nunca genera `UnidadInventario`, tanto en Compra como en Pedido/Venta.

✅ Inicio y presentación del login alineados con la identidad visual de ResellManager.

## Pendiente para fases posteriores

🟡 Edición/eliminación de detalles, reactivación de pedidos e historial avanzado de reservas.

🟡 Endurecimiento V2 de concurrencia en reservas: exclusión mutua por `UnidadInventarioId`, sin bloqueo global, con protección adicional en persistencia/transacción para impedir que dos procesos reserven simultáneamente la misma unidad. Debe incluir pruebas concurrentes reales y garantías de progreso/espera acotada.

🟡 Endurecimiento V2 de concurrencia para saldo global por cliente en ventas, pagos/abonos y cancelaciones.

🟡 Evaluar en V2 una orquestación transaccional atómica para la creación conjunta de `Pedido` y `Venta`
si el escenario multiusuario lo requiere; V1 conserva explícitamente las dos operaciones actuales.

🟡 Eliminación o desactivación segura de clientes y categorías, pendiente de reglas
que preserven relaciones e historial. Producto cuenta con [Gestión v1.6.0](modules/gestion-productos-v1-6.md)
implementada en rama sin despliegue, con archivo/restauración y borrado excepcional.

## Pendiente de información del negocio

🟡 Confirmar porcentajes de comisión de catálogo por proveedor/categoría.

🟡 Confirmar la base/fórmula utilizada por cada proveedor para calcular la comisión.

## Fuera del alcance V1 actual

❌ IA.

❌ Integraciones automáticas con Facebook o WhatsApp.

❌ Tienda Web/ecommerce; `CanalVenta.Web` solo prepara el concepto de dominio.

❌ OCR.

❌ Integración automática/API con WhatsApp en el alcance original. La consulta
manual por enlace se añadió posteriormente en [V1.4](modules/catalogo-v1-4.md).

❌ Multiusuario avanzado.

❌ Roles/permisos y administración de usuarios.

❌ PostgreSQL y CI/CD complejo. El despliegue productivo no se ejecutó como parte del cierre funcional; se realizó posteriormente como operación V1, según el estado operativo anterior.

❌ Exportación y notificaciones.

❌ Funcionamiento offline.

❌ Devoluciones y cambios de unidades ya entregadas; requieren un flujo específico futuro.

## Cierre técnico de Fase 5.10

Apartados se resuelven con Pedido + Reserva, no con otro módulo. Se corrigen presentación, navegación, códigos técnicos, errores de selección, IDs inválidos y doble submit sin cambiar las reglas existentes. Las migraciones de arranque son independientes del usuario inicial y el almacenamiento de comprobantes se valida fuera de `wwwroot`.

La evidencia de pruebas, las rutas definitivas y cualquier validación visual pendiente están en [Fase 5.10 — Cierre V1](18_Fase510_CierreV1.md). El cierre técnico no equivale a despliegue productivo ni a validación multiusuario concurrente.

### Ajustes finales de productividad V1

- Compra permite buscar y crear Producto/Proveedor sin abandonar el flujo; el alta se ofrece tras una búsqueda sin resultados y se autoselecciona. Es posible iniciar sin proveedores y crear el primero. PRO- y código de barras manual/opcional no cambian.
- Pagos busca Cliente por nombre completo o teléfono y conserva `?cliente=id`; no se agrega CodigoInterno a Cliente.
- Clientes ofrece Todos / Con deuda (`saldo=pendiente`) combinado con búsqueda, conservada en `buscar` al alternar el filtro. Acciones rápidas mantiene rutas y grid, con botones de 5rem (80px con fuente base de 16px).
- Compra, Pedido manual, Venta Directa, Pago/abono, recepción y entrega de inventario tienen revisión previa. Revisar/Editar no persiste; Confirmar utiliza los servicios actuales. Las altas simples y las confirmaciones de cancelación existentes no se duplican.
- Sin migraciones, cambios de fórmulas, lector/cámara ni Informes V2. Ver decisiones 021–022 y evidencia de pruebas/aceptación pendiente en el cierre V1.
- Consulta de catálogos e historiales (decisión 023): Categoría combinable en Productos; búsqueda de Proveedores; códigos, estados y fechas en historiales operativos, con orden descendente y meses en español. Pedidos ofrece entrega pendiente física real; Pagos filtra solo el historial sin alterar saldo. Los filtros operativos son compartibles mediante URL. Acciones rápidas conserva 5rem de altura y aumenta el texto a 1.05rem.
