using Auth.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace Auth.Api.Migrations;
[DbContext(typeof(ApplicationDbContext))]
public sealed class ApplicationDbContextModelSnapshot:ModelSnapshot {protected override void BuildModel(ModelBuilder b)=>IdentityInitialModel.Build(b);}
