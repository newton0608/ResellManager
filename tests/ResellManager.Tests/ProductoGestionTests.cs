using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Services;
using ResellManager.Infrastructure.Storage;
using SkiaSharp;

namespace ResellManager.Tests;

public sealed class ProductoGestionTests
{
    private sealed class Archivos : IDisposable
    {
        public string Ruta { get; } = Path.Combine(Path.GetTempPath(), "gestion-productos-" + Guid.NewGuid().ToString("N"));
        public AlmacenamientoImagenesProductoLocal Storage => new(Options.Create(new AlmacenamientoImagenesProductoOptions { DirectorioBase = Ruta }), NullLogger<AlmacenamientoImagenesProductoLocal>.Instance);
        public void Dispose() { if (Directory.Exists(Ruta)) Directory.Delete(Ruta, true); }
    }
    private static ProductoGestionService Gestion(TestDatabase t, IAlmacenamientoImagenesProducto storage) =>
        new(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System, storage, NullLogger<ProductoGestionService>.Instance);
    private static async Task<ProductoSeleccion[]> Seleccion(ProductoGestionService s, AccionProducto a, params int[] ids) =>
        (await s.RevisarAsync(ids, a)).Value!.Select(x => new ProductoSeleccion(x.Producto.Id, x.Producto.Version)).ToArray();
    private static MemoryStream Foto()
    {
        using var bitmap = new SKBitmap(400, 600); using var canvas = new SKCanvas(bitmap); canvas.Clear(SKColors.Crimson);
        using var image = SKImage.FromBitmap(bitmap); using var data = image.Encode(SKEncodedImageFormat.Png, 90); return new(data.ToArray());
    }

    [Fact]
    public async Task Precio_Individual_Grupo_Subconjunto_YNoRelacionados_SoloAlcanceExplicito()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        t.Producto.Color = "Azul"; var b = await t.CrearProductoAsync("PRO-B", 20); b.Color = "Rojo";
        var c = await t.CrearProductoAsync("PRO-C", 30); c.Color = "Verde";
        var fuera = await t.CrearProductoAsync("PRO-FUERA", 40); await t.Db.SaveChangesAsync();
        var ops = new ProductoOperacionesService(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        var g = await ops.VincularAsync(t.Producto.Id, null, "Colores", new Dictionary<string, string>());
        Assert.True(g.IsSuccess, g.ErrorMessage);
        Assert.True((await ops.VincularAsync(b.Id, g.Value!.Id, "", new Dictionary<string, string>())).IsSuccess);
        Assert.True((await ops.VincularAsync(c.Id, g.Value.Id, "", new Dictionary<string, string>())).IsSuccess);
        var pedido = await t.CrearPedidoAsync(TipoPedido.Catalogo, "PED-PRECIO");
        var original = pedido.Detalles.Single().PrecioUnitario;
        Assert.Equal(3, (await s.AlcanceAsync(t.Producto.Id)).Value!.Count);
        var a = await Seleccion(s, AccionProducto.Precio, t.Producto.Id);
        Assert.True((await s.AplicarAsync(a, AccionProducto.Precio, 0, null, "individual")).IsSuccess);
        Assert.Equal(20, (await t.Db.Productos.AsNoTracking().SingleAsync(x => x.Id == b.Id)).PrecioSugerido);
        var subset = await Seleccion(s, AccionProducto.Precio, b.Id, c.Id);
        Assert.True((await s.AplicarAsync(subset, AccionProducto.Precio, 75.50m, null, "subconjunto")).IsSuccess);
        var grupo = await Seleccion(s, AccionProducto.Precio, t.Producto.Id, b.Id, c.Id);
        Assert.True((await s.AplicarAsync(grupo, AccionProducto.Precio, 80, null, "grupo")).IsSuccess);
        var arbitrario = await Seleccion(s, AccionProducto.Precio, b.Id, fuera.Id);
        Assert.True((await s.AplicarAsync(arbitrario, AccionProducto.Precio, 90, null, "masivo")).IsSuccess);
        Assert.Equal(80, await t.Db.Productos.Where(x => x.Id == c.Id).Select(x => x.PrecioSugerido).SingleAsync());
        Assert.Equal(original, await t.Db.DetallesPedido.Where(x => x.PedidoId == pedido.Id).Select(x => x.PrecioUnitario).SingleAsync());
        Assert.Equal(8, await t.Db.CambiosPrecioProducto.CountAsync());
        Assert.All(await t.Db.CambiosPrecioProducto.ToListAsync(), x => { Assert.NotEmpty(x.UsuarioId); Assert.NotEqual(default, x.RegistradoUtc); });
        Assert.Equal(3, await t.Db.VinculosVariantes.CountAsync());
    }

    [Fact]
    public async Task Precio_Concurrencia_Atomicidad_Idempotencia_Validacion()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        var b = await t.CrearProductoAsync("PRO-B", 20);
        var lote = await Seleccion(s, AccionProducto.Precio, t.Producto.Id, b.Id);
        Assert.True((await s.AplicarAsync([lote[1]], AccionProducto.Precio, 25, null, "otra-sesion")).IsSuccess);
        Assert.False((await s.AplicarAsync(lote, AccionProducto.Precio, 70, null, "obsoleto")).IsSuccess);
        Assert.Equal(120, await t.Db.Productos.Where(x => x.Id == t.Producto.Id).Select(x => x.PrecioSugerido).SingleAsync());
        lote = await Seleccion(s, AccionProducto.Precio, t.Producto.Id, b.Id);
        Assert.False((await s.AplicarAsync(lote, AccionProducto.Precio, -1, null, "negativo")).IsSuccess);
        Assert.False((await s.AplicarAsync(lote, AccionProducto.Precio, 1.001m, null, "decimales")).IsSuccess);
        Assert.False((await s.AplicarAsync([lote[0], lote[0]], AccionProducto.Precio, 1, null, "duplicado")).IsSuccess);
        Assert.True((await s.AplicarAsync(lote, AccionProducto.Precio, 50, null, "confirmado")).IsSuccess);
        Assert.True((await s.AplicarAsync(lote, AccionProducto.Precio, 50, null, "confirmado")).IsSuccess);
        Assert.False((await s.AplicarAsync(lote, AccionProducto.Precio, 60, null, "confirmado")).IsSuccess);
        Assert.Equal(3, await t.Db.CambiosPrecioProducto.CountAsync());
    }

    [Theory]
    [InlineData(EstadoUnidadInventario.Comprada, false)]
    [InlineData(EstadoUnidadInventario.EnTransito, false)]
    [InlineData(EstadoUnidadInventario.Disponible, false)]
    [InlineData(EstadoUnidadInventario.Vendida, false)]
    [InlineData(EstadoUnidadInventario.DevueltaEnRevision, false)]
    [InlineData(EstadoUnidadInventario.NoApta, false)]
    [InlineData(EstadoUnidadInventario.Perdida, true)]
    [InlineData(EstadoUnidadInventario.Entregada, true)]
    public async Task EstadoFisico_BloqueaArchivoYSiempreConservaUnidad(EstadoUnidadInventario estado, bool permitido)
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        var unidad = await t.CrearUnidadDisponibleAsync("COM-ESTADO"); unidad.Estado = estado; await t.Db.SaveChangesAsync();
        var revision = await s.RevisarAsync([t.Producto.Id], AccionProducto.Archivar);
        Assert.Equal(permitido, revision.Value!.Single().Elegible);
        Assert.False((await s.RevisarAsync([t.Producto.Id], AccionProducto.Eliminar)).Value!.Single().Elegible);
        var resultado = await s.AplicarAsync(await Seleccion(s, AccionProducto.Archivar, t.Producto.Id), AccionProducto.Archivar, null, null, "estado");
        Assert.Equal(permitido, resultado.IsSuccess); Assert.Single(await t.Db.UnidadesInventario.ToListAsync());
        Assert.Equal(estado, await t.Db.UnidadesInventario.Select(x => x.Estado).SingleAsync());
    }

    [Fact]
    public async Task PedidosReservasYDependencias_PrevisionYRevalidacion_NoArchivaLoteParcial()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        var b = await t.CrearProductoAsync("PRO-B", 20);
        var preview = await Seleccion(s, AccionProducto.Archivar, t.Producto.Id, b.Id);
        var pedido = await t.CrearPedidoAsync(TipoPedido.Catalogo, "PED-PENDIENTE");
        Assert.False((await s.AplicarAsync(preview, AccionProducto.Archivar, null, null, "archivo-bloqueado")).IsSuccess);
        Assert.DoesNotContain(await t.Db.Productos.AsNoTracking().ToListAsync(), x => x.Archivado);
        Assert.Contains("pedidos", (await s.RevisarAsync([t.Producto.Id], AccionProducto.Archivar)).Value!.Single().Motivo);
        pedido = await t.Db.Pedidos.Include(x => x.Detalles).SingleAsync(); pedido.Estado = EstadoPedido.Cancelado; await t.Db.SaveChangesAsync();
        Assert.True((await s.RevisarAsync([t.Producto.Id], AccionProducto.Archivar)).Value!.Single().Elegible);
        Assert.Contains("DetallesPedido", (await s.RevisarAsync([t.Producto.Id], AccionProducto.Eliminar)).Value!.Single().Motivo);
        var unidad = await t.CrearUnidadDisponibleAsync("COM-RESERVA"); unidad.DetallePedidoReservaId = pedido.Detalles.Single().Id; await t.Db.SaveChangesAsync();
        Assert.Contains("reservas", (await s.RevisarAsync([t.Producto.Id], AccionProducto.Archivar)).Value!.Single().Motivo);
    }

    [Fact]
    public async Task Archivo_Restauracion_CatalogoBusqueda_AltaPorServicio_Bloqueadas_HistorialVisible()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        var unidad = await t.CrearUnidadDisponibleAsync("COM-HIST"); unidad.Estado = EstadoUnidadInventario.Entregada; await t.Db.SaveChangesAsync();
        var publico = new CatalogoPublicoService(t.Db, files.Storage);
        Assert.True((await publico.ObtenerPorIdAsync(t.Producto.Id)).IsSuccess);
        Assert.True((await s.AplicarAsync(await Seleccion(s, AccionProducto.Archivar, t.Producto.Id), AccionProducto.Archivar, null, null, "archivar")).IsSuccess);
        var productos = new ProductoService(t.Db);
        Assert.Empty(await productos.ListarAsync()); Assert.Empty(await productos.BuscarAsync(""));
        Assert.Null(await productos.ObtenerPorCodigoBarrasAsync(t.Producto.CodigoInterno));
        Assert.Empty((await productos.ListarPaginaAsync()).Items);
        Assert.Single((await productos.ListarFiltradosAsync(new(Archivados: true))).Items);
        Assert.True((await productos.ObtenerPorIdAsync(t.Producto.Id)).Value!.Archivado);
        Assert.False((await publico.ObtenerPorIdAsync(t.Producto.Id)).IsSuccess);
        Assert.Empty(await publico.ListarAsync()); Assert.Empty((await publico.ListarPaginaAsync()).Items);
        Assert.False((await new CompraService(t.Db).RegistrarAsync(t.Compra(OrigenCompra.CompraLocal, "COM-ARCHIVADO"))).IsSuccess);
        Assert.False((await new PedidoService(t.Db).CrearManualAsync(new("PED-ARCHIVADO",new(2026,12,5),TipoPedido.Catalogo,CanalVenta.Otro,t.Cliente.Id,null,[new(t.Producto.Id,1,50,null)]))).IsSuccess);
        Assert.False((await new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System).PrepararAsync([new(t.Producto.Id,1)],new(),"etiquetas-archivado")).IsSuccess);
        Assert.Single((await new CompraService(t.Db).ListarAsync()).Single().Detalles);
        Assert.True((await s.AplicarAsync(await Seleccion(s, AccionProducto.Restaurar, t.Producto.Id), AccionProducto.Restaurar, null, null, "restaurar")).IsSuccess);
        Assert.Single(await productos.ListarAsync()); Assert.True((await publico.ObtenerPorIdAsync(t.Producto.Id)).IsSuccess);
        Assert.Equal(EstadoUnidadInventario.Entregada, await t.Db.UnidadesInventario.Select(x => x.Estado).SingleAsync());
    }

    [Fact]
    public async Task Eliminacion_SoloErrores_ConservaCodigos_GrupoVacio_ImagenCompartida_NoCascadaHistorica()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        t.Producto.Color = "Azul"; await t.Db.SaveChangesAsync();
        var ops = new ProductoOperacionesService(t.Db, new FinanzasTests.Acceso(false), TimeProvider.System);
        Assert.True((await ops.VincularAsync(t.Producto.Id, null, "Vacío al borrar", new Dictionary<string,string>())).IsSuccess);
        var codigo = t.Producto.CodigoInterno;
        var selected = await Seleccion(s, AccionProducto.Eliminar, t.Producto.Id);
        Assert.True((await s.AplicarAsync(selected, AccionProducto.Eliminar, null, null, "eliminar-error")).IsSuccess);
        Assert.True((await s.AplicarAsync(selected, AccionProducto.Eliminar, null, null, "eliminar-error")).IsSuccess);
        Assert.Empty(await t.Db.Productos.ToListAsync()); Assert.Empty(await t.Db.VinculosVariantes.ToListAsync()); Assert.Empty(await t.Db.GruposVariantes.ToListAsync());
        Assert.Equal(codigo, (await t.Db.CodigosProductosRetirados.SingleAsync()).Codigo);
        var creado = await new ProductoService(t.Db).CrearAsync(new(null,"Reemplazo",null,null,null,null,null,0,t.Categoria.Id));
        Assert.True(creado.IsSuccess,creado.ErrorMessage); Assert.NotEqual(codigo, creado.Value!.CodigoInterno); Assert.True(creado.Value.Id > t.Producto.Id);
        Assert.False((await new ProductoService(t.Db).CrearAsync(new(codigo,"Colisión",null,null,null,null,null,0,t.Categoria.Id))).IsSuccess);
    }

    [Fact]
    public async Task Imagen_Lote_ConservaSecundarias_ArchivoCompartido_YMiniaturasIndividuales()
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos(); var s = Gestion(t, files.Storage);
        var b = await t.CrearProductoAsync("PRO-B", 20); var fuera = await t.CrearProductoAsync("PRO-FUERA", 30);
        using var foto = Foto(); var temp = await files.Storage.PrepararGaleriaAsync(foto); var old = await files.Storage.ConfirmarAsync(temp.Value!, t.Producto.Id);
        foreach (var p in new[] { t.Producto, b, fuera }) { p.ImagenPrincipalRuta = old.Value!.RutaRelativa; t.Db.ProductoImagenes.Add(new() { ProductoId = p.Id, RutaRelativa = old.Value.RutaRelativa, Orden = 0 }); }
        var secundaria = new ProductoImagen { ProductoId = b.Id, RutaRelativa = "productos/2/secundaria.webp", Orden = 1 }; t.Db.ProductoImagenes.Add(secundaria); await t.Db.SaveChangesAsync();
        var selected = await Seleccion(s, AccionProducto.ImagenPrincipal, t.Producto.Id, b.Id);
        using var nueva = Foto(); var resultado = await s.AplicarAsync(selected, AccionProducto.ImagenPrincipal, null, nueva, "imagen-compartida");
        Assert.True(resultado.IsSuccess, resultado.ErrorMessage);
        var fotos = await t.Db.ProductoImagenes.AsNoTracking().ToListAsync(); Assert.Equal(4, fotos.Count);
        Assert.Contains(fotos, x => x.Id == secundaria.Id && x.RutaRelativa == secundaria.RutaRelativa);
        var actuales = await t.Db.Productos.AsNoTracking().ToDictionaryAsync(x => x.Id);
        Assert.Equal(old.Value!.RutaRelativa, actuales[fuera.Id].ImagenPrincipalRuta);
        Assert.NotEqual(actuales[t.Producto.Id].ImagenPrincipalRuta, actuales[b.Id].ImagenPrincipalRuta);
        var anterior = await files.Storage.AbrirLecturaAsync(old.Value.RutaRelativa); Assert.True(anterior.IsSuccess); await anterior.Value!.Contenido.DisposeAsync();
        foreach (var id in new[] { t.Producto.Id, b.Id })
        {
            var thumb = await files.Storage.AbrirMiniaturaAsync(actuales[id].ImagenPrincipalRuta!);
            Assert.True(thumb.IsSuccess); Assert.True(thumb.Value!.EsMiniatura); await thumb.Value.Contenido.DisposeAsync();
        }
        // Al borrar la última referencia compartida puede limpiarse, sin tocar las portadas nuevas.
        Assert.True((await s.AplicarAsync(await Seleccion(s, AccionProducto.Eliminar, fuera.Id), AccionProducto.Eliminar, null, null, "borrar-ultima-ref")).IsSuccess);
        Assert.False((await files.Storage.AbrirLecturaAsync(old.Value.RutaRelativa)).IsSuccess);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Imagen_FalloArchivoOFalloPersistencia_CompensaTodoLote(bool falloArchivo)
    {
        await using var t = await TestDatabase.CreateAsync(); using var files = new Archivos();
        var b = await t.CrearProductoAsync("PRO-B", 20);
        IAlmacenamientoImagenesProducto storage = falloArchivo ? new FalloSegundaConfirmacion(files.Storage) : files.Storage;
        var s = Gestion(t, storage);
        if (!falloArchivo) await t.Db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FalloSintetico BEFORE UPDATE ON Productos WHEN NEW.CodigoInterno='PRO-B' BEGIN SELECT RAISE(ABORT, 'fallo prueba'); END;");
        using var foto = Foto(); var r = await s.AplicarAsync(await Seleccion(s, AccionProducto.ImagenPrincipal, t.Producto.Id,b.Id), AccionProducto.ImagenPrincipal, null, foto, "fallo-imagen");
        Assert.False(r.IsSuccess); Assert.All(await t.Db.Productos.AsNoTracking().ToListAsync(), p => Assert.Null(p.ImagenPrincipalRuta));
        Assert.Empty(await t.Db.ProductoImagenes.ToListAsync()); Assert.Empty(await t.Db.ComandosFinancieros.ToListAsync());
        Assert.Empty(Directory.GetFiles(files.Ruta,"*",SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Archivo_ConservaGrupo_PeroOcultaVariantesPublicas_YBloqueaRestauracionAmbigua()
    {
        await using var t=await TestDatabase.CreateAsync(); using var files=new Archivos(); var s=Gestion(t,files.Storage);
        t.Producto.Color="Azul"; t.Producto.CodigoBarras="740-prueba";
        var b=await t.CrearProductoAsync("PRO-ROJO",30); b.Color="Rojo"; await t.Db.SaveChangesAsync();
        var unidad=await t.CrearUnidadDisponibleAsync("COM-AZUL"); unidad.Estado=EstadoUnidadInventario.Entregada; await t.Db.SaveChangesAsync();
        await t.CrearUnidadDisponibleAsync("COM-ROJO",b);
        var ops=new ProductoOperacionesService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System);
        var grupo=await ops.VincularAsync(t.Producto.Id,null,"Prueba",new Dictionary<string,string>());
        Assert.True((await ops.VincularAsync(b.Id,grupo.Value!.Id,"",new Dictionary<string,string>())).IsSuccess);
        Assert.True((await s.AplicarAsync(await Seleccion(s,AccionProducto.Archivar,t.Producto.Id),AccionProducto.Archivar,null,null,"archivo-variante")).IsSuccess);
        Assert.False((await ops.DesvincularAsync(t.Producto.Id)).IsSuccess);
        Assert.False((await ops.VincularAsync(t.Producto.Id,grupo.Value.Id,"",new Dictionary<string,string>())).IsSuccess);
        Assert.Equal(2,await t.Db.VinculosVariantes.CountAsync());
        Assert.Equal(b.Id,Assert.Single((await ops.GruposAsync()).Value!.Single().Variantes).ProductoId);
        var publico=new CatalogoPublicoService(t.Db,files.Storage);
        Assert.Equal(b.Id,Assert.Single((await publico.ObtenerPorIdAsync(b.Id)).Value!.Variantes!).ProductoId);
        Assert.False((await publico.AbrirImagenPrincipalAsync(t.Producto.Id)).IsSuccess);
        Assert.False((await publico.AbrirMiniaturaAsync(t.Producto.Id)).IsSuccess);
        b=await t.Db.Productos.SingleAsync(x=>x.Id==b.Id); b.CodigoBarras="740-prueba"; await t.Db.SaveChangesAsync();
        var revision=(await s.RevisarAsync([t.Producto.Id],AccionProducto.Restaurar)).Value!.Single();
        Assert.False(revision.Elegible); Assert.Contains("colisión",revision.Motivo);
        Assert.False((await s.AplicarAsync([new(t.Producto.Id,revision.Producto.Version)],AccionProducto.Restaurar,null,null,"colision-restaurar")).IsSuccess);
        b=await t.Db.Productos.SingleAsync(x=>x.Id==b.Id); b.CodigoBarras=null; await t.Db.SaveChangesAsync();
        Assert.True((await s.AplicarAsync(await Seleccion(s,AccionProducto.Restaurar,t.Producto.Id),AccionProducto.Restaurar,null,null,"restaurar-variante")).IsSuccess);
        Assert.Equal(2,(await publico.ObtenerPorIdAsync(b.Id)).Value!.Variantes!.Count);
    }

    [Fact]
    public async Task Dependencias_AliasAuditoriaYJsonDeEtiquetas_BloqueanEliminarSinBorrarHistorial()
    {
        await using var t=await TestDatabase.CreateAsync(); using var files=new Archivos(); var s=Gestion(t,files.Storage);
        var b=await t.CrearProductoAsync("PRO-B",20); var c=await t.CrearProductoAsync("PRO-C",30);
        t.Db.CodigosAnterioresProducto.Add(new(){CodigoAnterior="PRO-ANTERIOR",CodigoNuevo=t.Producto.CodigoInterno,ProductoId=t.Producto.Id,Migracion="sintética",RegistradoUtc=DateTime.UtcNow});
        t.Db.CambiosPrecioProducto.Add(new(){Id=Guid.NewGuid(),ProductoId=b.Id,Anterior=10,Nuevo=20,UsuarioId="prueba",RegistradoUtc=DateTime.UtcNow});
        t.Db.LotesEtiquetas.Add(new(){Id=Guid.NewGuid(),UsuarioId="prueba",CreadoUtc=DateTime.UtcNow,
            ContenidoJson=System.Text.Json.JsonSerializer.Serialize(new{Filas=new[]{new{ProductoId=c.Id}}},new System.Text.Json.JsonSerializerOptions{WriteIndented=true})});
        await t.Db.SaveChangesAsync();
        var revision=(await s.RevisarAsync([t.Producto.Id,b.Id,c.Id],AccionProducto.Eliminar)).Value!;
        Assert.All(revision,x=>Assert.False(x.Elegible));
        Assert.Contains("CodigosAnterioresProducto",revision[0].Motivo); Assert.Contains("Cambio",revision[1].Motivo); Assert.Contains("etiquetas",revision[2].Motivo);
        Assert.False((await s.AplicarAsync(revision.Select(x=>new ProductoSeleccion(x.Producto.Id,x.Producto.Version)).ToArray(),AccionProducto.Eliminar,null,null,"no-borrar-dependencias")).IsSuccess);
        Assert.Equal(3,await t.Db.Productos.CountAsync()); Assert.Single(await t.Db.CodigosAnterioresProducto.ToListAsync()); Assert.Single(await t.Db.CambiosPrecioProducto.ToListAsync());
    }

    [Fact]
    public async Task EdicionGeneral_AuditaPrecioYVersion_RechazaFormularioObsoletoYArchivado()
    {
        await using var t=await TestDatabase.CreateAsync(); using var files=new Archivos(); var s=Gestion(t,files.Storage);
        var service=new ProductoService(t.Db,new FinanzasTests.Acceso(false));
        var p=(await service.ObtenerPorIdAsync(t.Producto.Id)).Value!;
        var input=new ProductoInput(p.CodigoBarras,p.Nombre,p.Descripcion,p.Marca,p.Modelo,p.Color,p.Talla,75,p.CategoriaId){VersionEsperada=p.Version};
        Assert.True((await service.EditarAsync(p.Id,input)).IsSuccess);
        Assert.Single(await t.Db.CambiosPrecioProducto.ToListAsync());
        Assert.False((await service.EditarAsync(p.Id,input with{PrecioSugerido=80})).IsSuccess);
        Assert.True((await s.AplicarAsync(await Seleccion(s,AccionProducto.Archivar,p.Id),AccionProducto.Archivar,null,null,"archivo-edicion")).IsSuccess);
        Assert.False((await service.EditarAsync(p.Id,input with{VersionEsperada=null})).IsSuccess);
        Assert.Equal(75,await t.Db.Productos.Select(x=>x.PrecioSugerido).SingleAsync());
    }

    [Fact]
    public async Task LlamadasDirectas_InventarioArchivado_NoPermitenNuevaRecepcionOTransicion()
    {
        await using var t=await TestDatabase.CreateAsync();
        var u=await t.CrearUnidadDisponibleAsync("COM-ARCHIVADO-DIRECTO");
        // Fixture defensiva: maestro ya archivado que conserva datos logísticos anteriores.
        u.Estado=EstadoUnidadInventario.Comprada; t.Producto.Archivado=true; await t.Db.SaveChangesAsync();
        var inventario=new InventarioService(t.Db);
        var recepcion=await inventario.RegistrarRecepcionAsync(new(new(2026,12,5),[u.Id]));
        Assert.False(recepcion.IsSuccess); Assert.Contains("archivados",recepcion.ErrorMessage);
        Assert.False((await inventario.CambiarEstadoAsync(u.Id,EstadoUnidadInventario.EnTransito)).IsSuccess);
        Assert.Empty(await new RecepcionCompraService(t.Db).PendientesAsync());
        Assert.Equal(EstadoUnidadInventario.Comprada,await t.Db.UnidadesInventario.Select(x=>x.Estado).SingleAsync());
    }

    private sealed class FalloSegundaConfirmacion(IAlmacenamientoImagenesProducto inner) : IAlmacenamientoImagenesProducto
    {
        private int cuenta;
        public Task<ResellManager.Application.Common.ServiceResult<ImagenProductoPreparada>> PrepararAsync(Stream s,CancellationToken ct=default) => inner.PrepararGaleriaAsync(s,ct);
        public Task<ResellManager.Application.Common.ServiceResult<ImagenProductoGuardada>> ConfirmarAsync(ImagenProductoPreparada p,int id,CancellationToken ct=default) => ++cuenta==2 ? Task.FromResult(ResellManager.Application.Common.ServiceResult<ImagenProductoGuardada>.Failure("Fallo sintético")) : inner.ConfirmarAsync(p,id,ct);
        public Task<ResellManager.Application.Common.ServiceResult> EliminarTemporalAsync(string id,CancellationToken ct=default)=>inner.EliminarTemporalAsync(id,ct);
        public Task<ResellManager.Application.Common.ServiceResult> EliminarAsync(string r,CancellationToken ct=default)=>inner.EliminarAsync(r,ct);
        public Task<ResellManager.Application.Common.ServiceResult<ImagenProductoLectura>> AbrirLecturaAsync(string r,CancellationToken ct=default)=>inner.AbrirLecturaAsync(r,ct);
        public Task<ResellManager.Application.Common.ServiceResult<ImagenProductoLectura>> AbrirMiniaturaAsync(string r,CancellationToken ct=default)=>inner.AbrirMiniaturaAsync(r,ct);
        public Task<ResellManager.Application.Common.ServiceResult<bool>> GenerarMiniaturaAsync(string r,CancellationToken ct=default)=>inner.GenerarMiniaturaAsync(r,ct);
    }
}
