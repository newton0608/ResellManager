using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;
using ResellManager.Infrastructure.Services;
using ResellManager.Infrastructure.Storage;
using SkiaSharp;

namespace ResellManager.Tests;

public sealed class GruposVariantesGestionTests
{
    internal sealed class Archivos : IDisposable
    {
        public string Ruta {get;}=Path.Combine(Path.GetTempPath(),"grupos-test-"+Guid.NewGuid().ToString("N"));
        public IAlmacenamientoImagenesProducto Storage=>new AlmacenamientoImagenesProductoLocal(Options.Create(new AlmacenamientoImagenesProductoOptions{DirectorioBase=Ruta}),NullLogger<AlmacenamientoImagenesProductoLocal>.Instance);
        public void Dispose(){if(Directory.Exists(Ruta))Directory.Delete(Ruta,true);}
    }
    internal static GrupoVariantesService Servicio(ResellManagerDbContext db,IAlmacenamientoImagenesProducto archivos)=>new(db,new FinanzasTests.Acceso(false),archivos,NullLogger<GrupoVariantesService>.Instance,new EtiquetasService(db,new FinanzasTests.Acceso(false),TimeProvider.System));
    private static async Task<ProductoSeleccion[]> Seleccion(TestDatabase t,params int[] ids)=>(await t.Db.Productos.AsNoTracking().Where(x=>ids.Contains(x.Id)).Select(p=>new ProductoSeleccion(p.Id,p.Version)).ToArrayAsync());
    internal static MemoryStream Foto(){using var b=new SKBitmap(100,200);using var c=new SKCanvas(b);c.Clear(SKColors.Blue);using var i=SKImage.FromBitmap(b);using var d=i.Encode(SKEncodedImageFormat.Png,90);return new(d.ToArray());}
    [Fact]
    public async Task GuardarGrupo_ReintentoMismaClaveRecuperaResultado_NoCreaDosGrupos_RechazaOtroContenido()
    {
        await using var t=await TestDatabase.CreateAsync();using var f=new Archivos();var s=Servicio(t.Db,f.Storage);t.Producto.Talla="S";await t.Db.SaveChangesAsync();
        var seleccion=await Seleccion(t,t.Producto.Id);
        var primero=await s.GuardarAsync(null,null,"Idempotente",seleccion,"grupo-clave");Assert.True(primero.IsSuccess,primero.ErrorMessage);
        var segundo=await s.GuardarAsync(null,null,"Idempotente",seleccion,"grupo-clave");Assert.True(segundo.IsSuccess,segundo.ErrorMessage);Assert.Equal(primero.Value!.Id,segundo.Value!.Id);
        Assert.False((await s.GuardarAsync(null,null,"Otro nombre",seleccion,"grupo-clave")).IsSuccess);
        Assert.Single(await t.Db.GruposVariantes.ToArrayAsync());Assert.Single(await t.Db.VinculosVariantes.ToArrayAsync());Assert.Single(await t.Db.ComandosFinancieros.ToArrayAsync());
    }

    [Fact]
    public async Task CrearEditarRenombrarDisolver_Multiseleccion_NoRenombraProductosNiMueveStock()
    {
        await using var t=await TestDatabase.CreateAsync();using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.Talla="M";t.Producto.Color="Azul";var b=await t.CrearProductoAsync("PRO-B");b.Talla="L";b.Color="Azul";
        var c=await t.CrearProductoAsync("PRO-C");c.Talla="XL";c.Color="Rojo";await t.Db.SaveChangesAsync();
        await t.CrearUnidadDisponibleAsync("COM-GRUPO");var nombres=await t.Db.Productos.AsNoTracking().Select(x=>x.Nombre).ToArrayAsync();
        var g=await s.GuardarAsync(null,null,"Grupo",await Seleccion(t,t.Producto.Id,b.Id));Assert.True(g.IsSuccess,g.ErrorMessage);
        Assert.Equal(2,g.Value!.Miembros.Count);Assert.Single(g.Value.Miembros.Where(x=>x.Existencias==1));
        var pagina=(await s.ListarAsync("Gru")).Value!;Assert.Equal(2,Assert.Single(pagina.Grupos).Miembros);
        var guardado=await s.GuardarAsync(g.Value.Id,g.Value.Revision,"Renombrado",await Seleccion(t,b.Id,c.Id));Assert.True(guardado.IsSuccess,guardado.ErrorMessage);
        Assert.Null((await s.PorProductoAsync(t.Producto.Id)).Value);
        Assert.Equal(guardado.Value!.Id,(await s.PorProductoAsync(c.Id)).Value!.Id);
        Assert.True((await s.DisolverAsync(guardado.Value.Id,guardado.Value.Revision)).IsSuccess);
        Assert.Empty(await t.Db.VinculosVariantes.ToListAsync());Assert.Empty(await t.Db.GruposVariantes.ToListAsync());
        Assert.Equal(nombres,await t.Db.Productos.AsNoTracking().Select(x=>x.Nombre).ToArrayAsync());Assert.Single(await t.Db.UnidadesInventario.ToListAsync());
    }
    [Fact]
    public async Task Colisiones_OtroGrupo_Archivados_Duplicados_VersionesObsoletas_NoAplicanParcialmente()
    {
        await using var t=await TestDatabase.CreateAsync();using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.Talla="M";var b=await t.CrearProductoAsync("PRO-B");b.Talla="M";await t.Db.SaveChangesAsync();
        Assert.False((await s.GuardarAsync(null,null,"Colisión",await Seleccion(t,t.Producto.Id,b.Id))).IsSuccess);Assert.Empty(await t.Db.GruposVariantes.ToListAsync());
        b=await t.Db.Productos.FindAsync(b.Id)??b;b.Talla="L";await t.Db.SaveChangesAsync();
        var g=(await s.GuardarAsync(null,null,"A",await Seleccion(t,t.Producto.Id))).Value!;
        var h=(await s.GuardarAsync(null,null,"B",await Seleccion(t,b.Id))).Value!;
        Assert.False((await s.GuardarAsync(g.Id,g.Revision,"No mover",await Seleccion(t,t.Producto.Id,b.Id))).IsSuccess);
        var p=(await Seleccion(t,t.Producto.Id))[0];Assert.False((await s.GuardarAsync(g.Id,g.Revision,"Duplicado",[p,p])).IsSuccess);
        var editable=await t.Db.Productos.SingleAsync(x=>x.Id==p.Id);editable.Nombre="Cambio concurrente";await t.Db.SaveChangesAsync();
        Assert.False((await s.GuardarAsync(g.Id,g.Revision,"Viejo",[p])).IsSuccess);Assert.False((await s.DisolverAsync(g.Id,g.Revision)).IsSuccess);
        var nuevo=await t.CrearProductoAsync("PRO-ARCHIVADO");nuevo.Archivado=true;nuevo.Talla="XL";await t.Db.SaveChangesAsync();
        Assert.False((await s.GuardarAsync(null,null,"Arch",await Seleccion(t,nuevo.Id))).IsSuccess);
        Assert.Equal(2,await t.Db.GruposVariantes.CountAsync());Assert.Equal(2,await t.Db.VinculosVariantes.CountAsync());
        Assert.Equal("A",(await s.ObtenerAsync(g.Id)).Value!.Nombre);
    }
    [Fact]
    public async Task Firmas_Convencional_Hombre_Mujer_Unisex_SinColision_ActualizanEnEdicion()
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);using var a=new Archivos();var s=Servicio(t.Db,a.Storage);var p=new ProductoService(t.Db);
        var inputs=new[]{TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Convencional,"6",null,null),TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Hombre,m:"6",w:null),TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Mujer,m:null,w:"6"),TallasCalzadoTests.Datos(t.Categoria.Id)};
        var ids=new List<int>();foreach(var i in inputs)ids.Add((await p.CrearAsync(i)).Value!.Id);
        var g=await s.GuardarAsync(null,null,"Tipos",await Seleccion(t,ids.ToArray()));Assert.True(g.IsSuccess,g.ErrorMessage);Assert.Equal(4,g.Value!.Miembros.Count);
        var dup=await p.CrearAsync(inputs[3] with {TallaHombre="06,0"});
        Assert.False((await s.GuardarAsync(g.Value.Id,g.Value.Revision,"Tipos",await Seleccion(t,ids.Append(dup.Value!.Id).ToArray()))).IsSuccess);
        var ed=await p.EditarAsync(ids[0],inputs[3]);Assert.False(ed.IsSuccess); // convencional -> mismo unisex existente
        var convencional=(await p.ObtenerPorIdAsync(ids[0])).Value!;Assert.Equal("6",convencional.Talla);Assert.Equal(TipoTallaCalzado.Convencional,convencional.TipoTalla);
    }
    [Fact]
    public async Task Sugerencias_BusquedaMarcaModelo_CarganMiniaturaReferencia_SinVincular()
    {
        await using var t=await TestDatabase.CreateAsync();using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.Marca="Marca Única";t.Producto.Modelo="Familia";t.Producto.Talla="S";
        var b=await t.CrearProductoAsync("PRO-B");b.Nombre="Otro nombre";b.Marca=t.Producto.Marca;b.Modelo=t.Producto.Modelo;b.Talla="M";b.ImagenPrincipalRuta="productos/2/a.webp";await t.Db.SaveChangesAsync();
        Assert.Equal(b.Id,Assert.Single((await s.SugerirAsync(t.Producto.Id)).Value!).Producto.Id);
        var buscados=await new ProductoService(t.Db).BuscarAsync("Familia");Assert.Equal(2,buscados.Count);Assert.Contains(buscados,x=>x.ImagenPrincipalRuta==b.ImagenPrincipalRuta);
        Assert.Empty(await t.Db.VinculosVariantes.ToListAsync());
        var g=(await s.GuardarAsync(null,null,"Sugeridos",await Seleccion(t,t.Producto.Id,b.Id))).Value!;
        Assert.Contains(g.Miembros,x=>x.Producto.ImagenPrincipalRuta==b.ImagenPrincipalRuta);
        var vieja=g.Revision;b=await t.Db.Productos.SingleAsync(x=>x.Id==b.Id);b.ImagenPrincipalRuta="productos/2/nueva.webp";await t.Db.SaveChangesAsync();
        g=(await s.ObtenerAsync(g.Id)).Value!;Assert.NotEqual(vieja,g.Revision);Assert.Contains(g.Miembros,x=>x.Producto.ImagenPrincipalRuta=="productos/2/nueva.webp");
    }
    [Fact]
    public async Task Etiquetas_SeleccionParcialCompleta_AgotadosManuales_ArchivadosYCambiosGrupo()
    {
        await using var t=await TestDatabase.CreateAsync();using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.Talla="S";var b=await t.CrearProductoAsync("PRO-B");b.Talla="M";await t.Db.SaveChangesAsync();
        var g=(await s.GuardarAsync(null,null,"Ropa",await Seleccion(t,t.Producto.Id,b.Id))).Value!;
        Assert.True((await s.ValidarEtiquetasAsync(new(g.Id,g.Revision,[new(b.Id,5)]))).IsSuccess);
        Assert.True((await s.ValidarEtiquetasAsync(new(g.Id,g.Revision,[new(b.Id,5),new(t.Producto.Id,2)]))).IsSuccess);
        Assert.False((await s.ValidarEtiquetasAsync(new(g.Id,g.Revision,[new(b.Id,0)]))).IsSuccess);
        Assert.False((await s.ValidarEtiquetasAsync(new(g.Id,g.Revision,[new(b.Id,1),new(b.Id,2)]))).IsSuccess);
        b=await t.Db.Productos.SingleAsync(x=>x.Id==b.Id);b.Archivado=true;await t.Db.SaveChangesAsync();
        Assert.False((await s.ValidarEtiquetasAsync(new(g.Id,g.Revision,[new(b.Id,1)]))).IsSuccess);
        var ahora=(await s.ObtenerAsync(g.Id)).Value!;Assert.False((await s.ValidarEtiquetasAsync(new(g.Id,ahora.Revision,[new(b.Id,1)]))).IsSuccess);
        Assert.True((await s.ValidarEtiquetasAsync(new(g.Id,ahora.Revision,[new(t.Producto.Id,1)]))).IsSuccess);
        Assert.Empty(await t.Db.LotesEtiquetas.ToListAsync());
    }
    private static async Task<CrearVariantesInput> Alta(TestDatabase t,GrupoVariantesService s,bool foto=false)
    {
        var p=(await new ProductoService(t.Db).ObtenerPorIdAsync(t.Producto.Id)).Value!;var g=(await s.PorProductoAsync(p.Id)).Value;
        return new(p.Id,p.Version,TallasCalzadoTests.Datos(t.Categoria.Id),[new(null,"7","9"),new(null,"7.5","9.5")],g?.Id,g?.Revision,"Calzado nuevo",foto,Guid.NewGuid().ToString("N"));
    }
    [Fact]
    public async Task AltaVariantes_GrupoNuevoYExistente_UnParPorUnisex_CodigosUnicos_RetrySinDuplicados()
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.EsCalzado=true;t.Producto.Talla="6";t.Producto.CodigoBarras="ORIGINAL";await t.Db.SaveChangesAsync();
        await t.CrearUnidadDisponibleAsync("COM-ORIGEN");
        var input=await Alta(t,s);var r=await s.CrearVariantesAsync(input);Assert.True(r.IsSuccess,r.ErrorMessage);Assert.Equal(2,r.Value!.Count);
        Assert.All(r.Value,x=>{Assert.Null(x.CodigoBarras);Assert.Equal(TipoTallaCalzado.Unisex,x.TipoTalla);Assert.NotEqual(t.Producto.CodigoInterno,x.CodigoInterno);});
        Assert.Equal(2,r.Value.Select(x=>x.CodigoInterno).Distinct().Count());Assert.Single(await t.Db.UnidadesInventario.ToListAsync());
        Assert.Equal(3,await t.Db.VinculosVariantes.CountAsync());Assert.Single(await t.Db.GruposVariantes.ToListAsync());
        Assert.True((await s.CrearVariantesAsync(input)).IsSuccess);Assert.Equal(3,await t.Db.Productos.CountAsync());
        var otro=await Alta(t,s);otro=otro with {Tallas=[new(null,"8","10","NUEVO")]};Assert.True((await s.CrearVariantesAsync(otro)).IsSuccess);
        Assert.Equal(4,await t.Db.VinculosVariantes.CountAsync());Assert.Equal(4,await t.Db.Productos.CountAsync());
    }
    [Fact]
    public async Task AltaVariantes_DuplicadoPosterior_CodigoCopiado_Invalido_OrigenObsoleto_ReviertenTodo()
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);using var a=new Archivos();var s=Servicio(t.Db,a.Storage);
        t.Producto.EsCalzado=true;t.Producto.Talla="6";t.Producto.CodigoBarras="ORIGINAL";await t.Db.SaveChangesAsync();
        var input=await Alta(t,s);
        foreach(var x in new[]{input with {Tallas=[new(null,"7","9"),new(null,"07.0","9")]},input with {Tallas=[new(null,"7","9","ORIGINAL")]},input with {Tallas=[new(null,"7","9"," original ")]},input with {Tallas=[new(null,"M7","9")]},input with {VersionOrigen=-1}})
        {
            Assert.False((await s.CrearVariantesAsync(x)).IsSuccess);Assert.Single(await t.Db.Productos.ToListAsync());
            Assert.Empty(await t.Db.GruposVariantes.ToListAsync());Assert.Empty(await t.Db.VinculosVariantes.ToListAsync());Assert.Empty(await t.Db.ComandosFinancieros.ToListAsync());
        }
    }
    [Theory]
    [InlineData(false)][InlineData(true)]
    public async Task AltaConImagenes_CopiaGaleriaYMiniaturas_CompensaSiFallaSegundaVariante(bool fallo)
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);using var a=new Archivos();
        var ps=new ProductoService(t.Db);var fotos=new ProductoConImagenService(ps,a.Storage,t.Db,NullLogger<ProductoConImagenService>.Instance);
        using var f=Foto();using var f2=Foto();var origen=await fotos.CrearGaleriaAsync(TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Convencional,"6",null,null),[f,f2],1);
        var source=origen.Value!;
        var almacenamiento=fallo?new FallaConfirmacion(a.Storage):a.Storage;var s=Servicio(t.Db,almacenamiento);
        var input=new CrearVariantesInput(source.Id,source.Version,TallasCalzadoTests.Datos(t.Categoria.Id),[new(null,"7","9"),new(null,"7.5","9.5")],null,null,"Fotos",true,"alta-fotos");
        var r=await s.CrearVariantesAsync(input);Assert.Equal(!fallo,r.IsSuccess);
        Assert.Equal(fallo?2:4,await t.Db.Productos.CountAsync());
        var original=await t.Db.Productos.AsNoTracking().SingleAsync(x=>x.Id==source.Id);Assert.Equal(source.ImagenPrincipalRuta,original.ImagenPrincipalRuta);
        var imagenes=await t.Db.ProductoImagenes.AsNoTracking().ToArrayAsync();Assert.Equal(fallo?2:6,imagenes.Length);
        var archivos=Directory.GetFiles(a.Ruta,"*.webp",SearchOption.AllDirectories);Assert.Equal(imagenes.Length*2,archivos.Length);
        foreach(var ruta in imagenes.Select(x=>x.RutaRelativa)){var thumb=await a.Storage.AbrirMiniaturaAsync(ruta);Assert.True(thumb.IsSuccess);await thumb.Value!.Contenido.DisposeAsync();}
        if(!fallo){foreach(var p in r.Value!){Assert.StartsWith($"productos/{p.Id}/",p.ImagenPrincipalRuta!);Assert.Equal(1,await t.Db.ProductoImagenes.Where(x=>x.ProductoId==p.Id&&x.RutaRelativa==p.ImagenPrincipalRuta).Select(x=>x.Orden).SingleAsync());}}
        Assert.Empty(await t.Db.UnidadesInventario.ToListAsync());
    }
    [Fact]
    public async Task Calzado_CategoriaCambiaDurantePreparacion_RevalidaEnTransaccion_NoCreaVariantesConvencionalesEnGeneral()
    {
        await using var t=await TestDatabase.CreateAsync();await TallasCalzadoTests.MarcarCalzado(t);using var a=new Archivos();
        var fotos=new ProductoConImagenService(new ProductoService(t.Db),a.Storage,t.Db,NullLogger<ProductoConImagenService>.Instance);
        using var imagen=Foto();var origen=(await fotos.CrearAsync(TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Convencional,"6",null,null),imagen)).Value!;
        var storage=new FallaConfirmacion(a.Storage,async()=>{var c=await t.Db.Categorias.SingleAsync(c=>c.Id==t.Categoria.Id);c.TipoProducto=TipoProductoCategoria.General;await t.Db.SaveChangesAsync();},false);
        var r=await Servicio(t.Db,storage).CrearVariantesAsync(new(origen.Id,origen.Version,TallasCalzadoTests.Datos(t.Categoria.Id,TipoTallaCalzado.Convencional,"7",null,null),[new("7")],null,null,"Cambio de categoría",true,"categoria-concurrente"));
        Assert.False(r.IsSuccess);Assert.Contains("clasificación",r.ErrorMessage!);Assert.Equal(2,await t.Db.Productos.CountAsync());Assert.Empty(await t.Db.VinculosVariantes.ToArrayAsync());Assert.Single(await t.Db.ProductoImagenes.ToArrayAsync());
        Assert.Equal(2,Directory.GetFiles(a.Ruta,"*.webp",SearchOption.AllDirectories).Length);
    }

    private sealed class FallaConfirmacion(IAlmacenamientoImagenesProducto real,Func<Task>? alPreparar=null,bool fallar=true):IAlmacenamientoImagenesProducto
    {
        private int n;
        public Task<ServiceResult<ImagenProductoPreparada>> PrepararAsync(Stream s,CancellationToken ct=default)=>real.PrepararAsync(s,ct);
        private bool Preparada;
        public async Task<ServiceResult<ImagenProductoPreparada>> PrepararGaleriaAsync(Stream s,CancellationToken ct=default)
        {var r=await real.PrepararGaleriaAsync(s,ct);if(!Preparada&&alPreparar is not null){Preparada=true;await alPreparar();}return r;}
        public Task<ServiceResult<ImagenProductoGuardada>> ConfirmarAsync(ImagenProductoPreparada p,int id,CancellationToken ct=default)=>++n==3&&fallar?Task.FromResult(ServiceResult<ImagenProductoGuardada>.Failure("Fallo sintético")):real.ConfirmarAsync(p,id,ct);
        public Task<ServiceResult> EliminarTemporalAsync(string p,CancellationToken ct=default)=>real.EliminarTemporalAsync(p,ct);
        public Task<ServiceResult> EliminarAsync(string p,CancellationToken ct=default)=>real.EliminarAsync(p,ct);
        public Task<ServiceResult<ImagenProductoLectura>> AbrirLecturaAsync(string p,CancellationToken ct=default)=>real.AbrirLecturaAsync(p,ct);
        public Task<ServiceResult<ImagenProductoLectura>> AbrirMiniaturaAsync(string p,CancellationToken ct=default)=>real.AbrirMiniaturaAsync(p,ct);
        public Task<ServiceResult<bool>> GenerarMiniaturaAsync(string p,CancellationToken ct=default)=>real.GenerarMiniaturaAsync(p,ct);
    }
}
