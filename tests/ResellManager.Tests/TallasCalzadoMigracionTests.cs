using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;

namespace ResellManager.Tests;

public sealed class TallasCalzadoMigracionTests
{
    [Fact]
    public async Task Upgrade_Aditivo_NoReclasificaHistoricos_NiCambiaTallasPreciosStockSnapshotsOFirmas()
    {
        await using var con=new SqliteConnection("Data Source=:memory:");await con.OpenAsync();
        await using var db=new ResellManagerDbContext(new DbContextOptionsBuilder<ResellManagerDbContext>().UseSqlite(con).Options);
        var migrador=db.GetService<IMigrator>();await migrador.MigrateAsync("20261205190823_GestionProductos");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Categorias(Id,Nombre) VALUES(1,'Histórica');
            INSERT INTO Productos(Id,CodigoInterno,Nombre,Talla,PrecioSugerido,CategoriaId) VALUES(1,'PRO-000001','Numérica anterior','06,5','120.5',1),(2,'PRO-000002','Fabricante anterior','EU especial','0.0',1),(3,'PRO-000003','Ropa','XL','30.0',1);
            INSERT INTO GruposVariantes(Id,Nombre) VALUES('00000000-0000-0000-0000-000000000001','Anterior');
            INSERT INTO VinculosVariantes(ProductoId,GrupoId,AtributosJson,Firma) VALUES(1,'00000000-0000-0000-0000-000000000001','{{}}','FIRMA-HISTORICA');
            """);
        var script=migrador.GenerateScript("20261205190823_GestionProductos");
        Assert.DoesNotContain("DROP TABLE",script,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("UPDATE \"Productos\"",script,StringComparison.OrdinalIgnoreCase);
        await db.Database.MigrateAsync();await db.Database.MigrateAsync();Assert.False(db.Database.HasPendingModelChanges());
        var p=await db.Productos.AsNoTracking().OrderBy(x=>x.Id).ToArrayAsync();Assert.Equal(new[]{"06,5","EU especial","XL"},p.Select(x=>x.Talla));
        Assert.All(p,x=>{Assert.False(x.EsCalzado);Assert.Equal(TipoTallaCalzado.Convencional,x.TipoTalla);Assert.Null(x.TallaHombre);Assert.Null(x.TallaMujer);Assert.False(x.Archivado);Assert.Equal(0,x.Version);});
        Assert.Equal(120.5m,p[0].PrecioSugerido);Assert.Equal("FIRMA-HISTORICA",await db.VinculosVariantes.Select(x=>x.Firma).SingleAsync());
        using var cmd=con.CreateCommand();cmd.CommandText="PRAGMA foreign_key_check";using var reader=await cmd.ExecuteReaderAsync();Assert.False(await reader.ReadAsync());
    }
    [Fact]
    public async Task ConcurrenciaEntreConexiones_UnSoloCambioGrupo_ConservaProductos()
    {
        var ruta=Path.Combine(Path.GetTempPath(),"grupo-concurrente-"+Guid.NewGuid().ToString("N")+".db");
        ResellManagerDbContext Abrir()=>new(new DbContextOptionsBuilder<ResellManagerDbContext>().UseSqlite("Data Source="+ruta).Options);
        using var a=new GruposVariantesGestionTests.Archivos();
        try
        {
            Guid id;string revision;ResellManager.Application.Interfaces.ProductoSeleccion[] productos;
            await using(var db=Abrir())
            {
                await db.Database.MigrateAsync();db.Productos.Add(new(){CodigoInterno="PRO-000001",Nombre="Sintético",Talla="S",Categoria=new(){Nombre="Prueba"}});await db.SaveChangesAsync();
                productos=[new(1,0)];var r=await GruposVariantesGestionTests.Servicio(db,a.Storage).GuardarAsync(null,null,"Original",productos);Assert.True(r.IsSuccess,r.ErrorMessage);id=r.Value!.Id;revision=r.Value.Revision;
            }
            async Task<bool> Guardar(string nombre){await using var db=Abrir();return(await GruposVariantesGestionTests.Servicio(db,a.Storage).GuardarAsync(id,revision,nombre,productos)).IsSuccess;}
            var resultados=await Task.WhenAll(Task.Run(()=>Guardar("Sesión uno")),Task.Run(()=>Guardar("Sesión dos")));Assert.Single(resultados.Where(x=>x));
            await using var verificacion=Abrir();Assert.Single(await verificacion.Productos.ToListAsync());Assert.Single(await verificacion.VinculosVariantes.ToListAsync());
        }
        finally{File.Delete(ruta);}
    }
}
