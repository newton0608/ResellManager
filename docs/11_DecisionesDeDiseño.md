# Decisiones

Registro canónico de decisiones duraderas. Se conserva la numeración existente
(en lugar de abrir ADRs duplicados). Cada nueva decisión distingue intención,
comportamiento implementado y trabajo pendiente; el roadmap no prueba ejecución.

## 001 La aplicación será una Web App.

Debe funcionar desde iPhone, Android y computadora sin desarrollar aplicaciones nativas.

Alternativas consideradas:
- MAUI
- Flutter
- Aplicación iOS

Resultado:
ASP.NET Core + Blazor

## 002 SQLite como base de datos inicial

Es sencilla, ligera y suficiente para la primera versión.

En el futuro:
Migrar a PostgreSQL si el proyecto crece

## 003 El sistema debe permitir múltiples orígenes de abastecimiento.

- Importación EE.UU.
- Compra local.
- Catálogo (Ágora / Andrea)
- Envíos del hijo

## 004 No desarrollar una aplicación móvil nativa.

Motivo:
Una Web App cubre todos los dispositivos.

Resultado:
Blazor.

## 005 Las ventas por catálogo no generan inventario.

Motivo:
En el flujo vigente del negocio, Catálogo se gestiona como pedido, venta y deuda/pago sin que el producto pase por inventario físico.

Resultado:
Una venta de catálogo registra `DetalleVenta` con Producto, `CostoUnitario` y `PrecioFinal`, sin `UnidadInventario`.

Restricción:
Solo los pedidos de tipo Catálogo generan ventas sin `UnidadInventario`; no existe una opción para convertir ese flujo en inventario físico.

## 006 Una compra de catálogo nunca genera unidades de inventario.

Motivo:
No tiene sentido crear UnidadInventario cuando el producto de catálogo no pasa físicamente por el inventario del negocio.

Resultado:
Una compra de catálogo registra `DetalleCompra` y nunca genera `UnidadInventario`. Esta regla es absoluta en el modelo actual y no admite recepción física ni opciones de UI que la alteren.

## 007 La recepción de mercancía será un caso de uso explícito.

Motivo:
La fecha de compra y la fecha real de ingreso al inventario pueden ser distintas, especialmente en importaciones.

Resultado:
El caso de uso implementado registra fecha de ingreso y mueve unidades `Comprada` o `EnTransito` a `Disponible`, conservando las reservas vigentes. La operación se agrupa por Compra y Proveedor y admite recepción parcial: cada confirmación recibe solo las unidades seleccionadas de una misma Compra, nunca mezcla compras. Las no recibidas conservan su estado físico. Se revalidan los estados en backend antes de persistir.

## 008 Las ventas canceladas conservan historial.

Motivo:
El sistema debe conservar trazabilidad de lo que ocurrió, pero también permitir revender una unidad si la venta fue cancelada antes de la entrega.

Resultado:
Si una venta se cancela antes de entregar, sus unidades pueden volver a Disponible y los DetalleVenta quedan como historial. Si ya existen unidades Entregadas, la cancelación simple no debe permitirse y debe manejarse con un flujo futuro de devolución o cambio.

## 009 La reserva comercial no es un estado físico

Motivo:
Una unidad puede estar `EnTransito` o `Disponible` y, al mismo tiempo, reservada para un cliente. Un único enum no puede representar ambos conceptos sin perder información.

Resultado:
`EstadoUnidadInventario` conserva solo el ciclo físico y `UnidadInventario.DetallePedidoReservaId` identifica opcionalmente la reserva activa. No se crea una entidad `Reserva` independiente en V1. Los pedidos `Catalogo` no reservan inventario físico; cualquier otro tipo de pedido puede reservarlo cuando el flujo lo requiera.

## 010 Una venta se registra completa e inmutable en sus artículos

Motivo:
Agregar artículos después del registro rompe la correspondencia con el pedido y dificulta proteger inventario, saldo e historial.

Resultado:
Las cantidades vendidas deben coincidir exactamente por `ProductoId` con el pedido. Solo entonces el pedido pasa a `Completado`. Una venta registrada no permite agregar detalles; una compra posterior genera otro pedido y otra venta.

## 011 Cancelar una venta no puede producir saldo negativo

Motivo:
Los pagos pertenecen globalmente al cliente. Excluir una venta ya pagada puede dejar más pagos que deuda registrada.

Resultado:
Antes de cancelar se calcula el saldo sin esa venta. Si resulta negativo, se rechaza la operación hasta ajustar o devolver pagos. La cancelación ordinaria de cliente identificado sigue rechazando unidades entregadas. La ampliación CF tiene su proceso específico de devolución completa, descrito en la decisión 028.

## 012 Precio sugerido y precio real permanecen separados

Motivo:
El negocio necesita una referencia de captura sin restringir negociaciones ni distorsionar utilidad.

Resultado:
`Producto.PrecioSugerido` es referencia/default y debe ser no negativo. `DetalleVenta.PrecioFinal` es el precio real y puede diferir. La utilidad usa el costo transaccional y `PrecioFinal`.

## 013 Devoluciones y cambios quedan fuera de esta fase

Resultado:
Devoluciones y cambios quedaron fuera de la fase V1 original. La anulación completa CF está implementada posteriormente en rama según la decisión 028; cambios, devoluciones parciales y de otras ventas continúan pendientes. No se habilitan mediante transiciones manuales arbitrarias.

## 014 Las comisiones de catálogo deben ser configurables y conservar historial

Motivo:
Los proveedores de catálogo muestran directamente el precio final al cliente y dentro de ese importe ya se encuentra incluida la ganancia de la vendedora. El porcentaje de comisión cambia según el tipo o categoría del producto; se recuerdan al menos grupos diferenciados para ropa y calzado, electrodomésticos y productos de limpieza. Los porcentajes exactos y la fórmula/base usada por cada proveedor todavía no están confirmados.

Resultado:
No se codifican porcentajes fijos mientras no exista información confirmada. La automatización futura debe permitir configurar reglas de comisión por proveedor y categoría. Cuando se implemente, cada venta de catálogo deberá conservar como snapshot el porcentaje y/o monto aplicado en ese momento, para que cambios posteriores de configuración no alteren la utilidad histórica.

Mientras las reglas no estén confirmadas, las ventas de catálogo seguirán registrando explícitamente `CostoUnitario` y `PrecioFinal`, que permiten llevar deuda y utilidad sin depender de porcentajes asumidos.

## 015 El saldo requiere endurecimiento de concurrencia después de completar la UI

Motivo:
El saldo de un cliente se calcula a partir de ventas registradas y pagos globales. Operaciones como registrar una venta, registrar un pago/abono o cancelar una venta pueden competir sobre el mismo estado lógico si se ejecutan al mismo tiempo. La validación secuencial actual es suficiente para la etapa de desarrollo y uso inicial, pero no debe asumirse que las tareas asíncronas se ejecutarán en un orden o velocidad determinados.

Resultado:
Una vez completada la UI y validados los flujos reales, se realizará una fase específica de endurecimiento de concurrencia. La sección crítica no se define como la lectura del número de saldo en sí, sino como el conjunto de operaciones que leen y modifican datos que determinan el saldo de un mismo cliente.

La solución deberá cumplir:
- exclusión mutua para operaciones incompatibles sobre el mismo cliente;
- independencia respecto a la velocidad relativa, orden o temporización de procesos/tareas asíncronas;
- progreso: procesos ajenos a la sección crítica no deben impedir innecesariamente que otro proceso avance;
- espera acotada: una operación no puede ser postergada indefinidamente para entrar a su sección crítica;
- granularidad por cliente siempre que sea posible, evitando bloquear globalmente operaciones de clientes distintos.

Se aplicará doble protección: una capa de coordinación a nivel de aplicación y una segunda garantía a nivel de persistencia/transacción o mecanismo de concurrencia apropiado para la base de datos utilizada. La implementación concreta se decidirá cuando estén terminados los flujos de UI y antes de considerar el sistema listo para escenarios con concurrencia real.

**Avance posterior en rama (23/11/2026):** las escrituras financieras revalidan dentro de transacciones SQLite, incorporan claves persistentes y tokens EF para estado/reserva/cierre. Esto no completa las garantías generales de escalado y coordinación por cliente/unidad previstas en V2. Contrato y pruebas en [operaciones financieras y productos](modules/operaciones-financieras-y-productos.md).

## 016 La aplicación es privada y usa ASP.NET Core Identity

Motivo:
ResellManager administra información familiar y no necesita adquisición pública de usuarios.

Resultado:
La Fase 5.1 implementa login, logout, cookies seguras y protección de rutas con ASP.NET Core Identity. La autorización inicial exigía únicamente un usuario autenticado. La ampliación en rama exige concesión explícita por ID Identity para operaciones financieras sensibles (decisión 028). No se exponen `MapIdentityApi` ni endpoints o páginas de registro anónimo.

### Roles y permisos futuros

Mientras ResellManager sea utilizado únicamente por la propietaria del negocio o por personas de confianza con el mismo nivel de acceso, no se necesita separar permisos por rol.

Si en el futuro el negocio evoluciona a una tienda física con trabajadores, sí se deberá incorporar autorización por roles o permisos. Ejemplos posibles:

- `Administrador` o `Propietaria`: acceso completo, configuración, reportes, usuarios y operaciones sensibles.
- `Vendedor`: registrar ventas, consultar clientes e inventario y registrar cobros según las reglas permitidas.
- `Bodega` o `Inventario`: registrar recepción, consultar inventario y actualizar operaciones físicas autorizadas, sin acceso necesariamente a información financiera completa.

Los nombres y permisos exactos no se consideran definidos todavía; deberán diseñarse a partir de las responsabilidades reales de los trabajadores. Las tablas de roles de ASP.NET Core Identity se conservan para permitir esa evolución sin reemplazar el sistema de autenticación.

### Administración de usuarios futura

"Administración de usuarios" significa disponer de una pantalla o módulo privado para que una cuenta autorizada pueda gestionar las cuentas que entran a ResellManager. Sería útil cuando existan varios trabajadores y ya no sea práctico crear cuentas manualmente mediante configuración.

Ese módulo podría permitir:

- crear una cuenta para un trabajador;
- deshabilitar o bloquear una cuenta cuando una persona deje de trabajar en el negocio;
- restablecer o cambiar credenciales de acceso;
- asignar o retirar roles;
- consultar qué cuentas existen y si están activas.

No significa administrar `Cliente`; se refiere exclusivamente a las cuentas de acceso al sistema. En V1 no es necesario porque existe un usuario inicial configurable y no hay autorregistro público.

### Usuario inicial

El seed es opcional e idempotente: crea una cuenta solo cuando no existe y están configurados tanto el correo como la contraseña. Nunca reemplaza la contraseña de una cuenta existente. Si falta cualquier credencial, la aplicación inicia normalmente sin crear usuarios.

Desde Fase 5.10 el arranque aplica las migraciones de SQLite **antes e independientemente** del seed. Retirar sus credenciales no impide crear o actualizar el esquema. Una base nueva sin credenciales no tiene usuarios y requiere configurar la cuenta inicial para poder entrar; no existe autorregistro.

En desarrollo se configura con User Secrets desde la raíz del repositorio:

```powershell
dotnet user-secrets set "UsuarioInicial:Correo" "administrador@ejemplo.com" --project src/ResellManager.Web
dotnet user-secrets set "UsuarioInicial:Contrasena" "<contraseña-segura>" --project src/ResellManager.Web
```

En despliegue se pueden usar variables de entorno:

```text
UsuarioInicial__Correo=administrador@ejemplo.com
UsuarioInicial__Contrasena=<contraseña-segura>
```

La contraseña debe tener al menos 12 caracteres e incluir mayúscula, minúscula, número y carácter no alfanumérico. Identity almacena únicamente su hash. Una vez creada la primera cuenta, las credenciales de seed deben retirarse de la configuración del entorno.

## 017 Los comprobantes se almacenan como archivos privados administrados

Motivo:
Los comprobantes contienen información privada, no pertenecen a `wwwroot` y guardar sus binarios como BLOB inflaría SQLite. El sistema de archivos y SQLite tampoco comparten una transacción ACID.

Resultado:
Los archivos se validan detrás de `IAlmacenamientoComprobantes`, se preparan en una carpeta temporal y se confirman con un nombre `CMP-<GUID>` antes de invocar a `CompraService`. La base conserva únicamente una ruta relativa `comprobantes/CMP-...`; la lectura se realiza por `/comprobantes/{compraId}`, que exige autenticación y resuelve el archivo mediante el servicio.

La confirmación se realiza antes del guardado de la compra para impedir que SQLite quede apuntando a un archivo inexistente. Si `CompraService` devuelve un fallo, se elimina el archivo confirmado. Si ocurre una excepción ambigua, se busca la compra por su código único usando el contrato existente: si quedó persistida se conserva el archivo y se recupera el resultado; si no existe se elimina. Si no es posible verificar el estado, se conserva el archivo y se registra un evento crítico, priorizando no romper una referencia que pudiera haber quedado confirmada.

Las imágenes se re-encodean mediante SkiaSharp 4.151.1, con lado máximo de 1800 px y calidad 85 para formatos con pérdida. Los PDF se conservan sin transformación. SkiaSharp y sus activos Linux usan licencia MIT; el despliegue Linux incorpora `SkiaSharp.NativeAssets.Linux.NoDependencies`.

En Fase 5.10 el host rechaza una configuración de almacenamiento dentro de `wwwroot` (incluidas rutas normalizadas con `..`). Los logs de preparación usan un identificador de operación, no el nombre original del archivo. Se mantiene la orientación EXIF y toda la estrategia de limpieza de Fase 5.8.

## 018 Códigos técnicos automáticos, referencias comerciales manuales

Pedido normal usa `PED-<GUID>` y Venta desde pedido `VEN-<GUID>`, creados una sola vez por instancia del formulario y reutilizados durante reintentos. Venta Directa conserva `PED-VD-<GUID>` y `VEN-VD-<GUID>`; cambiar de modo en la misma página conserva su componente y el pedido parcial ya creado. No se promete recuperación del formulario tras recargar o cerrar el navegador ni idempotencia distribuida.

Compra conserva `COM-<GUID>`; comprobantes `CMP-<GUID>.<extensión>` y unidades el código determinista de compra + número de detalle + número de unidad. No cambian las validaciones ni índices únicos del backend.

Decisión original V1: Producto pasó de captura manual a generación backend `PRO-<GUID>`, sin edición ni cambios del índice único. **Actualización aprobada 29/11/2026, implementada en rama:** el formato vigente es `PRO-` + número mínimo de seis dígitos, preferentemente Producto.Id, con reserva transaccional y alternativa libre ante colisión. EF convierte solo el código canónico y registra mapeo/alias inmutables sin cambiar Id, inventario ni relaciones. Los textos históricos permanecen; el resolver rechaza ambigüedades. `ProductoInput` no recibe el código. Detalles en [Códigos](15_CodigosYCanalesVenta.md) y [recuperación](deployment/deployment.md#migración-de-códigos-de-producto).

`Producto.CodigoBarras` continúa externo, manual y opcional. Número de documento, referencia de pago y código de país siguen siendo datos externos manuales. Clasificación completa en `15_CodigosYCanalesVenta.md`.

`TipoPedido.VentaDirecta` permanece en el dominio y conserva su valor persistido, pero está reservado al pedido automático del flujo Venta Directa (CanalVenta.Presencial). Nuevo pedido manual solo admite Importacion, Catalogo y Apartado; selector, modelo y `PedidoService.CrearManualAsync` comparten la lista `TiposPedidoManual.Permitidos`.

## 019 Apartado está resuelto por Pedido + Reserva

No se crea entidad `Apartado`, módulo duplicado ni una segunda reserva. El pedido `TipoPedido.Apartado` describe la intención comercial; sus detalles permiten reservar una o varias unidades compatibles usando `DetallePedidoReservaId`. Liberar una reserva no cambia el estado físico. Cancelar el pedido libera todas sus reservas en el guardado existente del servicio. Catálogo continúa sin unidades físicas.

## 020 Cierre V1 sin ampliar las reglas de negocio

La presentación usa `Q 1,234.56`, fechas visibles `dd/MM/yyyy` y etiquetas amigables por módulo. Los códigos útiles permanecen para trazabilidad; la usuaria navega por nombres y enlaces sin capturar IDs internos. Los controles de doble submit y las cargas secuenciales de servicios compartidos son correcciones de UI, no concurrencia fuerte V2.

No se modifica el esquema en Fase 5.10. Las pruebas de cierre y las limitaciones de validación visual se registran en `18_Fase510_CierreV1.md`. Roles, administración de usuarios, concurrencia multiusuario, devoluciones y ecommerce siguen sin implementar.

## 021 Confirmación previa para operaciones de impacto

Se utiliza revisión previa cuando una operación afecta dinero, inventario, saldo, reservas/estado comercial o múltiples registros relacionados. El objetivo es comprobar la información final y reducir errores sin añadir confirmaciones a cada interacción.

Patrón: Formulario → Revisar → Editar / Confirmar operación → persistencia backend. Revisar y Editar no persisten la operación; los datos permanecen en el modelo del formulario. La confirmación visual NO sustituye validaciones de dominio/Application ni constituye concurrencia fuerte o idempotencia entre sesiones.

`ConfirmacionOperacion` comparte un diálogo nativo modal con título, contenido por módulo, foco inicial en Editar/Cancelar, Escape, restauración de foco, estado ocupado y botones bloqueados durante el envío. Cada página construye su resumen y conserva sus servicios existentes. El contenido largo tiene scroll vertical dentro del diálogo.

Cobertura actual: Compra (incluido comprobante opcional), Pedido manual, Venta Directa, Pago/abono, recepción de mercancía y entrega de unidades vendidas. El paso a En tránsito sigue directo; las cancelaciones de venta, pedido y reserva conservan sus confirmaciones anteriores, sin duplicarlas. Las altas/ediciones simples de Cliente, Producto, Categoría y Proveedor no requieren un paso extra. Crear un maestro inline sí lo guarda inmediatamente; la Compra sigue sin persistirse hasta su propia confirmación.

## 022 Búsqueda incremental en catálogos grandes

Producto en Compra, Proveedor en Compra y Cliente en Pagos usan un solo campo, búsqueda bajo demanda a partir de 2 caracteres, debounce de 300 ms, cancelación de respuestas obsoletas y hasta 12 resultados limitados en el backend. Se utilizan botones de resultado accesibles con Tab/Enter y táctil, con estado anunciado; Escape oculta la lista. Cada consulta usa un scope independiente del circuito.

Producto busca nombre, código de barras y código del sistema; Proveedor, nombre y teléfono; Cliente, nombre completo y teléfono. Cliente no posee CodigoInterno y no se inventa uno. La coincidencia exacta de teléfono/código tiene prioridad, con comparación de nombres mediante LOWER de SQLite (sin prometer normalización de acentos). Los listados normales conservan sus consultas sin límite.

Solo una búsqueda válida sin coincidencias ofrece Agregar en los flujos de alta inline habilitados: Producto y Proveedor desde Compra. No se ofrece durante carga, error, búsqueda vacía ni si hay resultados. Se reutilizan los formularios y servicios; al guardar se autoselecciona el maestro, manteniendo los datos de Compra y la línea original de Producto. En Pagos no se agrega alta inline de Cliente. Los selects pequeños de enums/categorías siguen siendo apropiados.

Producto conserva generación backend PRO- y código de barras manual/opcional. Las altas inline no prometen recuperación tras recargar la página o perder el circuito; el enlace de categorías se abre aparte y permite actualizar la lista sin descartar la compra. Lectores/cámara e Informes continúan en V2.

## 023 Consulta de catálogos e historiales

Los catálogos potencialmente grandes ofrecen búsqueda y filtros útiles, no selectores gigantes. Productos combina nombre/código del sistema/código de barras con Categoría; Proveedores reutiliza BuscarAsync por nombre/teléfono, sin el límite de 12 reservado al autocomplete. Las consultas se ejecutan en SQL y conservan el comportamiento de LOWER de SQLite, sin prometer normalización de acentos.

Pedidos, Ventas, Compras y Pagos se ordenan por su fecha operativa descendente y luego Id descendente. Desde/Hasta son opcionales e inclusivos; un rango invertido o una fecha de URL inválida muestra un mensaje controlado. Pedidos y Ventas buscan por código; Compras por código o nombre de proveedor en un único término. Los filtros de historial se conservan en query string y Limpiar vuelve al historial completo (del cliente seleccionado en Pagos).

Pedidos conserva Activos = Pendiente + Confirmado. Con entrega pendiente consulta pedidos con Venta registrada que tenga al menos una unidad física Vendida; no equivale a pedido activo ni cuenta Catálogo sin unidades. Ventas admite Registrada/Cancelada. El filtro de Pagos afecta únicamente su historial, nunca el cálculo de saldo actual ni el borrador del abono.

Los encabezados mensuales en español son presentación, no entidades de dominio: HistorialMensual prepara una sola colección de grupos para tabla y tarjetas, sin meses vacíos. Cada módulo conserva su propio historial. El formulario Desde/Hasta/Aplicar/Limpiar es compartido y mobile-first, manteniendo el date picker nativo y sus límites de ancho.

ClienteDetalle consulta Ventas y Pagos incrementalmente e independientemente: carga mediante SQL un mes con actividad a la vez, comenzando por el más reciente de cada sección. `Cargar <mes año>` agrega el siguiente mes anterior con actividad, conservando los cargados y el orden fecha/Id descendente; no trae años completos para filtrar en memoria. El saldo actual considera toda la historia relevante. Pendientes se consulta por separado, sin límite de fecha: incluye reservas vigentes y unidades Vendida no entregadas; excluye reservas de pedidos Cancelado/Completado.

Objetivo: localizar operaciones entre cientos o miles de registros y mantener contexto temporal. No se incorporan Informes, analytics, paginación compleja ni nuevos identificadores; no hay cambios de esquema, fórmulas financieras o reglas de Venta Directa.

## 024 Un pedido completado no conserva reservas activas

Motivo:
Evitar unidades bloqueadas o «reservas fantasma» cuando una venta usa una unidad distinta de la previamente reservada.

Resultado:

- La venta sigue permitiendo sustituir la unidad reservada por otra del mismo producto, `Disponible` y sin reserva ajena, respetando las cantidades del pedido.
- Al completar el pedido se liberan todas las reservas de todos sus detalles, incluidas las sobrantes o sustituidas. Pedido `Completado` implica cero reservas activas.
- Solo las unidades incluidas en la venta pasan a `Vendida`; las restantes pierden únicamente `DetallePedidoReservaId` y conservan su estado físico (`Comprada`, `EnTransito` o `Disponible`).
- La liberación, el registro de la venta y la finalización del pedido ocurren en la misma transacción; un fallo no confirma cambios parciales.
- La consulta de pendientes del cliente excluye reservas de pedidos `Completado` y `Cancelado`, incluso si encuentra asociaciones históricas inconsistentes. Esto no implica una migración ni una limpieza retroactiva de datos.

## 025 Preservar clientes y productos con historial

**Estado actualizado el 05/12/2026:** Producto implementa archivo/restauración
con borrado excepcional sin dependencias en la rama de v1.6.0, sin despliegue.
Cliente conserva pendiente la desactivación/reactivación.

Decisión original del 05/10/2026: no eliminar físicamente clientes ni productos,
con o sin historial, y ofrecer Desactivar / Reactivar. En aquella fecha las
entidades no tenían estado activo y las FK no implementaban borrado lógico.

Revisión aprobada para Producto el 05/12/2026: permite eliminar definitivamente
solo maestros creados por error sin movimientos, referencias históricas ni otras
dependencias. Existencias, reservas, pedidos y anulaciones CF pendientes bloquean
también archivar. Los productos con historial se archivan conservando sus datos,
fotos, identidad y relaciones. Restaurar es explícito y revalida colisiones.
El [contrato de Gestión v1.6.0](modules/gestion-productos-v1-6.md) contiene las
reglas concretas, el inventario de dependencias y las garantías de persistencia.

Pendiente para Cliente: reglas ante deuda u operaciones activas, búsquedas,
operaciones nuevas y reactivación. Categorías/proveedores no reciben la misma
política por analogía.

## 026 Separar dominios público y administrativo

**Estado: separación acordada e implementada operacionalmente; catálogo/Identity
implementados.** Verificación operativa realizada el 05/10/2026.

Virtuosa Store usa `virtuosagt.com`; administración, `app.resellmanager.tech`;
`preview.newtonlab.dev` conserva las pruebas de catálogo. El catálogo consulta
los servicios/productos/inventario existentes, sin otra base de datos. Los
contratos públicos solo devuelven información comercial explícita.

En el host público, `/` sirve el catálogo y
`https://virtuosagt.com/producto/{id}` es la URL limpia operativa. Esa URL no es
un `@page` de Blazor: Caddy la reescribe internamente a
`/catalogo/{ProductoId:int}`, que sigue siendo la ruta declarada por la
aplicación. `/catalogo` redirige a `/`, y `www.virtuosagt.com` redirige al
host canónico. Las rutas administrativas probadas desde el host público responden
404. El routing por dominio limita superficie, pero no sustituye Identity.

La configuración efectiva del VPS que habilita estas reglas fue verificada, pero
todavía no está completamente representada por la configuración versionada del
repositorio; eso queda como deuda de infraestructura/versionado. No se presenta
la URL limpia como un cambio de routing Blazor que no existe.

Configuración técnica, evidencia y compatibilidad de previews viven en
[Dominios](deployment/domains.md). No hay carrito, checkout ni pedidos web; la
tienda ampliada continúa planeada en V2.4.

## 027 Documentación por tarea para agentes

**Estado: adoptada en la auditoría documental e integrada a `develop` el
05/10/2026; `main` sigue sujeto al flujo normal de release.**

Contexto: prompts extensos y documentos de fases mezclan contratos, planes y
evidencia histórica; leerlos todos para un cambio pequeño no es necesario.

Decisión: [AGENTS.md](../AGENTS.md) es un contrato breve y un mapa. Las guías por
módulo enlazan las especificaciones existentes; arquitectura/persistencia,
deployment y este registro conservan sus responsabilidades. Cada tarea lee solo
las referencias pertinentes. No se crea una segunda especificación del mismo
contrato ni se borra evidencia útil para simplificar el árbol.

Flujo: discutir requisitos → documentar acuerdos/criterios de aceptación → prompt
corto → implementar/validar y actualizar estado. Las opciones tentativas quedan
marcadas como análisis; un agente no las transforma en reglas aprobadas.

## 028 Hechos financieros auditables y costos revisables sin sobrescribir originales

**Estado:** requisitos aprobados el 22/11/2026 e implementación desplegada en v1.5.0; [registro de producción](deployment/produccion-v1-5-0-20261203.md). [Contrato canónico](modules/operaciones-financieras-y-productos.md) y [validación](auditorias/movimientos-ajustes-cf-productos-20261123.md).

El saldo sigue derivado e incorpora apertura global única y ajustes/reversiones inmutables. CF conserva pedido técnico y ausencia de cliente, con datos ocasionales en la venta y cobros propios; pedido, venta, inventario y cobros se confirman de forma atómica e idempotente. Su anulación completa distingue decisión, dinero efectivamente devuelto y recepción de mercancía apta/no apta.

Desde el 02/12/2026, apertura, ajustes/reversiones y anulación CF con sus exportaciones requieren autenticación Identity real y conservan actor responsable, sin concesión administrativa temporal. Los IDs Identity configurados explícitamente se mantienen para corregir o migrar costos, sin privilegios por defecto. Un sistema general de roles y administración de usuarios permanece como IDEA futura; esta entrega no lo diseña.

El costo conocido/desconocido es explícito. Las notas de costo real conservan snapshots y habilitan informes originales/revisados con corte UTC. Q0 históricos solo se convierten mediante alcance revisado, respaldo verificado e historial idempotente. La corrección de costo no modifica la deuda del cliente.

Los grupos mantienen productos independientes y la lectura pública separa disponibilidad de listados y acceso directo agotado. Se permite código interno comercial y variantes mínimas, manteniendo privados los maestros nunca recibidos y los datos administrativos. La revisión REG-AC-02 y la prueba física de etiquetas son condiciones de publicación, sin acreditar hardware ni entorno productivo con las pruebas locales.

## 029 Taxonomía de calzado y variantes independientes

**Estado: aprobada e implementada en rama v1.6.0, sin despliegue.**

La semántica de Calzado pertenece a la categoría persistida y se hereda de su
raíz; no se decide por nombre, ID de una base concreta ni bandera del cliente.
La clasificación inicia como General, sin inferencia de históricos. Una talla
unisex tiene dos decimales explícitos y una sola identidad/stock/precio; no se
convierten sistemas automáticamente. Los límites nuevos se aplican a altas y
campos modificados, conservando exactamente los históricos sin corrección tácita.

Los grupos son vínculos de productos independientes y maestros visuales. Crear
variantes no copia stock/historial/código comercial; seleccionar para etiquetas
no prepara ni imprime. Toda propagación de precio/imagen requiere selección
expresa y puntual. [Contrato y límites](modules/gestion-productos-v1-6.md).
