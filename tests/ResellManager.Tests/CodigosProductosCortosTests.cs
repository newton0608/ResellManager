using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ResellManager.Application.Common;
using ResellManager.Application.DTOs;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;
using ResellManager.Infrastructure.Services;

namespace ResellManager.Tests;

public sealed class CodigosProductosCortosTests
{
    private const string Base="20261124033700_CierreAperturaConcurrente";
    internal const string Antiguo="PRO-1ED12D5AF2FB4CE08CB5C1B8E82011B8";
    private static ResellManagerDbContext Abrir(string ruta)=>new(new DbContextOptionsBuilder<ResellManagerDbContext>()
        .UseSqlite("Data Source="+ruta+";Pooling=False;Default Timeout=10").Options);
    private static string Ruta()=>Path.Combine(Path.GetTempPath(),"codigos-"+Guid.NewGuid().ToString("N")+".db");

    internal static async Task CrearAnteriorAsync(string ruta,bool colisiones=false)
    {
        await using var db=Abrir(ruta);
        await db.GetService<IMigrator>().MigrateAsync(Base);
        var categoria=new Categoria{Nombre="Etiquetas sintéticas"};
        var p=new Producto{Id=1,Categoria=categoria,CodigoInterno=colisiones?"PRO-000002":Antiguo,CodigoBarras="3574660239843",Nombre="Camisa sintética",Color="Azul",Talla="M",PrecioSugerido=150};
        var otro=new Producto{Id=2,Categoria=categoria,CodigoInterno="CAM-ANTIGUA",CodigoBarras=colisiones?"PRO-000001":"7401234567890",Nombre="Fragancia sintética",ContenidoMl=100,PrecioSugerido=0};
        var cliente=new Cliente{Nombres="Cliente sintético",Telefono="55551234"};
        var compra=new Compra{CodigoInterno="COM-HISTORICA",FechaCompra=new(2026,11,1),Origen=OrigenCompra.CompraLocal,Proveedor=new(){Nombre="Proveedor sintético"},Total=120,TotalMonedaOrigen=120};
        var detalle=new DetalleCompra{Compra=compra,Producto=p,Cantidad=2,CostoUnitario=60,CostoUnitarioMonedaOrigen=60};
        var vendida=new UnidadInventario{Producto=p,DetalleCompra=detalle,CodigoInterno="UNIDAD-HISTORICA-1",Costo=60,Estado=EstadoUnidadInventario.Vendida,FechaIngreso=new(2026,11,1)};
        var disponible=new UnidadInventario{Producto=p,DetalleCompra=detalle,CodigoInterno="UNIDAD-HISTORICA-2",Costo=60,Estado=EstadoUnidadInventario.Disponible,FechaIngreso=new(2026,11,1)};
        var pedido=new Pedido{Cliente=cliente,TipoPedido=TipoPedido.VentaDirecta,CanalVenta=CanalVenta.Presencial,CodigoInterno="PED-HISTORICO",Estado=EstadoPedido.Completado,Fecha=new(2026,11,2)};
        pedido.Detalles.Add(new(){Producto=p,Cantidad=1,PrecioUnitario=150});
        var venta=new Venta{Pedido=pedido,CodigoInterno="VEN-HISTORICA",Fecha=new(2026,11,2),Estado=EstadoVenta.Registrada};
        var linea=new DetalleVenta{Venta=venta,Producto=p,UnidadInventario=vendida,CostoUnitario=60,PrecioFinal=150};
        var grupo=new GrupoVariantes{Id=Guid.NewGuid(),Nombre="Grupo sintético"};
        var lote=new LoteEtiquetas{Id=Guid.NewGuid(),UsuarioId="qa",CreadoUtc=new(2026,11,1,12,0,0,DateTimeKind.Utc),
            ContenidoJson=JsonSerializer.Serialize(new{Perfil=new ResellManager.Application.Interfaces.PerfilEtiquetas(),Filas=new[]{new ResellManager.Application.Interfaces.FilaEtiquetaDto(1,p.Nombre,p.CodigoInterno,150,3,"Azul · M")}})};
        await using var historico = new ResellManagerDbContext(new DbContextOptionsBuilder<ResellManagerDbContext>()
            .UseSqlite("Data Source="+ruta+";Pooling=False").ReplaceService<IModelCustomizer, ModeloAnterior>().Options);
        historico.AddRange(p,otro,disponible,linea,new Pago{Cliente=cliente,Fecha=new(2026,11,2),Monto=10,MetodoPago=MetodoPago.Efectivo},
            new ProductoImagen{Id=Guid.NewGuid(),Producto=p,RutaRelativa="productos/1/foto-historica.webp",Orden=0},
            new VinculoVariante{Producto=p,Grupo=grupo,Firma="AZUL",AtributosJson="{\"Aroma\":\"Lavanda\"}"},
            new VinculoVariante{Producto=otro,Grupo=grupo,Firma="OTRA",AtributosJson="{}"},lote,
            new ComandoFinanciero{Clave="documento-historico",Huella="histórica",Resultado=JsonSerializer.Serialize(new{ProductoId=1,CodigoOriginal=p.CodigoInterno}),UsuarioId="qa",RegistradoUtc=new(2026,11,1,12,0,0,DateTimeKind.Utc)});
        await historico.SaveChangesAsync();
    }

    [Fact]
    public async Task Migracion_SobreCopia_ConservaIdsNegocioLotesYMapeo_SeAplicaUnaVez()
    {
        var original=Ruta();var copia=Ruta();
        try
        {
            await CrearAnteriorAsync(original);
            var qa=Environment.GetEnvironmentVariable("ETIQUETAS_QA_DIRECTORY");
            if(!string.IsNullOrWhiteSpace(qa))
            {
                Directory.CreateDirectory(qa);File.Copy(original,Path.Combine(qa,"anterior.db"),true);
                await using var fixture=Abrir(original);
                var idLote=await fixture.LotesEtiquetas.Select(x=>x.Id).SingleAsync();
                await File.WriteAllTextAsync(Path.Combine(qa,"fixture.json"),JsonSerializer.Serialize(new{LoteAnterior=idLote,CodigoAnterior=Antiguo}));
            }
            var hash=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(original)));
            await using(var fuente=Abrir(original))
            {
                await fuente.Database.OpenConnectionAsync();
                using var destino=new SqliteConnection("Data Source="+copia);await destino.OpenAsync();
                ((SqliteConnection)fuente.Database.GetDbConnection()).BackupDatabase(destino);
            }
            await using var db=Abrir(copia);var antes=await HuellaNegocioAsync(db);
            var lote=await db.LotesEtiquetas.AsNoTracking().SingleAsync();var json=lote.ContenidoJson;
            await db.Database.MigrateAsync();db.ChangeTracker.Clear();
            Assert.Equal(antes,await HuellaNegocioAsync(db));
            Assert.Equal(new[]{1,2},await db.Productos.OrderBy(x=>x.Id).Select(x=>x.Id).ToArrayAsync());
            Assert.Equal(new[]{"PRO-000001","PRO-000002"},await db.Productos.OrderBy(x=>x.Id).Select(x=>x.CodigoInterno).ToArrayAsync());
            var mapa=await db.CodigosAnterioresProducto.AsNoTracking().OrderBy(x=>x.ProductoId).ToArrayAsync();
            Assert.Equal(2,mapa.Length);Assert.Equal(Antiguo,mapa[0].CodigoAnterior);Assert.Equal("PRO-000001",mapa[0].CodigoNuevo);
            Assert.Equal(json,(await db.LotesEtiquetas.SingleAsync()).ContenidoJson);
            var consulta=new ProductoService(db);
            foreach(var codigo in new[]{Antiguo,"PRO-000001","3574660239843"})Assert.Equal(1,(await consulta.ObtenerPorCodigoBarrasAsync(codigo))!.Id);
            Assert.Equal(1,Assert.Single(await consulta.BuscarAsync(Antiguo)).Id);
            var aliasAntes=JsonSerializer.Serialize(mapa);await db.Database.MigrateAsync();
            Assert.Equal(aliasAntes,JsonSerializer.Serialize(await db.CodigosAnterioresProducto.AsNoTracking().OrderBy(x=>x.ProductoId).ToArrayAsync()));
            Assert.Equal(hash,Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(original))));
            var etiquetas=new EtiquetasService(db,new FinanzasTests.Acceso(),TimeProvider.System);
            var antiguo=(await etiquetas.ObtenerAsync(lote.Id)).Value!;Assert.Equal(1,antiguo.Version);Assert.True(antiguo.Desactualizado);Assert.Equal(3,antiguo.Total);
            Assert.False((await etiquetas.ExportarAsync(lote.Id,"xlsx")).IsSuccess);
            var nuevo=await etiquetas.PrepararAsync(antiguo.Filas.Select(x=>new ResellManager.Application.Interfaces.CopiasEtiquetaInput(x.ProductoId,1)).ToArray(),new(),"actualizar-lote");
            Assert.True(nuevo.IsSuccess,nuevo.ErrorMessage);Assert.Equal(2,nuevo.Value!.Version);Assert.Equal("PRO-000001",nuevo.Value.Filas[0].Codigo);
            Assert.Equal(json,(await db.LotesEtiquetas.SingleAsync(x=>x.Id==lote.Id)).ContenidoJson);
        }
        finally{File.Delete(original);File.Delete(copia);}
    }

    [Fact]
    public async Task Migracion_ColisionesDeCodigoAnteriorYFabricante_AsignanAlternativosSinAmbiguedadNueva()
    {
        var ruta=Ruta();
        try
        {
            await CrearAnteriorAsync(ruta,true);await using var db=Abrir(ruta);await db.Database.MigrateAsync();
            var codigos=await db.Productos.OrderBy(x=>x.Id).Select(x=>x.CodigoInterno).ToArrayAsync();
            Assert.Equal(new[]{"PRO-000003","PRO-000004"},codigos);
            var servicio=new ProductoService(db);
            Assert.Equal(1,(await servicio.ObtenerPorCodigoBarrasAsync("PRO-000002"))!.Id);
            Assert.Equal(2,(await servicio.ObtenerPorCodigoBarrasAsync("PRO-000001"))!.Id);
            Assert.Equal(1,(await servicio.ObtenerPorCodigoBarrasAsync(codigos[0]))!.Id);
            Assert.Equal(2,(await servicio.ObtenerPorCodigoBarrasAsync(codigos[1]))!.Id);
        }
        finally{File.Delete(ruta);}
    }

    [Fact]
    public async Task Migracion_FalloDuranteConversion_RevierteTodo_YPermiteReintento()
    {
        var ruta=Ruta();
        try
        {
            await CrearAnteriorAsync(ruta);await using var db=Abrir(ruta);var antes=await HuellaNegocioAsync(db);
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FalloSintetico BEFORE UPDATE OF CodigoInterno ON Productos WHEN OLD.Id=2 BEGIN SELECT RAISE(ABORT,'Fallo de prueba'); END;");
            await Assert.ThrowsAsync<SqliteException>(()=>db.Database.MigrateAsync());
            Assert.Equal(antes,await HuellaNegocioAsync(db));
            Assert.DoesNotContain((await db.Database.GetAppliedMigrationsAsync()),x=>x.EndsWith("_CodigosProductosCortos"));
            Assert.Equal(Antiguo,await db.Productos.Where(x=>x.Id==1).Select(x=>x.CodigoInterno).SingleAsync());
            using(var comando=db.Database.GetDbConnection().CreateCommand())
            {
                await db.Database.OpenConnectionAsync();comando.CommandText="SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='CodigosAnterioresProducto'";
                Assert.Equal(0L,(long)(await comando.ExecuteScalarAsync())!);
            }
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER FalloSintetico;");await db.Database.MigrateAsync();Assert.Equal(2,await db.CodigosAnterioresProducto.CountAsync());
        }
        finally{File.Delete(ruta);}
    }

    [Fact]
    public async Task Migracion_PersisteProteccionDeInmutabilidadYColisionesEnSqlite()
    {
        var ruta=Ruta();
        try
        {
            await CrearAnteriorAsync(ruta);await using var db=Abrir(ruta);await db.Database.MigrateAsync();
            await Assert.ThrowsAsync<SqliteException>(()=>db.Database.ExecuteSqlRawAsync("UPDATE Productos SET CodigoInterno='PRO-999999' WHERE Id=1"));
            await Assert.ThrowsAsync<SqliteException>(()=>db.Database.ExecuteSqlRawAsync("UPDATE Productos SET CodigoBarras='PRO-000001' WHERE Id=2"));
            await Assert.ThrowsAsync<SqliteException>(()=>db.Database.ExecuteSqlRawAsync("DELETE FROM CodigosAnterioresProducto"));
            var p=await db.Productos.SingleAsync(x=>x.Id==1);p.CodigoInterno="PRO-123456";
            await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
        }
        finally{File.Delete(ruta);}
    }

    [Fact]
    public async Task CodigoNuevo_UsaId_AumentaDigitosYNoSeEdita()
    {
        await using var t=await TestDatabase.CreateAsync();var s=new ProductoService(t.Db);
        var r=await s.CrearAsync(new(null,"Producto corto",null,null,null,null,null,150,t.Categoria.Id));Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(CodigosInternos.CrearCodigoProducto(r.Value!.Id),r.Value.CodigoInterno);
        Assert.Equal("PRO-1000000",CodigosInternos.CrearCodigoProducto(1000000));
        var p=await t.Db.Productos.FindAsync(r.Value.Id);p!.CodigoInterno="PRO-999999";
        await Assert.ThrowsAsync<InvalidOperationException>(()=>t.Db.SaveChangesAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CodigoNuevo_NoSeApropiaDeBarcodeNiAliasExistente(bool alias)
    {
        await using var t=await TestDatabase.CreateAsync();
        if(alias)t.Db.CodigosAnterioresProducto.Add(new(){CodigoAnterior="PRO-000002",CodigoNuevo=t.Producto.CodigoInterno,ProductoId=t.Producto.Id,Migracion="escenario",RegistradoUtc=DateTime.UtcNow});
        else t.Producto.CodigoBarras="PRO-000002";
        await t.Db.SaveChangesAsync();var s=new ProductoService(t.Db);
        var r=await s.CrearAsync(new(null,"Producto sin colisión",null,null,null,null,null,150,t.Categoria.Id));Assert.True(r.IsSuccess,r.ErrorMessage);
        Assert.Equal(2,r.Value!.Id);Assert.Equal("PRO-000003",r.Value.CodigoInterno);
        Assert.Equal(t.Producto.Id,(await s.ObtenerPorCodigoBarrasAsync("PRO-000002"))!.Id);
        Assert.False((await s.EditarAsync(t.Producto.Id,new("PRO-000003",t.Producto.Nombre,null,null,null,null,null,100,t.Categoria.Id))).IsSuccess);
    }

    [Fact]
    public async Task ReferenciaAnteriorAmbigua_SeConservaSinSeleccionarOtroProducto()
    {
        var ruta=Ruta();
        try
        {
            await CrearAnteriorAsync(ruta);await using var db=Abrir(ruta);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Productos SET CodigoBarras={Antiguo} WHERE Id=2");
            await db.Database.MigrateAsync();
            var servicio=new ProductoService(db);
            var error=await Assert.ThrowsAsync<InvalidOperationException>(()=>servicio.ObtenerPorCodigoBarrasAsync(Antiguo));
            Assert.Contains("ambiguo",error.Message);
            Assert.Equal(1,(await servicio.ObtenerPorCodigoBarrasAsync("PRO-000001"))!.Id);
            Assert.Equal(2,(await servicio.ObtenerPorCodigoBarrasAsync("PRO-000002"))!.Id);
            Assert.Equal(2,await db.UnidadesInventario.CountAsync());
        }
        finally{File.Delete(ruta);}
    }

    internal static async Task<string> HuellaNegocioAsync(ResellManagerDbContext db)
    {
        // Compara los campos del contrato histórico; GestiónProductos prueba aparte las columnas y tabla aditivas.
        await db.Database.OpenConnectionAsync();var conexion=db.Database.GetDbConnection();var resultado=new StringBuilder();
        using var listar=conexion.CreateCommand();listar.CommandText="SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' AND name NOT IN ('CodigosAnterioresProducto','CodigosProductosRetirados','__EFMigrationsHistory','__EFMigrationsLock') ORDER BY name";
        var tablas=new List<string>();using(var lector=await listar.ExecuteReaderAsync())while(await lector.ReadAsync())tablas.Add(lector.GetString(0));
        foreach(var tabla in tablas)
        {
            using var esquema=conexion.CreateCommand();esquema.CommandText="PRAGMA table_info(\""+tabla+"\")";var columnas=new List<string>();
            using(var lector=await esquema.ExecuteReaderAsync())while(await lector.ReadAsync())if((tabla!="Categorias"||lector.GetString(1)!="TipoProducto") && (tabla!="Productos" || lector.GetString(1) is not ("CodigoInterno" or "Archivado" or "Version" or "EsCalzado" or "TipoTalla" or "TallaHombre" or "TallaMujer")))columnas.Add('"'+lector.GetString(1)+'"');
            using var consulta=conexion.CreateCommand();consulta.CommandText="SELECT "+string.Join(',',columnas)+" FROM \""+tabla+'"';var filas=new List<string>();
            using(var lector=await consulta.ExecuteReaderAsync())while(await lector.ReadAsync())filas.Add(string.Join("|",Enumerable.Range(0,lector.FieldCount).Select(i=>lector.IsDBNull(i)?"<NULL>":Convert.ToString(lector.GetValue(i),System.Globalization.CultureInfo.InvariantCulture))));
            resultado.Append(tabla).Append('\n').AppendJoin('\n',filas.Order(StringComparer.Ordinal)).Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(resultado.ToString())));
    }
    private sealed class ModeloAnterior(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);
            modelBuilder.Entity<Producto>().Ignore(x => x.Archivado).Ignore(x => x.Version).Ignore(x => x.EsCalzado).Ignore(x => x.TipoTalla).Ignore(x => x.TallaHombre).Ignore(x => x.TallaMujer);
            modelBuilder.Ignore<CodigoProductoRetirado>();
            modelBuilder.Entity<Categoria>().Ignore(x=>x.TipoProducto);
        }
    }
}
