using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ResellManager.Domain.Entities;

namespace ResellManager.Infrastructure.Persistence;

public sealed class ResellManagerDbContext(DbContextOptions<ResellManagerDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<CodigoAnteriorProducto> CodigosAnterioresProducto => Set<CodigoAnteriorProducto>();
    public DbSet<CodigoProductoRetirado> CodigosProductosRetirados => Set<CodigoProductoRetirado>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<ProductoImagen> ProductoImagenes => Set<ProductoImagen>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Compra> Compras => Set<Compra>();
    public DbSet<DetalleCompra> DetallesCompra => Set<DetalleCompra>();
    public DbSet<ComprobanteCompra> ComprobantesCompra => Set<ComprobanteCompra>();
    public DbSet<UnidadInventario> UnidadesInventario => Set<UnidadInventario>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<DetallePedido> DetallesPedido => Set<DetallePedido>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();
    public DbSet<CobroVenta> CobrosVenta => Set<CobroVenta>();
    public DbSet<AnulacionCF> AnulacionesCF => Set<AnulacionCF>();
    public DbSet<DevolucionDineroCF> DevolucionesDineroCF => Set<DevolucionDineroCF>();
    public DbSet<RecepcionDevolucionCF> RecepcionesDevolucionCF => Set<RecepcionDevolucionCF>();
    public DbSet<GrupoVariantes> GruposVariantes => Set<GrupoVariantes>();
    public DbSet<VinculoVariante> VinculosVariantes => Set<VinculoVariante>();
    public DbSet<CambioPrecioProducto> CambiosPrecioProducto => Set<CambioPrecioProducto>();
    public DbSet<LoteEtiquetas> LotesEtiquetas => Set<LoteEtiquetas>();
    public DbSet<NotaCosto> NotasCosto => Set<NotaCosto>();
    public DbSet<CorreccionDetalleCosto> CorreccionesDetalleCosto => Set<CorreccionDetalleCosto>();
    public DbSet<MigracionCostosHistoricos> MigracionesCostosHistoricos => Set<MigracionCostosHistoricos>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<MovimientoCuenta> MovimientosCuenta => Set<MovimientoCuenta>();
    public DbSet<AperturaCartera> AperturasCartera => Set<AperturaCartera>();
    public DbSet<ComandoFinanciero> ComandosFinancieros => Set<ComandoFinanciero>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => SaveChangesAsync(true, cancellationToken);
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ValidarTallas();
        ValidarProductosActivos();
        PrepararVersiones();
        ValidarHistorial();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
    public override int SaveChanges() => SaveChanges(true);
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidarTallas();
        ValidarProductosActivos();
        PrepararVersiones();
        ValidarHistorial();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void ValidarTallas()
    {
        if (Model.FindEntityType(typeof(Categoria))!.FindProperty(nameof(Categoria.TipoProducto)) is null) return;
        ChangeTracker.DetectChanges();
        foreach (var e in ChangeTracker.Entries<Producto>().Where(e => e.State == EntityState.Added || e.State == EntityState.Modified &&
            new[] { nameof(Producto.CategoriaId),nameof(Producto.TipoTalla),nameof(Producto.Talla),nameof(Producto.TallaHombre),nameof(Producto.TallaMujer) }.Any(n=>e.Property(n).IsModified)))
        {
            var p=e.Entity;
            var categoria=Categorias.AsNoTracking().Where(c=>c.Id==p.CategoriaId).Select(c=>new { c.TipoProducto, Padre=c.CategoriaPadre==null?ResellManager.Domain.Enums.TipoProductoCategoria.General:c.CategoriaPadre.TipoProducto }).FirstOrDefault();
            var esCalzado=categoria is not null ? categoria.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado||categoria.Padre==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado : p.Categoria?.TipoProducto==ResellManager.Domain.Enums.TipoProductoCategoria.Calzado;
            var input=new ResellManager.Application.DTOs.ProductoInput(p.CodigoBarras,p.Nombre,p.Descripcion,p.Marca,p.Modelo,p.Color,p.Talla,p.PrecioSugerido,p.CategoriaId)
            { EsCalzado=esCalzado,TipoTalla=p.TipoTalla,TallaHombre=p.TallaHombre?.ToString(System.Globalization.CultureInfo.InvariantCulture),TallaMujer=p.TallaMujer?.ToString(System.Globalization.CultureInfo.InvariantCulture) };
            if (ResellManager.Application.Common.TallasCalzado.Validar(input) is {} error) throw new InvalidOperationException(error);
        }
    }

    private void ValidarProductosActivos()
    {
        if (Model.FindEntityType(typeof(Producto))!.FindProperty(nameof(Producto.Archivado)) is null) return;
        ChangeTracker.DetectChanges();
        var ids = new HashSet<int>();
        foreach (var e in ChangeTracker.Entries())
        {
            if (e.State == EntityState.Added)
            {
                switch (e.Entity)
                {
                    case DetalleCompra d: ids.Add(d.ProductoId); break;
                    case DetallePedido d: ids.Add(d.ProductoId); break;
                    case DetalleVenta d when d.ProductoId.HasValue: ids.Add(d.ProductoId.Value); break;
                    case UnidadInventario u: ids.Add(u.ProductoId); break;
                    case VinculoVariante v: ids.Add(v.ProductoId); break;
                }
            }
            if (e.Entity is UnidadInventario unidad && e.State == EntityState.Modified
                && e.Property(nameof(UnidadInventario.DetallePedidoReservaId)).IsModified && unidad.DetallePedidoReservaId.HasValue)
                ids.Add(unidad.ProductoId);
        }
        if (ids.Count > 0 && Productos.AsNoTracking().Any(x => ids.Contains(x.Id) && x.Archivado))
            throw new InvalidOperationException("No se permiten operaciones nuevas sobre productos archivados. Restaura el producto primero.");
    }

    private void PrepararVersiones()
    {
        ChangeTracker.DetectChanges();
        var fotografias = ChangeTracker.Entries<ProductoImagen>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity.ProductoId).ToHashSet();
        foreach (var e in ChangeTracker.Entries<Producto>())
            if (e.State == EntityState.Modified || (e.State == EntityState.Unchanged && fotografias.Contains(e.Entity.Id)))
                e.Entity.Version = checked(e.Entity.Version + 1);
    }

    private void ValidarHistorial()
    {
        foreach (var e in ChangeTracker.Entries())
        {
            if (e.Entity is Producto && e.State == EntityState.Modified
                && e.Property(nameof(Producto.CodigoInterno)).IsModified)
                throw new InvalidOperationException("El código interno asignado al producto es inmutable.");
            if (e.Entity is CodigoAnteriorProducto or CodigoProductoRetirado && e.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("El mapeo de códigos anteriores es inmutable.");
            if (e.Entity is MovimientoCuenta or ComandoFinanciero or CobroVenta or DevolucionDineroCF or RecepcionDevolucionCF or CambioPrecioProducto or NotaCosto or CorreccionDetalleCosto or MigracionCostosHistoricos
                && e.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("El historial financiero es inmutable.");
            if (e.Entity is AperturaCartera && e.State is EntityState.Modified or EntityState.Deleted
                && e.OriginalValues.GetValue<DateTime?>(nameof(AperturaCartera.ConfirmadaUtc)) is not null)
                throw new InvalidOperationException("La apertura confirmada no puede modificarse.");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ResellManagerDbContext).Assembly);
    }
}
