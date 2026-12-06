using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ResellManager.Application.Interfaces;
using ResellManager.Domain.Entities;
using ResellManager.Domain.Enums;
using ResellManager.Infrastructure.Persistence;
using ResellManager.Infrastructure.Services;
using ResellManager.Infrastructure.Storage;

namespace ResellManager.Tests;

public sealed class ProductoGestionIntegridadTests
{
    private static ResellManagerDbContext Abrir(string ruta) => new(new DbContextOptionsBuilder<ResellManagerDbContext>()
        .UseSqlite("Data Source="+ruta+";Pooling=False;Default Timeout=10").Options);
    private static ProductoGestionService Gestion(ResellManagerDbContext db, string ruta) => new(db, new FinanzasTests.Acceso(false), TimeProvider.System,
        new AlmacenamientoImagenesProductoLocal(Options.Create(new AlmacenamientoImagenesProductoOptions { DirectorioBase = ruta }), NullLogger<AlmacenamientoImagenesProductoLocal>.Instance), NullLogger<ProductoGestionService>.Instance);

    [Fact]
    public async Task Migracion_Aditiva_ExistentesActivos_FK_Archivar_Restaurar_IdentificadoresRetirados()
    {
        var ruta = Path.Combine(Path.GetTempPath(), "gestion-migracion-"+Guid.NewGuid().ToString("N")+".db");
        try
        {
            await using var db = Abrir(ruta);
            await db.GetService<IMigrator>().MigrateAsync("20261130032356_CodigosProductosCortos");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO Categorias(Id,Nombre) VALUES (1,'Sintética');
                INSERT INTO Productos(Id,CodigoInterno,Nombre,CategoriaId,PrecioSugerido) VALUES (1,'PRO-000001','Anterior',1,'0.0'),(2,'PRO-000002','Otro',1,'35.50');
                """);
            var sql = db.GetService<IMigrator>().GenerateScript("20261130032356_CodigosProductosCortos");
            Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("DELETE FROM", sql, StringComparison.OrdinalIgnoreCase);
            await db.Database.MigrateAsync(); await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.All(await db.Productos.AsNoTracking().ToListAsync(), p => { Assert.False(p.Archivado); Assert.Equal(0,p.Version); });
            Assert.Equal(35.50m,await db.Productos.Where(p=>p.Id==2).Select(p=>p.PrecioSugerido).SingleAsync());
            var s = Gestion(db, ruta+"-files");
            Assert.True((await s.AplicarAsync([new(1,0)],AccionProducto.Archivar,null,null,"archivo-migrado")).IsSuccess);
            Assert.Empty((await new ProductoService(db).BuscarAsync("Anterior")));
            foreach (var tabla in new[] { "DetallesCompra", "DetallesPedido", "DetallesVenta", "UnidadesInventario", "VinculosVariantes" })
            {
                using var cmd = db.Database.GetDbConnection().CreateCommand();
                cmd.CommandText = "INSERT INTO \""+tabla+"\" (ProductoId) VALUES (1)";
                await db.Database.OpenConnectionAsync();
                var ex = await Assert.ThrowsAsync<SqliteException>(() => cmd.ExecuteNonQueryAsync());
                Assert.Contains("Producto archivado",ex.Message);
                await db.Database.CloseConnectionAsync();
            }
            Assert.True((await s.AplicarAsync([new(1,1)],AccionProducto.Restaurar,null,null,"restaurar-migrado")).IsSuccess);
            Assert.True((await s.AplicarAsync([new(1,2)],AccionProducto.Eliminar,null,null,"eliminar-migrado")).IsSuccess);
            Assert.Equal("PRO-000001",(await db.CodigosProductosRetirados.SingleAsync()).Codigo);
            var colision = await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync("INSERT INTO Productos(Id,CodigoInterno,Nombre,CategoriaId,PrecioSugerido) VALUES (3,'PRO-000001','Colisión',1,0)"));
            Assert.Contains("Identificador retirado",colision.Message);
            await Assert.ThrowsAsync<SqliteException>(()=>db.Database.ExecuteSqlRawAsync("DELETE FROM CodigosProductosRetirados"));
            using var fk = db.Database.GetDbConnection().CreateCommand(); fk.CommandText = "PRAGMA foreign_key_check";
            await db.Database.OpenConnectionAsync(); using var reader = await fk.ExecuteReaderAsync(); Assert.False(await reader.ReadAsync());
        }
        finally { File.Delete(ruta); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConexionesIndependientes_ReintentoYConflicto_NoPierdenPrecioNiDuplicanAuditoria(bool mismaClave)
    {
        var ruta = Path.Combine(Path.GetTempPath(), "gestion-concurrente-"+Guid.NewGuid().ToString("N")+".db");
        try
        {
            await using (var db = Abrir(ruta))
            {
                await db.Database.MigrateAsync();
                db.Productos.Add(new() { CodigoInterno="PRO-000001", Nombre="Concurrencia sintética", Categoria=new(){Nombre="Prueba"}, PrecioSugerido=10 });
                await db.SaveChangesAsync();
            }
            async Task<bool> Guardar(string clave)
            {
                await using var db = Abrir(ruta);
                return (await Gestion(db,ruta+"-files").AplicarAsync([new(1,0)],AccionProducto.Precio,20,null,clave)).IsSuccess;
            }
            var resultados = await Task.WhenAll(Task.Run(()=>Guardar("comando-a")),Task.Run(()=>Guardar(mismaClave?"comando-a":"comando-b")));
            Assert.Equal(mismaClave?2:1,resultados.Count(x=>x));
            await using var verificacion = Abrir(ruta);
            Assert.Single(await verificacion.CambiosPrecioProducto.ToListAsync());
            var p = await verificacion.Productos.SingleAsync(); Assert.Equal(20,p.PrecioSugerido); Assert.Equal(1,p.Version);
        }
        finally { File.Delete(ruta); }
    }

    [Fact]
    public async Task HistorialFinanciero_PrecioYArchivo_NoAlteranSnapshotsSaldosNiCancelacionValida()
    {
        await using var t = await TestDatabase.CreateAsync();
        var s = Gestion(t.Db,Path.Combine(Path.GetTempPath(),"gestion-sin-fotos"));
        var unidad = await t.CrearUnidadDisponibleAsync("COM-FIN");
        var pedido = await t.CrearPedidoAsync(TipoPedido.Apartado,"PED-FIN");
        var venta = await new VentaService(t.Db).RegistrarDesdePedidoAsync(new(pedido.Id,"VEN-FIN",new(2026,12,5),null,[new(unidad.Id,null,null,100,null)]));
        Assert.True(venta.IsSuccess,venta.ErrorMessage);
        unidad = await t.Db.UnidadesInventario.SingleAsync(); unidad.Estado=EstadoUnidadInventario.Entregada; await t.Db.SaveChangesAsync();
        var saldo = (await new ClienteService(t.Db).ObtenerSaldoAsync(t.Cliente.Id)).Value;
        var costo = await t.Db.DetallesVenta.Select(x=>x.CostoUnitario).SingleAsync();
        var revision = await s.RevisarAsync([t.Producto.Id],AccionProducto.Precio); var p=revision.Value!.Single().Producto;
        Assert.True((await s.AplicarAsync([new(p.Id,p.Version)],AccionProducto.Precio,250,null,"precio-fin")).IsSuccess);
        p=(await new ProductoService(t.Db).ObtenerPorIdAsync(p.Id)).Value!;
        Assert.True((await s.AplicarAsync([new(p.Id,p.Version)],AccionProducto.Archivar,null,null,"archivar-fin")).IsSuccess);
        Assert.Equal(saldo,(await new ClienteService(t.Db).ObtenerSaldoAsync(t.Cliente.Id)).Value);
        Assert.Equal(100,await t.Db.DetallesVenta.Select(x=>x.PrecioFinal).SingleAsync());
        Assert.Equal(costo,await t.Db.DetallesVenta.Select(x=>x.CostoUnitario).SingleAsync());
        Assert.Equal(100,await t.Db.DetallesPedido.Select(x=>x.PrecioUnitario).SingleAsync());
        Assert.Single((await new ClienteService(t.Db).ObtenerHistorialAsync(t.Cliente.Id)).Value!.Ventas);
        // La entrega sigue exigiendo devolución; archivar no permite saltar esa regla histórica.
        Assert.False((await new VentaService(t.Db).CancelarAsync(venta.Value!.Id)).IsSuccess);
    }
    [Fact]
    public async Task Archivo_CancelacionHistoricaValida_ConservaDetalles_YNoPermiteNuevaVenta()
    {
        await using var t=await TestDatabase.CreateAsync(); var s=Gestion(t.Db,Path.Combine(Path.GetTempPath(),"gestion-catalogo-sin-fotos"));
        var pedido=await t.CrearPedidoAsync(TipoPedido.Catalogo,"PED-CATALOGOHIST");
        var ventas=new VentaService(t.Db);
        var venta=await ventas.RegistrarDesdePedidoAsync(new(pedido.Id,"VEN-CATALOGOHIST",new(2026,12,5),null,[new(null,t.Producto.Id,40,100,null)]));
        Assert.True(venta.IsSuccess,venta.ErrorMessage);
        var p=(await new ProductoService(t.Db).ObtenerPorIdAsync(t.Producto.Id)).Value!;
        Assert.True((await s.AplicarAsync([new(p.Id,p.Version)],AccionProducto.Archivar,null,null,"archivar-catalogohist")).IsSuccess);
        Assert.True((await ventas.CancelarAsync(venta.Value!.Id)).IsSuccess);
        Assert.Single(await t.Db.DetallesVenta.ToListAsync()); Assert.Equal(EstadoVenta.Cancelada,await t.Db.Ventas.Select(x=>x.Estado).SingleAsync());
        Assert.Equal(0,(await new ClienteService(t.Db).ObtenerSaldoAsync(t.Cliente.Id)).Value);
        Assert.False((await ventas.RegistrarDesdePedidoAsync(new(pedido.Id,"VEN-NUEVA-ARCHIVADO",new(2026,12,5),null,[new(null,p.Id,40,100,null)]))).IsSuccess);
        Assert.True(await t.Db.Productos.Where(x=>x.Id==p.Id).Select(x=>x.Archivado).SingleAsync());
    }
}
