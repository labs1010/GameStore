using Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace Catalog.Dal.Configurations;
internal static class AuditConfiguration
{
    internal static void Configure<T>(EntityTypeBuilder<T> b) where T : AuditedEntity
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).UseIdentityColumn();
        b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.UpdatedAt).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()");
        b.Property(x => x.CreatedBy).IsRequired().HasMaxLength(100).HasDefaultValueSql("SUSER_SNAME()");
        b.Property(x => x.UpdatedBy).IsRequired().HasMaxLength(100).HasDefaultValueSql("SUSER_SNAME()");
        b.Property(x => x.IsDeleted).HasDefaultValue(false);
        b.Property(x => x.RowVersion).IsRowVersion().IsRequired();
    }
}
