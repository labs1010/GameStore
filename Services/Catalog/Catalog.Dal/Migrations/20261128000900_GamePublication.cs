using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace Catalog.Dal.Migrations;
[DbContext(typeof(AppDbContext)),Migration("20261128000900_GamePublication")]
public sealed class GamePublication:Migration {
 protected override void Up(MigrationBuilder b)=>b.AddColumn<bool>(name:"IsPublished",table:"Games",nullable:false,defaultValue:true);
 protected override void BuildTargetModel(Microsoft.EntityFrameworkCore.ModelBuilder b){InitialCreateModel.Build(b); b.Entity("Catalog.Domain.Game").Property<bool>("IsPublished").HasColumnType("bit").HasDefaultValue(true).ValueGeneratedNever();}
 protected override void Down(MigrationBuilder b)=>b.DropColumn(name:"IsPublished",table:"Games");
}
