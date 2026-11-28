using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace Catalog.Dal.Migrations;
[DbContext(typeof(AppDbContext))]
public sealed class AppDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) { InitialCreateModel.Build(modelBuilder); modelBuilder.Entity("Catalog.Domain.Game").Property<bool>("IsPublished").HasColumnType("bit").HasDefaultValue(true).ValueGeneratedNever(); modelBuilder.Entity("Catalog.Domain.Game").Property<decimal>("Price").HasColumnType("decimal(18,2)"); }
}
