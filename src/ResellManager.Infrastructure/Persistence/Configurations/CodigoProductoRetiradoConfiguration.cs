using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResellManager.Domain.Entities;

namespace ResellManager.Infrastructure.Persistence.Configurations;

internal sealed class CodigoProductoRetiradoConfiguration : IEntityTypeConfiguration<CodigoProductoRetirado>
{
    public void Configure(EntityTypeBuilder<CodigoProductoRetirado> b)
    {
        b.HasKey(x => x.Codigo);
        b.Property(x => x.Codigo).HasMaxLength(50);
    }
}
