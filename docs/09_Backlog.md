# Backlog

- [x] v1.6.0 en rama: gestión centralizada de grupos, pestañas y conteos globales, vista cotidiana individual/agrupada, alta de variantes, selección explícita desde Etiquetas y miniaturas existentes.
- [x] v1.6.0 en rama: calzado convencional/hombre/mujer/unisex, clasificación estable en categoría validada por servidor, decimales exactos y límites de captura con conservación de históricos. [Contrato](modules/gestion-productos-v1-6.md).
- [ ] v1.6.0 (aprobado 13/12/2026): inventario agrupado con miniaturas, totales y desglose, vista individual, resumen y filtros avanzados de producto e inventario; implementar y validar [requisitos y aceptación](modules/inventario.md#ampliación-v160-inventario-agrupado-y-filtros-avanzados).
- [ ] v1.6.0: QA visual móvil/escritorio en navegador compatible y aceptación física de impresión vigente. Las pruebas de render y estado no certifican esa aceptación.

- [x] Hotfix 03/12/2026: ajuste visual de nombres largos en SVG/PDF/B1 (dos líneas, 8–6 pt y puntos suspensivos), con atributos y datos completos; desplegado en v1.5.1; aceptación funcional/física pendiente. [Contrato](modules/etiquetas-b1.md#diseño-y-geometría).

- [x] 03/12/2026: despliegue v1.5.0, integración PR #31/#32 y tres migraciones EF verificadas; [registro](deployment/produccion-v1-5-0-20261203.md). Pendiente aceptación física de impresión integrada.

- [x] 03/12/2026: finalización de etiquetas manual/directa con limpieza tras registro exitoso, cierre automático directo y conservación ante fallos; [contrato](modules/etiquetas-b1.md#finalización-y-nuevo-lote).
- [x] 03/12/2026: reorganización de Etiquetas con diálogo adaptable, preferencias locales y diseño único SVG/PDF/B1 con logo de contorno y código exacto legible; [contrato y límites de verificación](modules/etiquetas-b1.md).

## Ampliación financiera y de productos

- [x] 02/12/2026: integración directa B1 Bluetooth/Bluefy y USB, preview 384 puntos, cantidades manuales/existencias, ajustes y bloqueo persistente por lote, con simulación automatizada. [Contrato](modules/etiquetas-b1.md).
- [ ] Aceptación física autorizada de la integración B1 por Bluetooth/Bluefy y USB, alineación y lectura; el driver Bluetooth aislado ya fue validado por el usuario.

- [x] Implementación en rama de apertura única, ajustes/reversiones, CF, pagos mixtos y anulaciones con efectos auditados.
- [x] 02/12/2026: UX de apertura con buscador compartido por nombre/teléfono, identidad real sin recaptura, modo cliente nuevo y limpieza de captura conservando el borrador; controles, CSV y paginación adaptables. [Validación y QA responsive pendiente por límites del entorno](auditorias/movimientos-ajustes-cf-productos-20261123.md#ux-de-apertura-de-cartera--02122026-guatemala).
- [x] 02/12/2026: retirada la autorización administrativa temporal de apertura, ajustes/reversiones, anulación CF y sus exportaciones; acceso con cualquier cuenta Identity autenticada, preservando auditoría y validaciones. Costos conserva su autorización.
- [x] XLSX/PDF financieros, precios móviles, filtros, variantes, fichas agotadas y etiquetas por Producto.
- [x] 02/12/2026: correcciones de aceptación implementadas: diálogo inmediato de reversión y selector público compacto con miniaturas propias/atributos diferenciadores. [Contrato](modules/operaciones-financieras-y-productos.md).
- [ ] Ejecutar pruebas .NET/HTTP y QA 320/390/1440 de estas dos correcciones fuera del aislamiento; completar revisión con el responsable de API pública/enlaces agotados REG-AC-02. [Bloqueos y evidencia](auditorias/movimientos-ajustes-cf-productos-20261123.md#correcciones-de-aceptación-de-reversión-y-variantes--02122026).
- [x] Costos desconocidos, migración acotada con respaldo y notas/informes originales y revisados.
- [x] Códigos cortos por Producto, migración/alias verificables, Excel NIIMBOT sin Copias y PDF/vista previa 50 × 30 mm (29/11/2026, solo rama).
- [x] Mejora incremental: copias individuales editables, total automático, Copias numérica en Excel sin duplicar filas y scanner existente en Etiquetas (30/11/2026); la implementación del 29/11 citada arriba es histórica.
- [ ] Validación física de etiquetas NIIMBOT/iPhone y lectura; despliegue autorizado de la migración de códigos con respaldo y aplicación operativa de costos históricos con alcance revisado.

[Contrato de implementación y validación](modules/operaciones-financieras-y-productos.md). Las casillas de implementación no acreditan despliegue.


V1 está en producción. Este backlog conserva entregas de fases y distingue ampliaciones posteriores; sus pendientes V2 no se consideran resueltos por el despliegue. El estado operativo vigente se mantiene en el [runbook V1](deployment/deployment.md) y las versiones en el [changelog](../CHANGELOG.md).

## V1.4 — Mejoras de catálogo (publicadas en v1.4.0; QA físico específico pendiente)

Contrato: [V1.4 de Virtuosa Store](modules/catalogo-v1-4.md). Rama
`feature/catalogo-v1-4` desde `v1.3.0`; integrada a `main` (PR #17) y `develop` (PR #16). Posteriormente, el scanner V2.1 se integró en `develop` el 17/10/2026 (`0c7cead`); el [cierre técnico posterior](auditorias/scanner-v2-1-cierre-tecnico-20261017.md) registra las correcciones integradas en `develop` y `main` tras la validación física confirmada en iPhone 14 Plus con Brave.

- [x] Galería de 0 a 8 fotos por producto, con portada, orden y gestión autenticada; preservar imágenes históricas.
- [x] Miniaturas y visor público con zoom/pinch, swipe, teclado y accesibilidad.
- [x] Subcategorías de máximo dos niveles, migración EF y filtros jerárquicos.
- [x] Filtro público por marca usando `Producto.Marca`, combinable con búsqueda/categoría.
- [x] Reconexión no modal en catálogo público; mantener modal administrativo.
- [x] Indicador verde `Disponible` sin alterar regla de publicación.
- [x] Botón WhatsApp en detalle con nombre y enlace canónico precargados; número configurable y ausencia segura si no se configura.
- [x] Validación inicial: tests automatizados, QA responsive emulado y cierre documental; resultados históricos en [V1.4](modules/catalogo-v1-4.md).

**Ajustes UX posteriores implementados:**

- [x] Portada por raíces: bloques de tres carruseles horizontales, hasta diez productos por raíz y «Ver todos».
- [x] Vista raíz con chips de hijas y búsqueda/marca combinables; listado real en SQLite de dieciséis en dieciséis y opciones públicas independientes acotadas.
- [x] Formulario de Producto/alta desde Compra: selectores raíz→hija, validación del contexto en servidor y progreso verificable por archivo durante preparación/transferencia; guardado atómico con spinner sin contador.
- [x] Aviso público mínimo sin modal, sincronizado al cambiar layout y restaurar historial, con modal administrativo conservado. [Diagnóstico](modules/catalogo-v1-4-ajustes-ux.md#8-diagnóstico-de-reconexión-y-límites-de-evidencia) separa defecto local corregido de causa aún no confirmada de la captura en iPhone.
- [x] Cobertura automática y contratos documentados de [ajustes UX](modules/catalogo-v1-4-ajustes-ux.md); los resultados iniciales no certifican esta iteración.
- [x] Validación consolidada de ajustes UX: compilación sin advertencias/errores, 942/942 .NET, 134/134 JS, CSS generado y 193 comprobaciones de navegador; enlaces/diff revisados. [Resultados y límites](modules/catalogo-v1-4-ajustes-ux.md#9-validación-final-y-qa-físico).

- [x] QA exploratorio comunicado en iPhone: navegación del catálogo y fotografías desde cámara y galería, sin fallos observados por el usuario (09/10/2026; navegador/modelo de la sesión no confirmados).
- [ ] QA específico restante: Safari, Android, carruseles/carga incremental, chips/historial, desconexión/caché, gestos, accesibilidad y apertura de WhatsApp configurado. Confirmar causa de la captura original; emulación no lo certifica.
- [x] Integración de V1.4 en `main` y `develop` (PR #17 y #16), conservando en ese momento la documentación V2.1 sin incorporar su implementación. El scanner V2.1 se integró posteriormente en `develop` el 17/10/2026.
- [x] Tag Git y GitHub Release global `v1.4.0` sobre `691b1ad`, incluyendo catálogo V1.4, hotfix, API temporal y scanner V2.1.
- [x] Despliegue de `main` verificado el 17/10/2026, con respaldo consistente, imagen identificada y 15 comprobaciones finales. [Registro de producción](deployment/produccion-v1-4-0-20261017.md).

## Hotfix de productos v1.4.1 completado

- [x] Miniaturas administrativas, caché privada y scroll infinito; generación de 124 miniaturas existentes y aceptación del responsable en producción. [Cierre y evidencia](deployment/produccion-hotfix-productos-20261022.md).
- [x] Cierre de changelog/documentación y tag `v1.4.1` sobre el código desplegado `5e16db0`; integración mediante PR #30.

## Backend V1 completado

- [x] Separar reserva comercial del estado físico de inventario.
- [x] Exigir correspondencia exacta entre cantidades de pedido y venta.
- [x] Registrar ventas completas sin adición posterior de artículos.
- [x] Proteger cancelaciones frente a pagos que producirían saldo negativo.
- [x] Endurecer transiciones físicas y recepción de mercancía.

## Fase 5.1: autenticación

- [x] Implementar login y logout con ASP.NET Core Identity.
- [x] Proteger globalmente las páginas de negocio.
- [x] Mantener el login público y eliminar el flujo de autorregistro.
- [x] Crear el usuario inicial mediante configuración segura opcional.
- [x] Cubrir autenticación y sesión con pruebas de integración.
- [ ] Incorporar roles y permisos si el negocio evoluciona a una tienda física con trabajadores.
- [ ] Incorporar administración de usuarios desde la aplicación cuando existan varias cuentas que deban crearse, deshabilitarse, restablecerse o asignarse a roles.

## Fase 5.2: shell visual y navegación

- [x] Implementar el layout principal con sidebar, topbar y área de contenido.
- [x] Implementar navegación base y estado activo para los módulos previstos.
- [x] Adaptar el shell para escritorio, tablet y teléfono con drawer móvil.
- [x] Integrar usuario autenticado y logout POST protegido en la topbar.
- [x] Crear inicio sin métricas ficticias; el Dashboard de Fase 5.9 sustituyó el placeholder inicial.
- [x] Ajustar visualmente login y error sin modificar su arquitectura de autenticación.
- [x] Implementar las pantallas y operaciones V1 de cada módulo (Fases 5.3 a 5.9).

## Endurecimiento de concurrencia — avance en rama y alcance V2

La ampliación financiera incorpora revalidación bajo transacciones SQLite, comandos persistentes y tokens EF de estado/reserva/cierre de apertura. Las garantías por cliente/unidad para escalado y la matriz simultánea general V2 siguientes no se consideran completadas por esta protección local.

### Saldo global por cliente

- [ ] Revisar todas las operaciones que afectan el saldo global de un cliente como sección crítica lógica: registrar venta, registrar pago/abono y cancelar venta.
- [ ] Implementar exclusión mutua para impedir que dos operaciones incompatibles sobre el saldo del mismo cliente se ejecuten simultáneamente.
- [ ] Añadir una segunda capa de seguridad a nivel de persistencia/transacción o control de concurrencia, además de la coordinación a nivel de aplicación.
- [ ] La solución no debe depender de suposiciones sobre la velocidad relativa, orden de ejecución o temporización de tareas/procesos asíncronos.
- [ ] Garantizar progreso: procesos u operaciones que no participan en la sección crítica de un cliente no deben bloquear indefinidamente a los que sí desean entrar.
- [ ] Garantizar espera acotada: ninguna operación que solicite acceso a la sección crítica debe poder ser postergada indefinidamente.
- [ ] Definir el alcance del bloqueo por cliente, evitando un bloqueo global del sistema cuando dos clientes distintos puedan procesarse de manera independiente.
- [ ] Agregar pruebas de concurrencia para pagos, ventas y cancelaciones simultáneas sobre el mismo cliente.

### Reservas de inventario — V2

- [ ] Tratar la asignación y liberación de una reserva como sección crítica por `UnidadInventarioId`, de modo que una misma unidad no pueda ser reservada simultáneamente por dos procesos/circuitos distintos.
- [ ] Implementar exclusión mutua por unidad, no un bloqueo global: dos reservas sobre unidades físicas diferentes deben poder procesarse de forma independiente.
- [ ] Mientras una operación de reserva/cancelación sobre una unidad esté en curso, una segunda operación incompatible sobre esa misma unidad debe esperar o ser rechazada de forma controlada antes de modificar la reserva.
- [ ] Mantener la validación actual del backend (`DetallePedidoReservaId`) como regla de negocio, pero complementarla con coordinación de concurrencia real; deshabilitar botones en Blazor no se considera protección suficiente.
- [ ] Añadir una segunda capa de seguridad en persistencia/transacción para evitar condiciones de carrera incluso si en el futuro existen varias instancias de la aplicación.
- [ ] La solución debe ser independiente de temporización, garantizar progreso y evitar espera indefinida/starvation.
- [ ] Agregar pruebas de concurrencia verdaderamente simultáneas: dos intentos de reservar la misma unidad para detalles distintos, reserva vs. cancelación de la misma unidad y cancelación de pedido vs. reserva concurrente.
- [ ] Revisar el contrato de `CancelarReservaAsync` para decidir si en V2 debe recibir/validar también el contexto de pedido o detalle y no únicamente `unidadInventarioId`.

- [ ] Revisar si existen otras secciones críticas además del saldo y las reservas una vez que la UI y los flujos reales estén completos.
- [ ] Considerar estas protecciones obligatorias antes de un escenario V2 multiusuario con operaciones simultáneas.

## Catálogo: información pendiente del negocio

- [ ] Confirmar porcentajes de comisión por categoría para cada proveedor de catálogo.
- [ ] Confirmar la base exacta o fórmula que utiliza cada proveedor para calcular la comisión.
- [ ] Diseñar configuración de comisiones por proveedor y categoría.
- [ ] Al automatizar comisiones, guardar snapshot del porcentaje y/o monto aplicado en cada venta para preservar historial.

## Flujos operativos y futuros

- [x] V2.1: base del scanner en Venta Directa e Inventario implementada y validada automáticamente según el [contrato operativo](modules/scanner-operativo-v2-1.md).
- [x] V2.1: agrupar Venta Directa por lote de agregado: Producto ×N, códigos físicos, un solo Precio final por unidad y la misma agrupación en revisión; agregados separados del mismo Producto permanecen como lotes independientes.
- [x] V2.1: integrar scanner en Nueva compra; coincidencia local selecciona Producto y código inexistente puede abrir Registrar producto reutilizando el alta asistida, regresando autoseleccionado al detalle original.
- [x] V2.1: integración del scanner en `develop` (`0c7cead`, 17/10/2026), conservando catálogo V1.4 y API temporal.
- [x] V2.1: resolver el bloqueo de compilación del entorno auditado y cerrar regresión integrada, combinación scanner/galería y CSS generado según el [cierre técnico](auditorias/scanner-v2-1-cierre-tecnico-20261017.md), integrado en `develop` y `main` tras la aceptación física.
- [x] V2.1: validación física de la rama corregida confirmada por el usuario en iPhone 14 Plus con Brave (17/10/2026); aceptación registrada en el [cierre técnico](auditorias/scanner-v2-1-cierre-tecnico-20261017.md). Versiones exactas y desglose de casos no comunicados; no certifica Safari.
- [x] Ampliación en rama: anulación completa CF con devolución efectiva y recepción de unidades vendidas/entregadas.
- [ ] Diseñar cambios, devoluciones parciales y devoluciones de otras ventas para unidades entregadas.

---

## Fase 5.3: clientes

- [x] Listar clientes.
- [x] Registrar cliente.

- [x] Editar cliente.

- [ ] V2: definir eliminación/desactivación segura de clientes, preservando relaciones con ventas, pagos, pedidos e historial. Evaluar borrado lógico como alternativa preferente al borrado físico.

- [x] Buscar cliente por los criterios soportados por `IClienteService`.
- [x] Consultar detalle de cliente.

- [x] Consultar Ventas y Pagos/abonos del cliente mediante carga mensual SQL incremental e independiente, conservando el saldo global.
- [x] Separar pendientes actuales sin límite de antigüedad; excluir reservas de pedidos Cancelado/Completado.

- [x] Consultar saldo calculado por el backend.

---

## Fase 5.4: productos y categorías

- [x] Listar productos.
- [x] Buscar productos mediante `IProductoService.BuscarAsync`.
- [x] Registrar producto.
- [x] Editar producto.
- [x] Consultar detalle de producto.
- [x] Ampliación posterior: capturar `CodigoBarras` con cámara en alta/edición mediante el scanner compartido, conservando entrada manual.
- [x] Ampliación posterior: búsqueda asistida externa al agregar producto, con coincidencia local primero, revisión antes de importar, fallback Open Facts/UPCitemdb e imagen externa pendiente hasta el guardado.
- [x] v1.6.0 en rama, sin despliegue: archivo/restauración y eliminación excepcional sin dependencias, con revisión de lotes y preservación del historial. [Contrato y QA pendiente](modules/gestion-productos-v1-6.md).

---

## Fase 5.5: inventario

- [x] Listar unidades físicas mediante `IInventarioService`.
- [x] Buscar y filtrar unidades por estado físico mediante el backend.
- [x] Mostrar producto, identificación de unidad, compra/origen, ingreso y costo real de la unidad.
- [x] Presentar el estado físico y la reserva comercial como conceptos separados.
- [x] Registrar recepción parcial de unidades compradas o en tránsito, agrupada por Compra y Proveedor, sin alterar reservas existentes ni mezclar compras en una confirmación.
- [x] Alcance original de Fase 5.5: exponer únicamente las transiciones manuales `Comprada → EnTransito` y `Vendida → Entregada`.
- [x] Integrar creación de unidades mediante la UI de compras; Inventario no crea unidades directamente y `CompraService` conserva la autoridad.
- [x] Integrar creación y cancelación de reservas en la UI de pedidos; Inventario continúa como consulta del estado físico y la reserva.

### Ampliación posterior implementada en V1: pérdidas

- [x] Permitir `Comprada/EnTransito → Perdida` con confirmación e irreversibilidad en el flujo actual.
- [x] Liberar la reserva de la unidad perdida y conservar unidad, compra, costo e historial.
- [x] Excluir pérdidas de recepción, reserva y venta; contabilizarlas separadamente de recibidas y pendientes de recibir. Esto no implementa el conteo físico futuro de V3.

---

## Fase 5.6: pedidos y reservas

- [x] Listar pedidos con cliente, tipo, estado, detalles y total estimado.
- [x] Crear pedidos con clientes y productos reales y múltiples detalles.
- [x] Consultar el detalle completo del pedido.
- [x] Agregar detalles a pedidos pendientes o confirmados.
- [x] Visualizar las unidades reservadas por detalle sin confundir reserva con estado físico.
- [x] Reservar unidades del mismo producto en pedidos físicos, respetando cantidad y estados terminales.
- [x] Permitir reservas de unidades compradas, en tránsito o disponibles.
- [x] Cancelar una reserva sin alterar compra, unidad ni estado físico.
- [x] Cancelar un pedido mediante IPedidoService, liberando todas sus reservas de forma atómica.
- [x] Mantener pedidos de catálogo completamente fuera del inventario físico.
- [x] Presentar listado, formulario, detalle y reservas de forma responsive.
- [ ] V2: endurecer concurrencia de reservas con exclusión mutua por `UnidadInventarioId` y protección de persistencia para impedir doble reserva simultánea.
- [ ] V2: definir edición de detalles de pedido.
- [ ] V2: definir eliminación de detalles de pedido.
- [ ] V2: definir reactivación de pedidos cancelados.
- [ ] V2: incorporar historial avanzado de cambios de reservas.

---


## Fase 5.7: ventas

- [x] Listar ventas registradas y canceladas con tabla de escritorio y cards móviles.
- [x] Consultar detalle, total y utilidad histórica desde `VentaDto`.
- [x] Registrar toda venta desde un pedido elegible mediante `IVentaService.RegistrarDesdePedidoAsync`.
- [x] Registrar ventas presenciales directas creando primero un `Pedido` de tipo `VentaDirecta` con código automático `PED-VD-<GUID>`.
- [x] Generar automáticamente el código técnico `VEN-VD-<GUID>` de la venta presencial directa, sin captura de la usuaria.
- [x] Mantener la regla de que toda venta tiene `PedidoId`; no existen ventas libres ni ventas sin pedido.
- [x] Construir exactamente un detalle de venta por cada unidad solicitada en el pedido, sin venta parcial.
- [x] Para venta física, seleccionar únicamente unidades `Disponible`, compatibles y sin reserva ajena, priorizando reservas del mismo pedido.
- [x] Mantener en la misma transacción de `VentaService` la transición `Disponible → Vendida`, liberación de TODAS las reservas del pedido y su finalización. Las reservas sobrantes/sustituidas se liberan sin alterar el estado físico de unidades no vendidas; Pedido Completado implica cero reservas activas.
- [x] Para catálogo, capturar manualmente `CostoUnitario` y `PrecioFinal` sin usar `UnidadInventario`.
- [x] Cancelar ventas registradas mediante `IVentaService.CancelarAsync`, sin duplicar reglas de unidades, pedido o saldo en Blazor.
- [x] Proteger registro y cancelación contra doble submit en UI.
- [x] Mantener las ventas canceladas en modo de consulta.
- [ ] V2: endurecer concurrencia de saldo por cliente e inventario físico sin bloqueo global.
- [x] Auditar todos los códigos internos: Pedido y Venta normales automáticos; Producto también automático en backend como `PRO-<GUID>` tras validación manual V1 (histórico; sustituido en rama el 29/11/2026 por códigos cortos con alias y mapeo); Compra, comprobante y unidades ya automáticos. Ver `15_CodigosYCanalesVenta.md`.
- [x] Restringir Nuevo pedido manual a Importación, Catálogo y Apartado en selector y contrato del servicio. VentaDirecta permanece reservada a su flujo específico.
- [x] Diseñar e implementar `CanalVenta` como concepto separado de `TipoPedido`, persistido en `Pedido`.
- [x] Asignar `CanalVenta.Presencial` automáticamente al pedido de Venta Directa, sin selector adicional.
- [x] Migrar pedidos históricos a `CanalVenta.Otro` sin inferir su origen.
- [x] Excluir ventas libres: toda venta nace obligatoriamente de un pedido.
- [x] Ampliación en rama: `IVentaDirectaService` crea pedido, venta, unidades y cobros CF en una transacción con clave idempotente persistente.

- [x] Registrar apartado mediante `Pedido` de tipo `Apartado`, detalles y reserva de unidades físicas. Satisfecho por Pedido + Reserva, sin entidad ni módulo adicional.

- [x] Cancelar apartado mediante liberación individual de reservas o cancelación de Pedido con liberación atómica de todas ellas, sin cambiar estados físicos.

---

## Fase 5.7: pagos y abonos

- [x] Buscar y seleccionar un cliente real por nombre completo/teléfono, conservando `?cliente=id`, y consultar su saldo mediante `IClienteService.ObtenerSaldoAsync`.
- [x] Revisar saldo actual, abono y saldo previsto antes de registrar pagos globales mediante `IPagoService.RegistrarAsync`.
- [x] Validar preventivamente monto positivo y no mayor al saldo, manteniendo al backend como autoridad.
- [x] Usar los valores reales del enum `MetodoPago`.
- [x] Consultar el historial ordenado mediante `IPagoService.ListarPorClienteAsync`.
- [x] Proteger el registro contra doble submit y recalcular saldo e historial después del pago.

- [x] Permitir cobro total usando la misma entidad `Pago`, sin asociación a una venta específica.

- [ ] V2: endurecer concurrencia de saldo por cliente para venta, pago y cancelación.

---

## Fase 5.9: Dashboard

- [x] Reemplazar el placeholder de `/` por un Dashboard privado con información real.
- [x] Mostrar total adeudado como ventas de clientes identificados menos pagos, más movimientos firmados, sin ocultar saldos negativos inconsistentes.
- [x] Mostrar valor y cantidad de inventario usando exclusivamente unidades `Disponible` y su costo real.
- [x] Definir pedidos activos como `Pendiente + Confirmado`, excluyendo `Cancelado` y `Completado`.
- [x] Mostrar Pendiente de entregar como conteo real de unidades `Vendida`, sin contar `Entregada`, en lugar de la tarjeta de pedidos activos.
- [x] Añadir acciones rápidas: Registrar abono, Venta directa, Registrar pedido y Buscar cliente, con botones táctiles de 5rem.
- [x] Enlazar filtros contextuales de clientes con deuda, pedidos activos e inventario disponible/vendido; Clientes ofrece Todos / Con deuda sin perder el criterio de búsqueda al alternar.
- [x] Mostrar últimos pagos por fecha descendente e Id descendente, respetando el límite solicitado.
- [x] Mostrar últimas ventas únicamente `Registrada`, por fecha descendente e Id descendente, con canal obtenido desde `Pedido`.
- [x] Mostrar los cinco valores de `CanalVenta`, incluso en cero.
- [x] Contar pedidos por canal en todos los estados excepto `Cancelado`.
- [x] Contar y sumar ventas por canal únicamente para ventas `Registrada`, usando `DetalleVenta.PrecioFinal`.
- [x] Consultar utilidad por rango inclusivo con `PrecioFinal - CostoUnitario`, sin usar precio sugerido, pagos ni flujo de caja.
- [x] Mantener consultas y reglas en Infrastructure, sin usar `DbContext` ni agregaciones de negocio en Blazor.
- [x] Separar el error general del Dashboard del error de utilidad y ofrecer reintento controlado.
- [x] Presentar tablas de escritorio y cards móviles sin gráficas, tendencias o porcentajes ficticios.

## Fase 5.8: compras, proveedores y comprobantes

- [x] Buscar productos bajo demanda en Nueva compra por nombre, código de barras o código del sistema; solo sin coincidencias ofrecer alta con el formulario reutilizado, autoseleccionando la línea original.
- [x] Buscar proveedor por nombre/teléfono y crear/autoseleccionar inline, incluso el primer proveedor, conservando la compra.

- [x] Listar compras por fecha descendente con tabla de escritorio y cards móviles.
- [x] Revisar y confirmar compras con proveedor/productos reales, múltiples detalles, costos, total y archivo opcional; Editar conserva el formulario y la persistencia continúa en backend.
- [x] Generar `Compra.CodigoInterno` como `COM-<GUID>` sin captura manual.
- [x] Mantener en `CompraService` la creación de detalles, unidades, costos, estados y fechas por origen.
- [x] Mantener Catálogo completamente fuera de `UnidadInventario`.
- [x] Listar y registrar proveedores, sin exponer eliminación física.
- [x] Adjuntar cero o un comprobante JPG/JPEG, PNG, WebP o PDF de máximo 10 MB.
- [x] Procesar imágenes a un lado máximo aproximado de 1800 px sin ampliar imágenes pequeñas.
- [x] Generar nombres físicos `CMP-<GUID>` y guardar rutas relativas bajo almacenamiento administrado.
- [x] Mantener archivos privados fuera de SQLite y fuera de `wwwroot`.
- [x] Consultar comprobantes mediante un endpoint autenticado por identificador de compra.
- [x] Manejar preparación temporal, confirmación definitiva y compensación ante fallos parciales.
- [x] Proteger registro de compra/proveedor contra doble submit y presentar errores controlados.
- [x] Cubrir reglas de negocio, almacenamiento, seguridad y markup responsive con pruebas automatizadas.

## Categorías

- [x] Crear categoría.
- [x] Editar categoría.
- [x] Listar categorías.
- [ ] V2: definir eliminación/desactivación segura de categorías, preservando productos relacionados e historial.
