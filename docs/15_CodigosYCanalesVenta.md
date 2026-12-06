# Códigos internos y canales de venta

Estado vigente en rama al 29/11/2026, sin despliegue. La decisión aprobada de códigos cortos sustituye el formato PRO-GUID de Producto e incorpora una migración EF; los formatos de Compra, UnidadInventario, Pedido y Venta se conservan.

## 1. Clasificación y decisión final

Un nombre de propiedad no determina su tratamiento: se revisó `CodigoInterno` en Domain, DTOs, servicios, formularios, pruebas y documentación.

| Campo / flujo | Clase | Captura y formato V1 |
| --- | --- | --- |
| Pedido normal | A: técnico del sistema | Automático: `PED-<GUID>` |
| Pedido de Venta Directa | A: técnico del sistema | Automático: `PED-VD-<GUID>` |
| Venta desde pedido | A: técnico del sistema | Automático: `VEN-<GUID>` |
| Venta Directa | A: técnico del sistema | Automático: `VEN-VD-<GUID>` |
| Compra | A: técnico del sistema | Automático: `COM-<GUID>` |
| Nombre físico del comprobante | A: técnico del sistema (no propiedad CodigoInterno) | Automático: `CMP-<GUID>.<extensión>` |
| UnidadInventario | A: técnico del sistema | Automático en CompraService: `<código-compra>-<detalle:D2>-<unidad:D3>` |
| Producto.CodigoInterno | A: técnico del sistema | Automático en backend: `PRO-000001`, mínimo seis dígitos y ampliable; único e inmutable |
| Producto.CodigoBarras | B: referencia externa | Manual y opcional |
| ComprobanteCompra.NumeroDocumento | B: documento externo | Manual y opcional |
| Pago.Referencia | B: referencia de cobro/banco | Manual y opcional |
| Proveedor.CodigoPais | B: referencia externa | Manual |

Cliente, Categoría, Proveedor, DetalleCompra, DetallePedido, DetalleVenta y Pago no tienen una propiedad `CodigoInterno`. No se agregan campos o generadores para ellos.

## 2. Producto: generación automática y códigos históricos

`ProductoService.CrearAsync` reserva el próximo `Producto.Id` de SQLite y genera `PRO-` + número con formato `D6` dentro de la misma transacción de escritura. Respeta `sqlite_sequence` para no reutilizar IDs eliminados. Ejemplos: Id 1 → `PRO-000001`; Id 1000000 → `PRO-1000000`. No existe un contador comercial adicional. Si el código preferido pertenece a otro producto como código actual, alias o código de fabricante, usa un número superior al máximo numérico ocupado; en esa excepción el número del código puede diferir del Id. Un índice único, la transacción y restricciones de base complementan la validación del servicio.

`ProductoInput` no recibe CodigoInterno; `ProductoDto` conserva el dato de salida. La edición nunca regenera el código. EF y un trigger SQLite impiden cambiarlo después de asignado. `CodigoBarras` sigue externo, manual y opcional; nunca se sustituye con el código interno ni se crea otro identificador especial para etiquetas.

La migración `20261130032356_CodigosProductosCortos` convierte los códigos previos usando preferentemente el Id, sin cambiarlo ni crear productos. Primero resuelve el mapeo completo y evita apropiarse de códigos internos/externos de otros productos, después actualiza únicamente `Productos.CodigoInterno`. `CodigosAnterioresProducto` conserva código anterior, nuevo, ProductoId, versión y fecha UTC; su FK es restrictiva y el historial no admite edición ni borrado. Los snapshots, comandos y lotes históricos retienen sus textos originales.

La conversión, sus validaciones y el registro EF son una transacción. Repetir el arranque no reasigna códigos. Se verifica mapeo completo, códigos asignados, ausencia de nuevas colisiones y claves foráneas antes de confirmar. La recuperación utiliza el respaldo completo previo y la aplicación compatible; no se destruyen alias mediante un downgrade. Procedimiento y validación previa sobre copia en el [runbook](deployment/deployment.md#migración-de-códigos-de-producto).

El resolver local admite código actual, fabricante y alias mediante una consulta por producto: varias coincidencias del mismo producto no lo duplican; varios productos producen un error controlado. Las ambigüedades preexistentes entre códigos de fabricante y antiguos se conservan como evidencia y se rechazan al leer, sin elegir silenciosamente. Buscar/listar administrativamente y buscar en catálogo incluyen alias antes de limitar/paginar, manteniendo la elegibilidad pública y sin publicar el historial de alias.

## 3. Generación y estabilidad

Para Pedido, Venta, Compra y comprobantes, `GUID` significa los 32 caracteres hexadecimales de `Guid.NewGuid().ToString("N").ToUpperInvariant()`, sin guiones internos. Producto sigue la reserva transaccional descrita arriba; ningún código depende de un contador de UI.

- `CodigosInternos` conserva los generadores GUID de Pedido/Venta/Compra y formatea el número reservado de Producto. El backend es la autoridad; editar nunca llama al generador.
- `PedidoNuevo`, `VentaNueva` y `CompraNueva` conservan sus códigos en campos inicializados una vez por instancia del formulario, no durante cada render ni submit.
- `VentaPresentacion` conserva los prefijos y generadores directos existentes. `VentaDirectaForm` inicializa una sola vez tanto el código de pedido como el de venta.
- Si falla la creación del pedido directo se reintenta con el mismo código. Si el pedido ya quedó creado y falla la venta, se reutiliza ese pedido.
- Cambiar de modo en la misma página conserva el componente de Venta Directa. El cambio queda deshabilitado durante carga/registro para no perder el estado parcial.
- Recargar la página, cerrar el navegador o perder el circuito no constituye un reintento de la misma instancia. No se implementó recuperación persistente ni idempotencia distribuida.
- Los inputs de Pedido, Venta y Compra continúan enviando el código al servicio. ProductoInput ya no lo recibe: ProductoService lo genera. Las validaciones de unicidad del backend y los índices únicos se conservan.

Solo los códigos de Producto se convierten mediante la migración aprobada, conservando sus alias y referencias históricas. Los demás códigos existentes no se renumeran. Se muestran cuando aportan trazabilidad, sin exigir que la usuaria los invente.

## 4. Unidades y comprobantes: estrategia conservada

CompraService crea las unidades junto a sus detalles en la transacción existente. Para una compra `COM-` más GUID, la primera unidad tiene el sufijo `-01-001`: el ordinal de detalle y el ordinal de unidad hacen distinguibles productos y cantidades dentro de esa compra. La combinación con el código único de compra y el índice único de unidad preserva la unicidad; no se regenera al reservar, recibir, vender o cancelar.

La longitud habitual de una unidad generada con el formato actual es 43 caracteres. No se encontró una colisión conocida en el flujo V1 auditado y no se refactorizó el algoritmo. No existe input manual de código de unidad.

El archivo del comprobante se nombra al prepararlo, separado de `NumeroDocumento`. La ruta persistida es relativa: `comprobantes/CMP-...<extensión>`. Se mantienen preparación temporal, confirmación y compensación de Fase 5.8; un archivo rechazado puede requerir una nueva preparación, sin alterar el código de Compra del formulario.

## 5. CanalVenta y TipoPedido son independientes

`TipoPedido` describe la operación: Importación, Catálogo, Apartado o Venta directa. `CanalVenta` describe cómo se originó comercialmente.

`TipoPedido.VentaDirecta` conserva su valor persistido y clasifica exclusivamente los pedidos creados por el flujo específico de Venta Directa. No es seleccionable en Nuevo pedido. La lista única `TiposPedidoManual.Permitidos` contiene Importacion, Catalogo y Apartado; alimenta el selector y valida modelo y `PedidoService.CrearManualAsync`, que rechaza VentaDirecta incluso con un input manipulado. La ampliación CF en rama utiliza `IVentaDirectaService` para confirmar pedido `PED-VD-`, venta `VEN-VD-`, unidades y cobros juntos con idempotencia persistente. Los servicios de pedidos existentes conservan su contrato para otros consumidores.

Valores persistidos de CanalVenta:

```csharp
public enum CanalVenta
{
    Presencial = 1,
    WhatsApp = 2,
    Facebook = 3,
    Web = 4,
    Otro = 5
}
```

CanalVenta pertenece únicamente a Pedido. Venta lo conoce a través de su Pedido; no se duplica la columna ni la propiedad en Venta, VentaInput o VentaDto. La migración de pedidos históricos usa Otro sin inferirlo desde TipoPedido.

Ejemplos válidos: Apartado/Facebook, Catálogo/WhatsApp. La Venta Directa crea automáticamente TipoPedido.VentaDirecta con CanalVenta.Presencial, sin selector adicional.

Web es un canal conceptual disponible, no una tienda online implementada. Facebook y WhatsApp son valores manuales, no APIs integradas.

## 6. Dashboard por canal: ya implementado

Desde Fase 5.9 el Dashboard en `/` incluye los cinco canales, incluso en cero:

- Pedidos: todos excepto Cancelado.
- Cantidad y monto de ventas: solo Registrada; monto = suma de PrecioFinal.
- Ventas recientes: canal obtenido desde el pedido.

La deuda, inventario disponible y utilidad no se sustituyen por métricas de conversión inventadas. Definiciones completas en [Fase 5.9](17_Fase59_Dashboard.md); regresiones después de compra, venta, pago y cancelación en [Fase 5.10](18_Fase510_CierreV1.md).

## 7. Límites V1 / pendientes V2

La [ampliación financiera y productos](modules/operaciones-financieras-y-productos.md), implementada en rama, añade registro atómico de Venta Directa, acceso autenticado y autorización puntual para costos, anulación completa CF y protección transaccional/concurrencia EF. Publica el código interno como referencia comercial y lo admite en el resolver local. La actualización del 29/11/2026 incorpora códigos cortos y alias históricos conforme a esta guía. El sistema general de roles, administración de usuarios, escalado distribuido, cambios/devoluciones adicionales, ecommerce e integraciones automáticas siguen fuera de alcance. La evidencia física anterior no certifica etiquetas nuevas.

## Identificadores retirados — Gestión v1.6.0 en rama

El borrado excepcional de un producto sin dependencias conserva su código interno
en un registro inmutable sin FK al maestro. Las altas y los cambios de código de
barras comprueban también este registro; no se reutilizan identificadores emitidos.
Los alias existentes conservan su FK restrictiva y bloquean borrar el maestro.
[Contrato de baja y restauración](modules/gestion-productos-v1-6.md).
