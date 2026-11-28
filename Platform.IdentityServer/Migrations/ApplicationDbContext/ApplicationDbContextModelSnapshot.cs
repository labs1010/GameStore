using Platform.IdentityServer.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace Platform.IdentityServer.Migrations.Application;
[DbContext(typeof(ApplicationDbContext))]
public sealed class ApplicationDbContextModelSnapshot:ModelSnapshot {protected override void BuildModel(ModelBuilder b)=>IdentityInitialModel.Build(b);}
