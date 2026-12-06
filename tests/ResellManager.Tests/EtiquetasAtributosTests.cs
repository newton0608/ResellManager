using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Interfaces;
using ResellManager.Infrastructure.Services;
using SkiaSharp;

namespace ResellManager.Tests;

public sealed class EtiquetasAtributosTests
{
    private static readonly XNamespace Svg="http://www.w3.org/2000/svg";

    [Theory]
    [InlineData("Negro con banda blanca y línea negra (Black / White).", "8", 0, true, "PRO-000235")]
    [InlineData("Negro con banda blanca", "7", 0, false, "PRO-000234")]
    [InlineData("en color negro con banda blanca y línea negra (Black / White).", "7", 700, true, "PRO-000235")]
    [InlineData("Negro", "8", 0, false, "PRO-000235")]
    public async Task Bayaband_Sintetico_AdaptaSoloSiHaceFalta_ConservaTallaPrecioCodigoYOriginales(
        string color,string talla,int peso,bool adaptado,string codigo)
    {
        await using var t=await TestDatabase.CreateAsync(codigo);
        t.Producto.Nombre="Crocs Bayaband";t.Producto.Color=color;t.Producto.Talla=talla;t.Producto.PrecioSugerido=450;
        if(peso>0)t.Producto.PesoGramos=peso;
        await t.Db.SaveChangesAsync();
        var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var lote=(await s.PrepararAsync([new(t.Producto.Id,2)],new(50,30,2,203),"bayaband")).Value!;
        var fila=Assert.Single(lote.Filas);Assert.Null(fila.ErrorDiseno);
        var snapshot=(await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson;
        var vista=await s.VistaPreviaAsync(lote.Id,t.Producto.Id);Assert.True(vista.IsSuccess,vista.ErrorMessage);
        var doc=XDocument.Parse(Encoding.UTF8.GetString(vista.Value!.Contenido));
        var textos=doc.Root!.Elements(Svg+"path").Select(p=>p.Attribute("aria-label")!.Value).ToArray();
        Assert.Equal("Crocs Bayaband",textos[0]);Assert.Equal(new[]{"Q450.00",codigo},textos.TakeLast(2));
        var atributos=string.Join(" ",textos.Skip(1).SkipLast(2));
        Assert.InRange(textos.Length-3,1,2);
        if(adaptado){Assert.Contains("T.: "+talla,atributos);Assert.Contains("Col.: ",atributos);Assert.Contains("…",atributos);}
        else Assert.Equal(fila.Atributos,string.Join(" ",textos.Skip(1).SkipLast(2)));
        EtiquetasNombresTests.ComprobarGeometria(doc);
        var b1=await s.PrepararB1Async(lote.Id);var pdf=await s.ExportarAsync(lote.Id,"pdf");
        Assert.True(b1.IsSuccess,b1.ErrorMessage);Assert.True(pdf.IsSuccess,pdf.ErrorMessage);
        Assert.Equal((384,240),(b1.Value!.Ancho,b1.Value.Alto));Assert.False(b1.Value.IntentoRegistrado);
        var excel=(await s.ExportarAsync(lote.Id,"xlsx")).Value!;
        using var zip=new ZipArchive(new MemoryStream(excel.Contenido));
        using var hoja=zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var celdas=XDocument.Load(hoja).Descendants(ns+"row").Skip(1).Single().Elements(ns+"c").ToArray();
        Assert.Equal(fila.Atributos,celdas[1].Descendants(ns+"t").Single().Value);
        Assert.Contains(color,fila.Atributos);Assert.Contains("Talla: "+talla,fila.Atributos);
        Assert.Equal(color,(await t.Db.Productos.AsNoTracking().SingleAsync()).Color);
        Assert.Equal(snapshot,(await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson);
        Assert.Null((await s.ObtenerAsync(lote.Id)).Value!.ImpresoUtc);
        // Mismo perfil/código/precio: ni barras, logo, separador ni código dependen del texto comercial.
        var corto=fila with{Nombre="A",Atributos="Color: Negro · Talla: 8"};
        var plan=Plan(corto,new());var svgCorto=XDocument.Parse(SvgPlan(plan,new()));
        Assert.Equal(svgCorto.Root!.Elements(Svg+"g").Select(g=>g.ToString()),doc.Root.Elements(Svg+"g").Select(g=>g.ToString()));
        Assert.Equal(svgCorto.Root.Elements(Svg+"rect").Select(g=>g.ToString()),doc.Root.Elements(Svg+"rect").Select(g=>g.ToString()));
        var raster=typeof(EtiquetasService).GetMethod("RasterB1",BindingFlags.NonPublic|BindingFlags.Static)!;
        var resultado=raster.Invoke(null,[corto,new PerfilEtiquetas(),0m,0m])!;
        var bytes=(byte[])resultado.GetType().GetProperty("Value")!.GetValue(resultado)!;
        using var normal=SKBitmap.Decode(bytes);using var largo=SKBitmap.Decode(Convert.FromBase64String(b1.Value.Filas[0].PngBase64));
        var barrasY=float.Parse(doc.Descendants(Svg+"g").Last().Element(Svg+"rect")!.Attribute("y")!.Value,CultureInfo.InvariantCulture);
        for(var y=(int)Math.Ceiling(barrasY*203/72);y<240;y++)for(var x=0;x<384;x++)Assert.Equal(normal.GetPixel(x,y),largo.GetPixel(x,y));
        var qa=Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
        if(!string.IsNullOrWhiteSpace(qa))
        {
            Directory.CreateDirectory(qa);var prefijo=Path.Combine(qa,$"atributos-{codigo}-{peso}-{color.Length}");
            await File.WriteAllBytesAsync(prefijo+".svg",vista.Value.Contenido);
            await File.WriteAllBytesAsync(prefijo+".pdf",pdf.Value!.Contenido);
            await File.WriteAllBytesAsync(prefijo+".png",Convert.FromBase64String(b1.Value.Filas[0].PngBase64));
        }
    }

    [Theory]
    [InlineData(203,25,2)]
    [InlineData(203,30,2)]
    [InlineData(300,30,2)]
    [InlineData(600,40,3)]
    public void NombreColorYAtributosLargos_NoBloqueanPerfilQueAdmiteTextoMinimo(int dpi,int alto,int margen)
    {
        var perfil=new PerfilEtiquetas(50,alto,margen,dpi);
        var corto=new FilaEtiquetaDto(1,"A","PRO-000235",450,1,"");
        var normal=Plan(corto,perfil);
        var atributos="Color: "+new string('W',1500)+" · Talla: 8 · Aroma: Lavanda · "+
            string.Join(" · ",Enumerable.Range(1,15).Select(i=>$"Extra {i}: "+new string('x',100)));
        var largo=Plan(corto with{Nombre=new string('W',1000),Atributos=atributos},perfil);
        var doc=XDocument.Parse(SvgPlan(largo,perfil));EtiquetasNombresTests.ComprobarGeometria(doc);
        var textos=Textos(largo);Assert.All(textos,t=>Assert.True(t.Tamano>=6));
        Assert.Contains(textos,t=>t.Texto=="Q450.00");Assert.Contains(textos,t=>t.Texto=="PRO-000235");
        var comerciales=string.Join(" ",textos.SkipLast(2).Select(t=>t.Texto));
        Assert.Contains("…",comerciales);
        if(alto>=30)Assert.Contains("T.: 8",comerciales); // En 25 mm solo cabe la línea mínima de nombre y precio.
        Assert.Equal(XDocument.Parse(SvgPlan(normal,perfil)).Root!.Elements(Svg+"g").Select(g=>g.ToString()),
            doc.Root!.Elements(Svg+"g").Select(g=>g.ToString()));
    }

    [Fact]
    public void Unicode_PriorizaTallaColorAroma_AbreviaPrefijosYValoresSinPartirGrafemasNiInventar()
    {
        const string grafema="A\u0301👩🏽‍🔬";
        var valor=string.Concat(Enumerable.Repeat(grafema,20));
        var fila=new FilaEtiquetaDto(1,"Crocs Bayaband","PRO-000235",450,1,
            "Extra secundario muy largo: "+valor+" · Color: "+valor+" · Talla: 8 · Aroma: "+valor);
        var plan=Plan(fila,new());var textos=Textos(plan).Where(t=>!t.Negrita&&t.Texto!="PRO-000235").ToArray();
        var visibles=string.Join(" ",textos.Select(t=>t.Texto));
        Assert.StartsWith("T.: 8",visibles);Assert.Contains("Col.: ",visibles);Assert.Contains("Aroma: ",visibles);
        Assert.DoesNotContain("Negro",visibles);Assert.DoesNotContain("Azul",visibles);
        // Cada fragmento recortado es un prefijo de la secuencia original y acaba en un límite de grafema.
        foreach(var fragmento in visibles.Split(" · ").Where(p=>p.Contains(": ")))
        {
            var v=fragmento[(fragmento.IndexOf(": ",StringComparison.Ordinal)+2)..].Replace(" ","");
            if(!v.EndsWith('…')||v=="8")continue;
            v=v[..^1];Assert.StartsWith(v,valor);
            Assert.Contains(v.Length,StringInfo.ParseCombiningCharacters(valor));
        }
        EtiquetasNombresTests.ComprobarGeometria(XDocument.Parse(SvgPlan(plan,new())));
    }

    [Theory]
    [InlineData("Color: Azul · Talla: M")]
    [InlineData("Capacidad: 100 ml · Aroma: Lavanda")]
    [InlineData("Talla: 8 · Color: Negro")]
    [InlineData("")]
    public void AtributosQueCaben_ConservanOrdenPrefijosValoresYTamano(string atributos)
    {
        var plan=Plan(new(1,"Camisa","PRO-000235",450,1,atributos),new());
        var textos=Textos(plan);Assert.Equal("Camisa",textos[0].Texto);Assert.True(textos[0].Negrita);
        Assert.Equal(atributos.StartsWith("Capacidad:")?7.5f:8f,textos[0].Tamano);
        Assert.Equal(atributos,string.Join(" ",textos.Skip(1).SkipLast(2).Select(t=>t.Texto)));
        Assert.DoesNotContain(textos,t=>t.Texto.Contains('…'));
    }

    [Theory]
    [InlineData("perfil")]
    [InlineData("geometria")]
    [InlineData("alto")]
    [InlineData("precio")]
    [InlineData("codigo")]
    [InlineData("nombre-invalido")]
    [InlineData("atributo-invalido")]
    [InlineData("limite-nombre")]
    [InlineData("limite-atributo")]
    public void ErroresLegitimos_SiguenBloqueados(string caso)
    {
        var fila=new FilaEtiquetaDto(1,"Crocs Bayaband","PRO-000235",450,1,"Color: "+new string('W',300)+" · Talla: 8");
        var perfil=new PerfilEtiquetas();
        switch(caso)
        {
            case "perfil":perfil=new(50,30,2,200);break;
            case "geometria":perfil=new(20,30);break;
            case "alto":perfil=new(50,25,5);break;
            case "precio":fila=fila with{Precio=decimal.MaxValue};break;
            case "codigo":fila=fila with{Codigo="PRO-\u0001"};break;
            case "nombre-invalido":fila=fila with{Nombre="Nombre\u0001"};break;
            case "atributo-invalido":fila=fila with{Atributos="Color: Negro\u0001"};break;
            case "limite-nombre":fila=fila with{Nombre=new string('W',1001)};break;
            case "limite-atributo":fila=fila with{Atributos=new string('W',5001)};break;
        }
        var r=Crear(fila,perfil);Assert.False((bool)r.GetType().GetProperty("IsSuccess")!.GetValue(r)!);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task SnapshotsAnteriores_NoSeReescribenNiCambianReglasDeVigencia(int version)
    {
        await using var t=await TestDatabase.CreateAsync("PRO-000235");t.Producto.Nombre="Crocs Bayaband";
        t.Producto.Color="Negro con banda blanca y línea negra (Black / White).";t.Producto.Talla="8";t.Producto.PrecioSugerido=450;
        await t.Db.SaveChangesAsync();var s=new EtiquetasService(t.Db,new FinanzasTests.Acceso(),TimeProvider.System);
        var lote=(await s.PrepararAsync([new(t.Producto.Id,1)],new(),"antiguo")).Value!;
        var entidad=await t.Db.LotesEtiquetas.SingleAsync();
        // Formatos anteriores: sin Version (v1), o v2 con ErrorDiseno calculado por la versión previa.
        var filas=lote.Filas.Select(f=>f with{ErrorDiseno="El contenido no cabe"}).ToArray();
        entidad.ContenidoJson=version==1?JsonSerializer.Serialize(new{lote.Perfil,Filas=filas})
            :JsonSerializer.Serialize(new{lote.Perfil,Filas=filas,Version=2});
        await t.Db.SaveChangesAsync();var original=entidad.ContenidoJson;
        var consultado=(await s.ObtenerAsync(lote.Id)).Value!;Assert.Equal(version==1,consultado.Desactualizado);
        Assert.Equal(lote.Filas[0].Atributos,consultado.Filas[0].Atributos);Assert.Null(consultado.Filas[0].ErrorDiseno);
        Assert.Equal(version==2,(await s.VistaPreviaAsync(lote.Id,t.Producto.Id)).IsSuccess);
        Assert.Equal(version==2,(await s.ExportarAsync(lote.Id,"pdf")).IsSuccess);
        Assert.Equal(version==2,(await s.PrepararB1Async(lote.Id)).IsSuccess);
        Assert.Equal(original,(await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson);
    }

    private static object Crear(FilaEtiquetaDto fila,PerfilEtiquetas perfil)=>typeof(EtiquetasService).Assembly
        .GetType("ResellManager.Infrastructure.Services.DisenoEtiquetas")!.GetMethod("Crear",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[fila,perfil])!;
    private static object Plan(FilaEtiquetaDto fila,PerfilEtiquetas perfil)
    {
        var r=Crear(fila,perfil);Assert.True((bool)r.GetType().GetProperty("IsSuccess")!.GetValue(r)!,
            (string?)r.GetType().GetProperty("ErrorMessage")!.GetValue(r));
        return r.GetType().GetProperty("Value")!.GetValue(r)!;
    }
    private static (string Texto,float Tamano,bool Negrita)[] Textos(object plan)=>
        ((System.Collections.IEnumerable)plan.GetType().GetProperty("Textos")!.GetValue(plan)!).Cast<object>()
        .Select(t=>((string)t.GetType().GetProperty("Texto")!.GetValue(t)!,
            (float)t.GetType().GetProperty("Tamano")!.GetValue(t)!, (bool)t.GetType().GetProperty("Negrita")!.GetValue(t)!)).ToArray();
    private static string SvgPlan(object plan,PerfilEtiquetas perfil)=>(string)plan.GetType().Assembly
        .GetType("ResellManager.Infrastructure.Services.DisenoEtiquetas")!.GetMethod("Svg",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[plan,perfil])!;
}
