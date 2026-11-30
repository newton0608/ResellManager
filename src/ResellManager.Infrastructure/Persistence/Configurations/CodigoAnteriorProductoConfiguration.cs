using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResellManager.Domain.Entities;

namespace ResellManager.Infrastructure.Persistence.Configurations;

internal sealed class CodigoAnteriorProductoConfiguration : IEntityTypeConfiguration<CodigoAnteriorProducto>
{
    public void Configure(EntityTypeBuilder<CodigoAnteriorProducto> b)
    {
        b.ToTable("CodigosAnterioresProducto");
        b.HasKey(x => x.CodigoAnterior);
        b.Property(x => x.CodigoAnterior).HasMaxLength(50);
        b.Property(x => x.CodigoNuevo).IsRequired().HasMaxLength(50);
        b.Property(x => x.Migracion).IsRequired().HasMaxLength(150);
        b.HasIndex(x => x.ProductoId);
        b.HasOne(x => x.Producto).WithMany().HasForeignKey(x => x.ProductoId).OnDelete(DeleteBehavior.Restrict);
    }
}
