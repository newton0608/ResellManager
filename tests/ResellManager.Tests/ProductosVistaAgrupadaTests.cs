using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ResellManager.Application.Interfaces;
using ResellManager.Infrastructure.Persistence;
using ResellManager.Infrastructure.Services;
namespace ResellManager.Tests;

public sealed class ProductosVistaAgrupadaTests
{
    [Fact]
    public async Task FiltrosEncuentranVariante_ContextoGrupo_PreciosDistintosYStockSinDuplicar_Archivados()
    {
        await using var t=await TestDatabase.CreateAsync();using var files=new GruposVariantesGestionTests.Archivos();var s=GruposVariantesGestionTests.Servicio(t.Db,files.Storage);
        t.Producto.Talla="S";t.Producto.Color="Azul";t.Producto.PrecioSugerido=0;
        var b=await t.CrearProductoAsync("PRO-B",90);b.Talla="M";b.Color="Rojo";
        var solo=await t.CrearProductoAsync("PRO-SOLO",55);solo.Talla="XL";await t.Db.SaveChangesAsync();
        var miembros=await t.Db.Productos.AsNoTracking().Where(x=>x.Id!=solo.Id).Select(p=>new ProductoSeleccion(p.Id,p.Version)).ToArrayAsync();
        var g=(await s.GuardarAsync(null,null,"Modelo visual",miembros)).Value!;await t.CrearUnidadDisponibleAsync("COM-VISUAL");
        var r=await s.VistaAgrupadaAsync(new(Talla:"M"));Assert.True(r.IsSuccess,r.ErrorMessage);var maestro=Assert.Single(r.Value!.Maestros);
        Assert.Equal(g.Id,maestro.GrupoId);Assert.Equal(1,maestro.Coincidencias);Assert.Equal(2,maestro.Variantes);Assert.Equal(0,maestro.PrecioMinimo);Assert.Equal(90,maestro.PrecioMaximo);Assert.Equal(1,maestro.Existencias);
        var codigo=await s.VistaAgrupadaAsync(new(),"PRO-B");Assert.Equal(g.Id,Assert.Single(codigo.Value!.Maestros).GrupoId);
        var color=await s.VistaAgrupadaAsync(new(Color:"Rojo"));Assert.Equal(2,Assert.Single(color.Value!.Maestros).Variantes);
        Assert.Equal(2,(await s.VistaAgrupadaAsync(new())).Value!.Maestros.Count);
        b=await t.Db.Productos.SingleAsync(x=>x.Id==b.Id);b.Archivado=true;await t.Db.SaveChangesAsync();
        Assert.Empty((await s.VistaAgrupadaAsync(new(),"PRO-B")).Value!.Maestros);
        var archivado=Assert.Single((await s.VistaAgrupadaAsync(new(Archivados:true),"PRO-B")).Value!.Maestros);Assert.Equal(1,archivado.Variantes);Assert.Equal(90,archivado.PrecioMinimo);
        var counts=(await s.ContadoresAsync()).Value!;Assert.Equal(2,counts.ProductosActivos);Assert.Equal(1,counts.ConGrupo);Assert.Equal(1,counts.SinGrupo);
    }
    [Fact]
    public async Task PaginacionPorMaestro_SinDuplicados_SinGrupoIncluido_CursorLigadoAFiltros()
    {
        await using var t=await TestDatabase.CreateAsync();using var f=new GruposVariantesGestionTests.Archivos();var s=GruposVariantesGestionTests.Servicio(t.Db,f.Storage);
        t.Producto.Talla="S";await t.Db.SaveChangesAsync();
        for(var i=0;i<43;i++){var p=await t.CrearProductoAsync("PRO-PAG-"+i);p.Talla=i.ToString();await t.Db.SaveChangesAsync();}
        var ids=await t.Db.Productos.AsNoTracking().Select(x=>new ProductoSeleccion(x.Id,x.Version)).ToArrayAsync();
        for(var i=0;i<12;i++)Assert.True((await s.GuardarAsync(null,null,"Familia "+i,[ids[i*2],ids[i*2+1]])).IsSuccess);
        var pagina=(await s.VistaAgrupadaAsync(new())).Value!;Assert.Equal(20,pagina.Maestros.Count);Assert.True(pagina.HayMas);Assert.NotNull(pagina.SiguienteCursor);
        var siguiente=(await s.VistaAgrupadaAsync(new(),cursor:pagina.SiguienteCursor)).Value!;Assert.Equal(12,siguiente.Maestros.Count);Assert.False(siguiente.HayMas);
        Assert.Equal(32,pagina.Maestros.Concat(siguiente.Maestros).Select(x=>x.Clave).Distinct().Count());Assert.Contains(pagina.Maestros.Concat(siguiente.Maestros),m=>m.GrupoId is null);
        Assert.False((await s.VistaAgrupadaAsync(new(Color:"Azul"),cursor:pagina.SiguienteCursor)).IsSuccess);
        var contador=(await s.ContadoresAsync()).Value!;Assert.Equal(44,contador.ProductosActivos);Assert.Equal(24,contador.ConGrupo);Assert.Equal(20,contador.SinGrupo);Assert.Equal(12,contador.Grupos);
        var sin=(await s.ExplorarAsync(new(ConGrupo:false))).Value!;Assert.Equal(20,sin.Productos.Count);Assert.All(sin.Productos,m=>Assert.Null(m.GrupoId));
        var con=(await s.ExplorarAsync(new(ConGrupo:true))).Value!;Assert.Equal(20,con.Productos.Count);Assert.True(con.HayMas);Assert.All(con.Productos,m=>Assert.NotNull(m.NombreGrupo));
    }
    [Fact]
    public async Task LecturasAcotadas_SinNMasUno_MiniaturasComoReferencias_YCategoria()
    {
        await using var t=await TestDatabase.CreateAsync();using var files=new GruposVariantesGestionTests.Archivos();
        for(var i=0;i<25;i++){var p=await t.CrearProductoAsync("PRO-Q-"+i);p.ImagenPrincipalRuta=$"productos/{p.Id}/portada.webp";await t.Db.SaveChangesAsync();}
        var spy=new Lecturas();await using var db=new ResellManagerDbContext(new DbContextOptionsBuilder<ResellManagerDbContext>().UseSqlite(t.Db.Database.GetDbConnection()).AddInterceptors(spy).Options);
        var s=GruposVariantesGestionTests.Servicio(db,files.Storage);var r=await s.VistaAgrupadaAsync(new(),categoriaId:t.Categoria.Id);Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(20,r.Value!.Maestros.Count);Assert.InRange(spy.Sql.Count,1,8);Assert.Contains(spy.Sql,q=>q.Contains("LIMIT"));Assert.Contains(r.Value.Maestros,m=>m.Portada.ImagenPrincipalRuta is not null);
    }
    private sealed class Lecturas:DbCommandInterceptor
    {
        public List<string> Sql=[];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand cmd,CommandEventData data,InterceptionResult<DbDataReader> result,CancellationToken ct=default){Sql.Add(cmd.CommandText);return ValueTask.FromResult(result);}
    }
}
