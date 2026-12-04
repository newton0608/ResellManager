using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using ResellManager.Application.Interfaces;
using ResellManager.Infrastructure.Services;
using SkiaSharp;

namespace ResellManager.Tests;

public sealed class EtiquetasNombresTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    public static IEnumerable<object[]> Nombres()
    {
        yield return ["Camisa", false];
        yield return ["Camisa de algodón para dama", false];
        yield return ["Ámbar Cafe\u0301", false];
        yield return ["Producto especial de prueba con nombre largo y sin atributos adicionales", true];
        yield return [new string('W', 28), false];
        yield return [new string('W', 150), true];
        yield return [string.Concat(Enumerable.Repeat("Fragancia especial de lavanda para uso diario ", 12)), true];
        yield return [string.Concat(Enumerable.Repeat("Ámbar Cafe\u0301 👩🏽‍🔬 ", 20)), true];
        yield return [string.Concat(Enumerable.Repeat("A\u0301👩🏽‍🔬", 30)), true];
    }

    [Theory]
    [MemberData(nameof(Nombres))]
    public async Task Nombre_SeAjustaVisualmente_SinCambiarAtributosDatosExcelNiHistorial(string nombre, bool abreviado)
    {
        await using var t = await TestDatabase.CreateAsync("PRO-000001");
        t.Producto.Nombre = nombre; t.Producto.Color = "Azul"; t.Producto.Talla = "M"; t.Producto.PrecioSugerido = 150;
        await t.Db.SaveChangesAsync();
        var s = new EtiquetasService(t.Db, new FinanzasTests.Acceso(), TimeProvider.System);
        var lote = (await s.PrepararAsync([new(t.Producto.Id, 3)], new(), "nombres")).Value!;
        var snapshot = (await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson;
        Assert.Null(lote.Filas[0].ErrorDiseno);
        var vista = await s.VistaPreviaAsync(lote.Id, t.Producto.Id);
        Assert.True(vista.IsSuccess, vista.ErrorMessage);
        var doc = XDocument.Parse(Encoding.UTF8.GetString(vista.Value!.Contenido));
        var textos = doc.Root!.Elements(Svg + "path").ToArray();
        var lineas = textos.Take(textos.Length - 3).Select(p => p.Attribute("aria-label")!.Value).ToArray();
        Assert.InRange(lineas.Length, 1, 2);
        Assert.Equal(abreviado, lineas[^1].EndsWith("…"));
        var visible = string.Concat(lineas).Replace(" ", "");
        Assert.StartsWith(abreviado ? visible[..^1] : visible, nombre.Replace(" ", ""));
        if (!abreviado) Assert.Equal(nombre.Replace(" ", ""), visible);
        if (abreviado)
        {
            // El corte debe coincidir con un límite de grafema del nombre, incluso en ZWJ/acentos.
            var normalizado = nombre.Replace(" ", "");
            Assert.Contains(visible.Length - 1, StringInfo.ParseCombiningCharacters(normalizado));
        }
        Assert.Equal(new[] { "Color: Azul · Talla: M", "Q150.00", "PRO-000001" },
            textos.TakeLast(3).Select(p => p.Attribute("aria-label")!.Value));
        ComprobarGeometria(doc);
        if (abreviado || nombre == "Camisa" || nombre == new string('W', 28))
        {
            using var stream = typeof(EtiquetasService).Assembly.GetManifestResourceStream("ResellManager.Infrastructure.Resources.Etiquetas.DejaVuSans-Bold.ttf");
            using var datos = SKData.Create(stream!);
            using var fuente = SKTypeface.FromData(datos);
            var anchoImpreso = Limites(textos[0]).Width;
            var tamanosCoincidentes = new[] { 8f, 7.5f, 7f, 6.5f, 6f }.Where(tamano =>
            {
                using var font = new SKFont(fuente, tamano);
                using var path = font.GetTextPath(lineas[0], new SKPoint(0, 0));
                return Math.Abs(path.Bounds.Width - anchoImpreso) < 0.001f;
            }).ToArray();
            var elegido = Assert.Single(tamanosCoincidentes);
            if (abreviado) Assert.Equal(6, elegido);
            else if (nombre == "Camisa") Assert.Equal(8, elegido);
            else { Assert.InRange(elegido, 6, 7.5f); Assert.Equal(2, lineas.Length); }
        }

        var b1 = await s.PrepararB1Async(lote.Id);
        var pdf = await s.ExportarAsync(lote.Id, "pdf");
        Assert.True(b1.IsSuccess, b1.ErrorMessage); Assert.True(pdf.IsSuccess, pdf.ErrorMessage);
        Assert.Equal(nombre, b1.Value!.Filas[0].Nombre);
        var excel = (await s.ExportarAsync(lote.Id, "xlsx")).Value!;
        using var zip = new ZipArchive(new MemoryStream(excel.Contenido));
        using var hoja = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Equal(nombre, XDocument.Load(hoja).Descendants(ns + "row").Skip(1).Single()
            .Elements(ns + "c").First().Descendants(ns + "t").Single().Value);
        Assert.Equal(nombre, (await t.Db.Productos.AsNoTracking().SingleAsync()).Nombre);
        Assert.Equal(snapshot, (await t.Db.LotesEtiquetas.AsNoTracking().SingleAsync()).ContenidoJson);
        var consultado = (await s.ObtenerAsync(lote.Id)).Value!;
        Assert.Equal(nombre, consultado.Filas[0].Nombre); Assert.Null(consultado.ImpresoUtc);
        Assert.False(consultado.Desactualizado); Assert.False(b1.Value.IntentoRegistrado);

        var qa = Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
        if (!string.IsNullOrWhiteSpace(qa))
        {
            Directory.CreateDirectory(qa);
            var prefijo = Path.Combine(qa, "nombre-" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(nombre)))[..8]);
            await File.WriteAllBytesAsync(prefijo + ".svg", vista.Value.Contenido);
            await File.WriteAllBytesAsync(prefijo + ".pdf", pdf.Value!.Contenido);
            await File.WriteAllBytesAsync(prefijo + ".png", Convert.FromBase64String(b1.Value.Filas[0].PngBase64));
        }
    }

    [Theory]
    [InlineData(203, 25)]
    [InlineData(203, 30)]
    [InlineData(300, 30)]
    [InlineData(600, 40)]
    public async Task PerfilQueAdmiteLosDemasElementos_NoSeBloqueaPorNombreLargo(int dpi, int alto)
    {
        await using var t = await TestDatabase.CreateAsync("PRO-000001");
        t.Producto.Color = "Azul"; t.Producto.Talla = "M";
        if (alto > 25) { t.Producto.Presentacion = "Botella"; t.Producto.ContenidoMl = 100; }
        var s = new EtiquetasService(t.Db, new FinanzasTests.Acceso(), TimeProvider.System);
        var perfilesAdmitidos = 0;
        foreach (var margen in new[] { 1m, 2m, 3m, 5m })
        {
            t.Producto.Nombre = "A"; await t.Db.SaveChangesAsync();
            var perfil = new PerfilEtiquetas(50, alto, margen, dpi);
            var corto = (await s.PrepararAsync([new(t.Producto.Id, 1)], perfil, $"corto-{margen}")).Value!;
            var vistaCorta = await s.VistaPreviaAsync(corto.Id, t.Producto.Id);
            t.Producto.Nombre = new string('W', 1000); await t.Db.SaveChangesAsync();
            var largo = (await s.PrepararAsync([new(t.Producto.Id, 1)], perfil, $"largo-{margen}")).Value!;
            var vistaLarga = await s.VistaPreviaAsync(largo.Id, t.Producto.Id);
            Assert.Equal(vistaCorta.IsSuccess, vistaLarga.IsSuccess);
            if (!vistaLarga.IsSuccess) continue; // Atributos o geometría que tampoco admitían el nombre corto.
            perfilesAdmitidos++;
            var docCorto = XDocument.Parse(Encoding.UTF8.GetString(vistaCorta.Value!.Contenido));
            var docLargo = XDocument.Parse(Encoding.UTF8.GetString(vistaLarga.Value!.Contenido));
            var contenidoCorto = docCorto.Root!.Elements(Svg + "path").Skip(1).Select(p => p.Attribute("aria-label")!.Value);
            var contenidoLargo = docLargo.Root!.Elements(Svg + "path").Select(p => p.Attribute("aria-label")!.Value).ToArray();
            var finNombre = Array.FindIndex(contenidoLargo, x => x.EndsWith("…")) + 1;
            Assert.InRange(finNombre, 1, 2);
            Assert.Equal(string.Concat(contenidoCorto).Replace(" ", ""), string.Concat(contenidoLargo.Skip(finNombre)).Replace(" ", ""));
            if (alto == 25) Assert.Equal(1, finNombre);
            ComprobarGeometria(docLargo);
            Assert.True((await s.ExportarAsync(largo.Id, "pdf")).IsSuccess);
        }
        Assert.True(perfilesAdmitidos > 0);
    }

    [Fact]
    public async Task AtributosQueNoCaben_SiguenBloqueandoTodasLasSalidasGraficas()
    {
        await using var t = await TestDatabase.CreateAsync("PRO-000001");
        t.Producto.Nombre = new string('W', 150); t.Producto.Presentacion = new string('W', 50);
        await t.Db.SaveChangesAsync();
        var s = new EtiquetasService(t.Db, new FinanzasTests.Acceso(), TimeProvider.System);
        var lote = (await s.PrepararAsync([new(t.Producto.Id, 1)], new(), "atributos")).Value!;
        Assert.NotNull(lote.Filas[0].ErrorDiseno);
        Assert.False((await s.VistaPreviaAsync(lote.Id, t.Producto.Id)).IsSuccess);
        Assert.False((await s.ExportarAsync(lote.Id, "pdf")).IsSuccess);
        Assert.False((await s.PrepararB1Async(lote.Id)).IsSuccess);
        Assert.True((await s.ExportarAsync(lote.Id, "xlsx")).IsSuccess);
    }

    private static void ComprobarGeometria(XDocument doc)
    {
        var textos = doc.Root!.Elements(Svg + "path").Select(p => Limites(p)).ToArray();
        var logo = doc.Root.Elements(Svg + "g").Single(g => g.Attribute("aria-label")!.Value == "Virtuosa Store")
            .Elements(Svg + "path").Select(p => Limites(p)).ToArray();
        var division = doc.Root.Elements(Svg + "rect").Single(r => r.Attribute("aria-label")?.Value == "División");
        var separadorY = float.Parse(division.Attribute("y")!.Value, CultureInfo.InvariantCulture);
        Assert.All(textos.SkipLast(1), b => Assert.True(b.Bottom < separadorY));
        for (var i = 0; i < textos.Length; i++)
        {
            Assert.All(textos.Skip(i + 1), b => Assert.False(textos[i].IntersectsWith(b)));
            Assert.All(logo, b => Assert.False(textos[i].IntersectsWith(b)));
        }
    }

    private static SKRect Limites(XElement p)
    {
        using var path = SKPath.ParseSvgPathData(p.Attribute("d")!.Value);
        return path.Bounds;
    }
}
