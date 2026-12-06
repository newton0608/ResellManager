# Catálogo público de Virtuosa Store

**Ampliación implementada en rama, sin despliegue:** [Movimientos, CF y operaciones de productos](operaciones-financieras-y-productos.md) describe los contratos nuevos y los límites de validación.


**Estado: implementado como catálogo de lectura.** Comparte productos/inventario
con la administración. No hay carrito, checkout, pedidos web ni pagos online;
la consulta por WhatsApp abre un enlace externo y no registra pedidos.
La ampliación hacia una tienda está [planeada para V2.4](../19_V2_Pendientes.md#v24--canal-público--tienda-en-línea).

**V1.4 implementada y desplegada inicialmente el 12/10/2026; publicada posteriormente en la release global `v1.4.0`, con [producción verificada el 17/10/2026](../deployment/produccion-v1-4-0-20261017.md):** [Galería (máximo 8 fotos), zoom,
subcategorías de dos niveles, filtro por marca, reconexión discreta pública,
indicador verde y consulta por WhatsApp](catalogo-v1-4.md). Su base histórica es
`v1.3.0`; V2.1 es una evolución independiente.

**Ajustes UX implementados:** [portada con carruseles por categoría raíz,
paginación real, navegación raíz→subcategorías, progreso de fotos y aviso mínimo
de reconexión](catalogo-v1-4-ajustes-ux.md). La portada carga tres raíces por
bloque y hasta diez productos por carrusel; raíz, hija, búsqueda y marca consumen
páginas de dieciséis, con opciones públicas independientes. El endpoint de array
anterior mantiene compatibilidad. QA físico pendiente; elegibilidad y lectura
anónima sin cambios.

**Ampliación implementada en rama, pendiente de validación operativa:** [Productos, Catálogo, Etiquetas y Costos](requisitos-productos-catalogo-etiquetas-costos.md) incluye variantes individuales en resultados, opciones agotadas en detalle, enlaces directos a fichas agotadas y «Consultar precio» por WhatsApp. La corrección del 02/12/2026 implementa el [selector compacto con miniaturas propias y atributos diferenciadores](operaciones-financieras-y-productos.md#lecturas-públicas); QA responsive de esta corrección pendiente por límites de sockets del aislamiento.

## Contratos y límites

- Las tarjetas públicas solo muestran «Imagen no disponible» si el producto no tiene
  fotografía o si la carga de la imagen falla. Cuando existe una imagen válida,
  el placeholder no se renderiza detrás: las transparencias conservan el fondo
  neutro de la tarjeta, sin texto superpuesto.
- [Backend público](../25_CatalogoPublicoBackend.md) es la referencia de campos,
  disponibilidad comercial, lecturas HTTP y protección de imágenes.
- [Primera UI](../26_CatalogoPublicoUI.md) conserva arquitectura/validación histórica;
  [Virtuosa Store](../27_VirtuosaStore.md) describe la identidad visual vigente.
- Publicar exige una misma unidad Disponible, sin reserva y sin venta Registrada.
  La UI consume esa decisión del backend; no calcula stock ni crea reservas.
- Este catálogo público **no** es `TipoPedido.Catalogo`/`OrigenCompra.Catalogo`,
  que gestiona artículos bajo pedido sin inventario físico.
- [Dominios](../deployment/domains.md) distingue `virtuosagt.com` (público),
  `app.resellmanager.tech` (administración) y `preview.newtonlab.dev` (pruebas).
  En producción, `/` y `/producto/{id}` son las URLs públicas operativas mediante
  redirects/rewrites de Caddy. El código Blazor sigue declarando `/catalogo` y
  `/catalogo/{id}`; preview conserva esas rutas. No confundir routing externo
  con un `@page /producto/{id}` inexistente.

## Dónde trabajar y validar

- [ICatalogoPublicoService](../../src/ResellManager.Application/Interfaces/ICatalogoPublicoService.cs),
  [CatalogoPublicoService](../../src/ResellManager.Infrastructure/Services/CatalogoPublicoService.cs)
  y [endpoints](../../src/ResellManager.Web/Endpoints/CatalogoPublicoEndpoints.cs).
- [Componentes públicos](../../src/ResellManager.Web/Components/Catalogo/),
  [cliente de lectura](../../src/ResellManager.Web/Catalogo/CatalogoPublicoClient.cs)
  y [JS del catálogo](../../src/ResellManager.Web/wwwroot/catalogo-publico.js).
- Pruebas: `CatalogoPublicoTests`, `CatalogoPublicoEndpointsTests`,
  `CatalogoPaginacionTests`, `CatalogoIncrementalUiTests`,
  `CatalogoUiTests` y `VirtuosaStoreUiTests`, en
  [ResellManager.Tests](../../tests/ResellManager.Tests/).

Conserva URLs relativas al origen para poder probar el catálogo en preview.
Cambiar un enlace público no autoriza tocar proxy/DNS ni exponer datos privados.

Configuración del contacto, migración y validación de V1.4 se mantienen en
[su contrato](catalogo-v1-4.md#implementación-y-configuración-v14).

## Productos archivados — v1.6.0 en rama

El archivo excluye productos de listados, variantes, fichas e imágenes públicas,
incluso por URL directa. No elimina evidencia de inventario ni historial. Las
lecturas siguientes usan el precio/portada vigentes y las respuestas JSON siguen
con `no-store`. [Contrato y aceptación pendiente](gestion-productos-v1-6.md).

## Calzado estructurado v1.6.0 en rama

La ficha pública añade `esCalzado`, `tipoTalla`, `tallaHombre` y `tallaMujer`
como datos comerciales explícitos. `talla` conserva la presentación convencional
o compacta M6/W8. Búsquedas por cualquiera de ambas tallas conservan los mismos
criterios de disponibilidad y archivo. No publica referencias de archivos,
versiones administrativas, costos ni cantidades de stock. [Contrato](gestion-productos-v1-6.md).
