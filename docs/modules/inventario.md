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
