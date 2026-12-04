using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Infrastructure.Services;

namespace ResellManager.Tests;

public sealed class EtiquetasNiimbotTests
{
    [Fact]
    public async Task Excel_EncabezadoPrimero_UnaFilaPorProducto_TextosExactos_CopiasNumericas()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000123");t.Producto.Nombre="Camisa";t.Producto.Color="Azul";t.Producto.Talla="M";t.Producto.PrecioSugerido=150;
        var sin=await t.CrearProductoAsync("PRO-000124",0);sin.Nombre="Sin atributos";
        var capacidad=await t.CrearProductoAsync("PRO-000125",75);capacidad.ContenidoMl=100;capacidad.Presentacion="Botella";
        var grupo=new GrupoVariantes{Id=Guid.NewGuid(),Nombre="Aromas"};
        t.Db.VinculosVariantes.Add(new(){Producto=capacidad,Grupo=grupo,Firma="LAVANDA",AtributosJson="{\"Aroma\":\"Lavanda\",\"Contenido ml\":\"100 ml\",\"Color\":\"  \"}"});
        await t.Db.SaveChangesAsync();var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false),TimeProvider.System);
        var lote=await s.PrepararAsync([new(t.Producto.Id,5),new(sin.Id,2),new(capacidad.Id,1)],new(),"niimbot");Assert.True(lote.IsSuccess,lote.ErrorMessage);
        Assert.Equal(8,lote.Value!.Total);Assert.Equal(5,lote.Value.Filas.Single(x=>x.ProductoId==t.Producto.Id).Copias);
        var r=await s.ExportarAsync(lote.Value.Id,"xlsx");Assert.True(r.IsSuccess,r.ErrorMessage);
        using var zip=new ZipArchive(new MemoryStream(r.Value!.Contenido));using var hoja=zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();var doc=XDocument.Load(hoja);
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var filas=doc.Descendants(ns+"row").Select(f=>f.Elements(ns+"c").Select(c=>c.Descendants(ns+"t").SingleOrDefault()?.Value ?? c.Element(ns+"v")!.Value).ToArray()).ToArray();
        Assert.Equal(new[]{"Nombre","Atributos","Precio","CodigoInterno","Copias"},filas[0]);Assert.Equal(4,filas.Length);
        Assert.Contains(filas,f=>f.SequenceEqual(new[]{"Camisa","Color: Azul · Talla: M","Q150.00","PRO-000123","5"}));
        Assert.Contains(filas,f=>f[0]=="Sin atributos"&&f[1]==""&&f[2]=="Consultar precio"&&f[3]=="PRO-000124"&&f[4]=="2");
        var atributos=lote.Value.Filas.Single(x=>x.ProductoId==capacidad.Id).Atributos;
        Assert.Equal("Capacidad: 100 ml · Presentación: Botella · Aroma: Lavanda",atributos);
        Assert.Empty(doc.Descendants(ns+"f"));
        var rows=doc.Descendants(ns+"row").ToArray();
        Assert.All(rows[0].Elements(ns+"c"),c=>Assert.Equal("inlineStr",c.Attribute("t")!.Value));
        foreach(var row in rows.Skip(1))
        {
            var cells=row.Elements(ns+"c").ToArray();
            Assert.All(cells.Take(4),c=>Assert.Equal("inlineStr",c.Attribute("t")!.Value));
            Assert.Null(cells[4].Attribute("t"));Assert.Null(cells[4].Element(ns+"is"));
            Assert.InRange(int.Parse(cells[4].Element(ns+"v")!.Value),1,1000);
        }
        Assert.Equal(8,(await s.ObtenerAsync(lote.Value.Id)).Value!.Total);
        var repetido=await s.PrepararAsync([new(t.Producto.Id,5),new(sin.Id,2),new(capacidad.Id,1)],new(),"niimbot");
        Assert.Equal(lote.Value.Id,repetido.Value!.Id);Assert.Equal(8,repetido.Value.Total);Assert.Single(await t.Db.LotesEtiquetas.ToListAsync());
        Assert.Null((await s.ObtenerAsync(lote.Value.Id)).Value!.ImpresoUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    [InlineData(int.MaxValue)]
    public async Task CopiasFueraDeLimite_NoCreanLoteNiResultadoParcial(int copias)
    {
        await using var t=await TestDatabase.CreateAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var r=await s.PrepararAsync([new(t.Producto.Id,copias)],new(),"copias-invalidas");
        Assert.False(r.IsSuccess);Assert.Contains("entre 1 y 1000",r.ErrorMessage);
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());Assert.Empty(await t.Db.ComandosFinancieros.ToListAsync());
    }

    [Fact]
    public async Task CopiasSoloAfectanCantidad_TotalMaximo_YDisenoImpresoIdentico()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var uno=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"una-copia")).Value!;
        var mil=(await s.PrepararAsync([new(t.Producto.Id,1000)],new(),"mil-copias")).Value!;
        Assert.Equal(1000,mil.Total);Assert.Single(mil.Filas);
        Assert.Equal((await s.VistaPreviaAsync(uno.Id,t.Producto.Id)).Value!.Contenido,
            (await s.VistaPreviaAsync(mil.Id,t.Producto.Id)).Value!.Contenido);
        Assert.True((await s.ExportarAsync(mil.Id,"pdf")).IsSuccess);
        Assert.Equal(1,(await s.ObtenerAsync(uno.Id)).Value!.Total);
        Assert.Equal(1000,(await s.ObtenerAsync(mil.Id)).Value!.Total);
    }

    [Theory]
    [InlineData("PRO-000001")]
    [InlineData("PRO-1000000")]
    [InlineData("PRO-2147483647")]
    public async Task PdfYSvg_50x30_203Dpi_ZonasSilenciosas_CodigoLegibleYLogo(string codigo)
    {
        await using var t=await TestDatabase.CreateAsync(codigo);t.Producto.Nombre="Producto de prueba";t.Producto.Color="Azul";t.Producto.Talla="M";await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"fisico")).Value!;Assert.Null(l.Filas.Single().ErrorDiseno);
        var svg=await s.VistaPreviaAsync(l.Id,t.Producto.Id);Assert.True(svg.IsSuccess,svg.ErrorMessage);
        var doc=XDocument.Parse(Encoding.UTF8.GetString(svg.Value!.Contenido));XNamespace ns="http://www.w3.org/2000/svg";
        Assert.Equal("50mm",doc.Root!.Attribute("width")!.Value);Assert.Equal("30mm",doc.Root.Attribute("height")!.Value);
        var textos=doc.Root.Elements(ns+"path").ToArray();Assert.True(textos.Length>=4);var legible=Assert.Single(textos,x=>x.Attribute("aria-label")!.Value==codigo);Assert.Contains(textos,x=>x.Attribute("aria-label")!.Value=="Color: Azul · Talla: M");
        static double N(XElement e,string a)=>double.Parse(e.Attribute(a)!.Value,System.Globalization.CultureInfo.InvariantCulture);
        var barras=doc.Descendants(ns+"g").Elements(ns+"rect").ToArray();Assert.NotEmpty(barras);
        var superior=barras.Min(b=>N(b,"y"));Assert.All(textos.Where(t=>t!=legible),t=>{using var path=SkiaSharp.SKPath.ParseSvgPathData(t.Attribute("d")!.Value);Assert.True(path.Bounds.Width>5);Assert.True(path.Bounds.Bottom<superior);});
        using(var path=SkiaSharp.SKPath.ParseSvgPathData(legible.Attribute("d")!.Value))
        {
            Assert.True(path.Bounds.Top>barras.Max(b=>N(b,"y")+N(b,"height")));
            Assert.InRange(Math.Abs(path.Bounds.MidX-50*72d/25.4/2),0,1);
            Assert.True(path.Bounds.Bottom<30*72d/25.4-2*72d/25.4);
        }
        var logo=Assert.Single(doc.Descendants(ns+"g"),g=>g.Attribute("aria-label")!.Value=="Virtuosa Store");
        Assert.Equal("none",logo.Attribute("fill")!.Value);Assert.Equal("black",logo.Attribute("stroke")!.Value);
        Assert.NotEmpty(logo.Elements(ns+"path"));
        Assert.Contains(doc.Root.Elements(ns+"rect"),r=>r.Attribute("aria-label")?.Value=="División");
        var modulo=2*72d/203;Assert.All(barras,b=>Assert.True(N(b,"width")>=modulo-0.00001));
        Assert.True(barras.Min(b=>N(b,"x"))>=2*72d/25.4+10*modulo-0.001);
        Assert.True(barras.Max(b=>N(b,"x")+N(b,"width"))<=50*72d/25.4-2*72d/25.4-10*modulo+0.001);
        var pdf=await s.ExportarAsync(l.Id,"pdf");Assert.True(pdf.IsSuccess,pdf.ErrorMessage);Assert.StartsWith("%PDF-",Encoding.ASCII.GetString(pdf.Value!.Contenido[..5]));
        var pagina=System.Text.RegularExpressions.Regex.Match(Encoding.ASCII.GetString(pdf.Value.Contenido), @"/MediaBox\s*\[0 0 ([\d.]+) ([\d.]+)\]");
        Assert.True(pagina.Success);
        var ancho=double.Parse(pagina.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture);
        var alto=double.Parse(pagina.Groups[2].Value,System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(Math.Abs(ancho-50*72d/25.4),0,0.001);
        Assert.InRange(Math.Abs(alto-30*72d/25.4),0,0.001);
        Assert.Null((await s.ObtenerAsync(l.Id)).Value!.ImpresoUtc);
        var qa=Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
        if(!string.IsNullOrWhiteSpace(qa))
        {
            Directory.CreateDirectory(qa);await File.WriteAllBytesAsync(Path.Combine(qa,codigo+".pdf"),pdf.Value.Contenido);
            await File.WriteAllBytesAsync(Path.Combine(qa,codigo+".svg"),svg.Value.Contenido);
        }
    }

    [Theory]
    [InlineData("Producto especial de prueba con nombre largo y sin atributos adicionales", "", 0)]
    [InlineData("Fragancia concentrada de lavanda para uso diario", "Azul", 150)]
    [InlineData("CAMISA ÁMBAR EDICIÓN ESPECIAL PARA DAMA", "Azul", 9999.99)]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", "", 120)]
    public async Task NombreLargo_HastaDosLineasSinSolaparLogoPrecioOBarras(string nombre,string color,decimal precio)
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");
        t.Producto.Nombre=nombre;t.Producto.Color=color;t.Producto.PrecioSugerido=precio;await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var lote=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"nombre-largo")).Value!;
        Assert.Null(lote.Filas[0].ErrorDiseno);
        var svg=(await s.VistaPreviaAsync(lote.Id,t.Producto.Id)).Value!;
        var doc=XDocument.Parse(Encoding.UTF8.GetString(svg.Contenido));XNamespace ns="http://www.w3.org/2000/svg";
        var textos=doc.Root!.Elements(ns+"path").ToArray();
        var etiquetaPrecio=precio>0?"Q"+precio.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"Consultar precio";
        var lineasNombre=textos.Select(p=>p.Attribute("aria-label")!.Value).TakeWhile(v=>v!=etiquetaPrecio&&!v.StartsWith("Color:")).ToArray();
        Assert.InRange(lineasNombre.Length,1,2);
        var nombreImpreso=string.Join("",lineasNombre).Replace(" ","");
        if(nombreImpreso.EndsWith("…")) Assert.StartsWith(nombreImpreso[..^1],nombre.Replace(" ",""));
        else Assert.Equal(nombre.Replace(" ",""),nombreImpreso);
        var limites=textos.Select(p=>{using var path=SkiaSharp.SKPath.ParseSvgPathData(p.Attribute("d")!.Value);return path.Bounds;}).ToArray();
        for(var i=0;i<limites.Length;i++)for(var j=i+1;j<limites.Length;j++)Assert.False(limites[i].IntersectsWith(limites[j]));
        var logo=doc.Root.Elements(ns+"g").Single(g=>g.Attribute("aria-label")!.Value=="Virtuosa Store");
        foreach(var contorno in logo.Elements(ns+"path"))
        {
            using var path=SkiaSharp.SKPath.ParseSvgPathData(contorno.Attribute("d")!.Value);
            Assert.All(limites,b=>Assert.False(b.IntersectsWith(path.Bounds)));
        }
        var b1=await s.PrepararB1Async(lote.Id);Assert.True(b1.IsSuccess,b1.ErrorMessage);
        var pdf=await s.ExportarAsync(lote.Id,"pdf");Assert.True(pdf.IsSuccess,pdf.ErrorMessage);
        var qa=Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
        if(!string.IsNullOrWhiteSpace(qa))
        {
            Directory.CreateDirectory(qa);var prefijo=precio==0?"nombre-largo-sin-precio":color.Length==0?"nombre-sin-espacios":precio>1000?"nombre-mayusculas":"nombre-largo-atributos";
            await File.WriteAllBytesAsync(Path.Combine(qa,prefijo+".pdf"),pdf.Value!.Contenido);
            await File.WriteAllBytesAsync(Path.Combine(qa,prefijo+".png"),Convert.FromBase64String(b1.Value!.Filas[0].PngBase64));
        }
    }

    [Fact]
    public async Task ContenidoQueNoCabe_BloqueaPdfCompleto_ExcelMantieneDatos_YAtributosVaciosNoSeMuestran()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");
        t.Producto.Nombre="Producto con información completa";t.Producto.PesoGramos=500;
        t.Db.VinculosVariantes.Add(new(){Producto=t.Producto,Grupo=new(){Id=Guid.NewGuid(),Nombre="Ejemplo"},Firma="MUCHO",AtributosJson=JsonSerializer.Serialize(Enumerable.Range(1,10).ToDictionary(i=>"Atributo "+i,_=>new string('x',90)))});
        await t.Db.SaveChangesAsync();var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"largo")).Value!;
        Assert.StartsWith("Peso: 500 g",l.Filas[0].Atributos);Assert.NotNull(l.Filas[0].ErrorDiseno);
        Assert.False((await s.ExportarAsync(l.Id,"pdf")).IsSuccess);Assert.True((await s.ExportarAsync(l.Id,"xlsx")).IsSuccess);
        Assert.Null((await s.ObtenerAsync(l.Id)).Value!.ImpresoUtc);
    }

    [Fact]
    public async Task AtributosActualizados_ExigenNuevoLote_SinCambiarSnapshotNiImpresionAnterior()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");t.Producto.Color="Azul";await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"original")).Value!;
        Assert.True((await s.ConfirmarImpresionAsync(l.Id)).IsSuccess);var original=(await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson;
        t.Producto.Color="Rojo";await t.Db.SaveChangesAsync();
        Assert.True((await s.ObtenerAsync(l.Id)).Value!.Desactualizado);Assert.False((await s.ExportarAsync(l.Id,"xlsx")).IsSuccess);
        Assert.Equal(original,(await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson);
        Assert.NotNull((await t.Db.LotesEtiquetas.SingleAsync()).ImpresoUtc);
    }

    [Fact]
    public async Task CodigoLargoAnterior_ConservaSuContenidoEnPerfilAmplio()
    {
        await using var t=await TestDatabase.CreateAsync(CodigosProductosCortosTests.Antiguo);
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var l=(await s.PrepararAsync([new(t.Producto.Id,1)],new(120,40),"anterior-amplio")).Value!;
        var svg=await s.VistaPreviaAsync(l.Id,t.Producto.Id);Assert.True(svg.IsSuccess,svg.ErrorMessage);
        Assert.Equal(CodigosProductosCortosTests.Antiguo,l.Filas[0].Codigo);
        var qa=Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
        if(!string.IsNullOrWhiteSpace(qa)){Directory.CreateDirectory(qa);await File.WriteAllBytesAsync(Path.Combine(qa,"codigo-anterior.svg"),svg.Value!.Contenido);}
    }

    [Fact]
    public async Task NombreSiemprePresente_ImpidePrepararUnProductoSinNombre()
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000001");t.Producto.Nombre=" ";await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        Assert.False((await s.PrepararAsync([new(t.Producto.Id,1)],new(),"sin-nombre")).IsSuccess);
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());
    }

    [Fact]
    public async Task SinSesion_NoPreparaNiConsultaNiExportaNiSirveSvgNiMarcaImpresion()
    {
        await using var t=await TestDatabase.CreateAsync();var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(false,null),TimeProvider.System);
        Assert.False((await s.PrepararAsync([new(t.Producto.Id,1)],new(),"sin-sesion")).IsSuccess);
        Assert.False((await s.ObtenerAsync(Guid.NewGuid())).IsSuccess);Assert.False((await s.ExportarAsync(Guid.NewGuid(),"xlsx")).IsSuccess);
        Assert.False((await s.VistaPreviaAsync(Guid.NewGuid(),t.Producto.Id)).IsSuccess);Assert.False((await s.ConfirmarImpresionAsync(Guid.NewGuid())).IsSuccess);
    }
}
