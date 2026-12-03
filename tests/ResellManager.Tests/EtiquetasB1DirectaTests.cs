using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Services;
using SkiaSharp;

namespace ResellManager.Tests;

public sealed class EtiquetasB1DirectaTests
{
    [Theory]
    [InlineData("PRO-000001")]
    [InlineData("PRO-2147483647")]
    public async Task Raster_PreservaBarrasDiseno_CopiasYDimensiones_SinImprimir(string codigo)
    {
        await using var t=await TestDatabase.CreateAsync(codigo);t.Producto.Nombre="Camisa azul";t.Producto.Color="Azul";t.Producto.PrecioSugerido=150;await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System);
        var lote=(await s.PrepararAsync([new(t.Producto.Id,3)],new(),"b1-raster")).Value!;
        var r=await s.PrepararB1Async(lote.Id);Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal((384,240,203,3),(r.Value!.Ancho,r.Value.Alto,r.Value.Dpi,r.Value.Total));
        var imagen=Assert.Single(r.Value.Filas);Assert.Equal(3,imagen.Copias);
        using var png=SKBitmap.Decode(Convert.FromBase64String(imagen.PngBase64));
        Assert.Equal((384,240),(png.Width,png.Height));
        Assert.Contains(png.Pixels,c=>c==SKColors.Black);Assert.All(png.Pixels,c=>Assert.True(c==SKColors.White||c==SKColors.Black));
        // Comparación contra el diseño existente: el código no se estrecha ni se desplaza por copias.
        var svg=(await s.VistaPreviaAsync(lote.Id,t.Producto.Id)).Value!;
        var xml=System.Xml.Linq.XDocument.Parse(System.Text.Encoding.UTF8.GetString(svg.Contenido));System.Xml.Linq.XNamespace ns="http://www.w3.org/2000/svg";
        var barras=xml.Descendants(ns+"g").Single(g=>g.Attribute("aria-label")!.Value=="Código de barras Code 128").Elements(ns+"rect").ToArray();
        float f(System.Xml.Linq.XElement e,string atributo)=>float.Parse(e.Attribute(atributo)!.Value,System.Globalization.CultureInfo.InvariantCulture)*203/72;
        var y=(int)Math.Ceiling(f(barras[0],"y"))+2;
        foreach(var barra in barras)
        {
            var inicio=(int)Math.Round(f(barra,"x"))-8;var ancho=(int)Math.Round(f(barra,"width"));
            Assert.All(Enumerable.Range(inicio,ancho),x=>Assert.Equal(SKColors.Black,png.GetPixel(x,y)));
        }
        Assert.Null((await s.ObtenerAsync(lote.Id)).Value!.ImpresoUtc);Assert.False(r.Value.IntentoRegistrado);
        Assert.True((await s.ExportarAsync(lote.Id,"xlsx")).IsSuccess);
    }

    [Fact]
    public async Task Desplazamientos_TrasladanPuntosSinComprimir_YBloqueanRecorte()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"offset")).Value!;
        var a=(await s.PrepararB1Async(l.Id)).Value!;var b=await s.PrepararB1Async(l.Id,0.5m,0.5m);Assert.True(b.IsSuccess,b.ErrorMessage);
        using var p=SKBitmap.Decode(Convert.FromBase64String(a.Filas[0].PngBase64));using var q=SKBitmap.Decode(Convert.FromBase64String(b.Value!.Filas[0].PngBase64));
        for(var y=0;y<236;y++)for(var x=0;x<380;x++)if(p.GetPixel(x,y)==SKColors.Black)Assert.Equal(SKColors.Black,q.GetPixel(x+4,y+4));
        Assert.False((await s.PrepararB1Async(l.Id,5,5)).IsSuccess);
        Assert.False((await s.PrepararB1Async(l.Id,6,0)).IsSuccess);
        Assert.False((await s.ReclamarImpresionB1Async(l.Id,new(3,5,5))).IsSuccess);
        Assert.False((await s.PrepararB1Async(l.Id)).Value!.IntentoRegistrado);
    }

    [Fact]
    public async Task Intento_DuraderoPorLote_NoReclamablePorOtroUsuarioOAjuste_NoMarcaImpreso()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,2)],new(),"intento")).Value!;
        Assert.True((await s.ReclamarImpresionB1Async(l.Id,new())).IsSuccess);
        t.Db.ChangeTracker.Clear();
        var otro=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false,"otro-sintetico"),TimeProvider.System);
        Assert.True((await otro.PrepararB1Async(l.Id)).Value!.IntentoRegistrado);
        Assert.False((await otro.ReclamarImpresionB1Async(l.Id,new(5))).IsSuccess);
        Assert.Equal(1,await t.Db.ComandosFinancieros.CountAsync(c=>c.Clave.StartsWith("etiquetas-b1:")));
        Assert.Null((await otro.ObtenerAsync(l.Id)).Value!.ImpresoUtc);
    }

    [Fact]
    public async Task DatosObsoletos_PerfilIncorrecto_DensidadInvalida_NoInician()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"actual")).Value!;
        Assert.False((await s.ReclamarImpresionB1Async(l.Id,new(6))).IsSuccess);
        var grande=(await s.PrepararAsync([new(t.Producto.Id,1)],new(60,40,2,300),"grande")).Value!;
        Assert.False((await s.PrepararB1Async(grande.Id)).IsSuccess);
        t.Producto.PrecioSugerido++;await t.Db.SaveChangesAsync();
        Assert.False((await s.PrepararB1Async(l.Id)).IsSuccess);Assert.False((await s.ReclamarImpresionB1Async(l.Id,new())).IsSuccess);
        Assert.Equal(0,await t.Db.ComandosFinancieros.CountAsync(c=>c.Clave.StartsWith("etiquetas-b1:")));
    }

    [Fact]
    public async Task Existencias_CuentaSoloFisicasLibres_NoInventaCopiasParaAgotados()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");
        await t.CrearUnidadDisponibleAsync("libre");var reservada=await t.CrearUnidadDisponibleAsync("reservada");
        var pedido=await t.CrearPedidoAsync(ResellManager.Domain.Enums.TipoPedido.Apartado,"reserva-b1");
        reservada.DetallePedidoReservaId=pedido.Detalles.Single().Id;
        var vendida=await t.CrearUnidadDisponibleAsync("vendida");vendida.Estado=EstadoUnidadInventario.Vendida;
        var transito=await t.CrearUnidadDisponibleAsync("transito");transito.Estado=EstadoUnidadInventario.EnTransito;
        var agotado=await t.CrearProductoAsync("PRO-000002");await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System);
        var r=await s.CopiasPorExistenciasAsync([t.Producto.Id,agotado.Id]);Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(1,r.Value!.Single(x=>x.ProductoId==t.Producto.Id).Copias);Assert.Equal(0,r.Value!.Single(x=>x.ProductoId==agotado.Id).Copias);
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());
        var sinAcceso=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false,null),TimeProvider.System);
        Assert.False((await sinAcceso.CopiasPorExistenciasAsync([t.Producto.Id])).IsSuccess);
    }
}
