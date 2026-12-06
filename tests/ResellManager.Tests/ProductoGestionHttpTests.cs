using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;
using ResellManager.Infrastructure.Services;
using SkiaSharp;

namespace ResellManager.Tests;

[Collection("Integración web")]
public sealed class ProductoGestionHttpTests : PruebaWebAislada
{
    [Fact]
    public async Task Archivado_DetalleImagenMiniaturaYGaleriaPublicos_NoAccesiblesPorUrlDirecta()
    {
        await using var scope=factory.Services.CreateAsyncScope();
        var db=scope.ServiceProvider.GetRequiredService<ResellManagerDbContext>();
        var categoria=new Categoria{Nombre="Gestión HTTP sintética"}; db.Add(categoria); await db.SaveChangesAsync();
        using var bitmap=new SKBitmap(400,600); using var canvas=new SKCanvas(bitmap); canvas.Clear(SKColors.Blue);
        using var img=SKImage.FromBitmap(bitmap); using var data=img.Encode(SKEncodedImageFormat.Png,90); using var stream=new MemoryStream(data.ToArray());
        var servicio=scope.ServiceProvider.GetRequiredService<IProductoConImagenService>();
        var creado=await servicio.CrearAsync(new(null,"Producto HTTP",null,null,null,null,null,50,categoria.Id),stream);
        Assert.True(creado.IsSuccess,creado.ErrorMessage); var p=creado.Value!;
        var detalleCompra=new DetalleCompra{ProductoId=p.Id,Cantidad=1,CostoUnitario=20,Compra=new(){CodigoInterno="COM-HTTP-GESTION",FechaCompra=new(2026,12,5),Origen=OrigenCompra.CompraLocal,Proveedor=new(){Nombre="Sintético"}}};
        db.UnidadesInventario.Add(new(){CodigoInterno="UNI-HTTP-GESTION",ProductoId=p.Id,DetalleCompra=detalleCompra,Estado=EstadoUnidadInventario.Entregada,FechaIngreso=new(2026,12,5),Costo=20});
        await db.SaveChangesAsync();
        var foto=await db.ProductoImagenes.Where(x=>x.ProductoId==p.Id).Select(x=>x.Id).SingleAsync();
        using var client=factory.CreateClient(new WebApplicationFactoryClientOptions{AllowAutoRedirect=false,BaseAddress=new Uri("https://localhost")});
        foreach(var path in new[]{"","/imagen","/imagen?miniatura=true","/imagenes/principal","/imagenes/"+foto.ToString("N")})
            Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/catalogo/productos/"+p.Id+path)).StatusCode);
        var anonimo=scope.ServiceProvider.GetRequiredService<IProductoGestionService>();
        Assert.False((await anonimo.AlcanceAsync(p.Id)).IsSuccess);
        Assert.False((await anonimo.RevisarAsync([p.Id],AccionProducto.Archivar)).IsSuccess);
        Assert.False((await anonimo.AplicarAsync([new(p.Id,p.Version)],AccionProducto.Archivar,null,null,"anonimo")).IsSuccess);
        var gestion=new ProductoGestionService(db,new FinanzasTests.Acceso(false),TimeProvider.System,scope.ServiceProvider.GetRequiredService<IAlmacenamientoImagenesProducto>(),NullLogger<ProductoGestionService>.Instance);
        p=(await new ProductoService(db).ObtenerPorIdAsync(p.Id)).Value!;
        Assert.True((await gestion.AplicarAsync([new(p.Id,p.Version)],AccionProducto.Archivar,null,null,"archivar-http")).IsSuccess);
        foreach(var path in new[]{"","/imagen","/imagen?miniatura=true","/imagenes/principal","/imagenes/"+foto.ToString("N")})
        {
            using var response=await client.GetAsync("/api/catalogo/productos/"+p.Id+path);
            Assert.Equal(HttpStatusCode.NotFound,response.StatusCode); Assert.True(response.Headers.CacheControl!.NoStore);
        }
        Assert.True((await new ProductoService(db).ObtenerPorIdAsync(p.Id)).Value!.Archivado);
        Assert.Single(await db.UnidadesInventario.ToListAsync()); Assert.Single(await db.ProductoImagenes.ToListAsync());
    }
}
