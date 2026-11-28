using System.Data.Common;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Catalog.Bll;
using Catalog.Bll.Specifications;
using Catalog.Dal;
using Catalog.Dal.Repositories;
using Catalog.Dal.Seeding;
using Catalog.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace Catalog.Tests;
public sealed class CatalogSqlFactAttribute : FactAttribute
{
    public CatalogSqlFactAttribute()
    { if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GAMESTORE_CATALOG_TEST_SQL"))) Skip="Run scripts/Test-Lab03Sql.ps1 for real SQL Server tests."; }
}
public sealed class SqlIntegrationTests
{
    private sealed class Counter : DbCommandInterceptor
    {
        public int Reads { get; set; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,CommandEventData eventData,InterceptionResult<DbDataReader> result,CancellationToken cancellationToken=default)
        { Reads++; return base.ReaderExecutingAsync(command,eventData,result,cancellationToken); }
    }
    private static AppDbContext Open(string connection,Counter? counter=null)
    { var opts=new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection); if(counter is not null) opts.AddInterceptors(counter); return new(opts.Options); }
    private static async Task WithDatabase(Func<string,Task> action,bool legacy=false)
    {
        var admin=new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GAMESTORE_CATALOG_TEST_SQL"));
        if(admin.InitialCatalog != "master") throw new InvalidOperationException("Use an administrator connection to master; tests create their own unique database.");
        var name="GameStoreCatalog_Lab03Test_"+Guid.NewGuid().ToString("N");
        var test=new SqlConnectionStringBuilder(admin.ConnectionString) { InitialCatalog=name };
        try
        {
            if(legacy)
            {
                await using var sql=new SqlConnection(admin.ConnectionString); await sql.OpenAsync();
                foreach(var file in new[]{"legacy-schema.sql","legacy-seed.sql"})
                foreach(var batch in Regex.Split((await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory,file))).Replace("GameStoreCatalog",name),@"(?im)^\s*GO\s*$"))
                { if(string.IsNullOrWhiteSpace(batch)) continue; await using var cmd=new SqlCommand(batch,sql); await cmd.ExecuteNonQueryAsync(); }
            }
            await action(test.ConnectionString);
        }
        finally
        {
            SqlConnection.ClearAllPools(); await using var sql=new SqlConnection(admin.ConnectionString); await sql.OpenAsync();
            // Only the unique database created for this test is removed; never GameStoreCatalog.
            await using var cmd=new SqlCommand($"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END",sql); await cmd.ExecuteNonQueryAsync();
        }
    }
    [CatalogSqlFact] public Task CleanDatabaseAndQueries() => WithDatabase(async cs =>
    {
        var counter=new Counter(); await using var db=Open(cs,counter);
        await db.Database.MigrateAsync(); await DbInitializer.SeedAsync(db); await DbInitializer.SeedAsync(db);
        Assert.Equal(10,await db.Games.CountAsync()); Assert.Equal(10,await db.GameDetails.CountAsync()); Assert.Equal(12,await db.GameGenres.CountAsync());
        Assert.Single(await db.Database.GetAppliedMigrationsAsync());
        var uow=new UnitOfWork(db); counter.Reads=0;
        var game=await uow.Games.GetWithDetailsAsync(1); Assert.Equal(2,game!.GameGenres.Count); Assert.NotNull(game.GameDetail); Assert.Equal(1,counter.Reads);
        counter.Reads=0; var genre=await uow.Genres.GetWithGamesAsync(1); Assert.Equal(3,genre!.GameGenres.Count); Assert.Equal(2,counter.Reads);
        var recent=await uow.GameGenres.GetRecentlyAddedAsync(1,new DateTime(2020,1,1)); Assert.Equal(3,recent.Count);
        var spec=new GamesFilterSpec(new() { Page=2,PageSize=5,SortBy="price",SortDir="desc" });
        Assert.Equal(10,await uow.Games.CountAsync(spec)); var page=await uow.Games.ListAsync(spec); Assert.Equal(5,page.Count); Assert.Equal(25m,page[0].Price);
        var second=new GamesByGenreSpec(1,1,20); Assert.Equal(3,(await uow.Games.ListAsync(second)).Count);
        Assert.Empty(await uow.Games.ListAsync(new GamesFilterSpec(new(){Page=3,PageSize=5}))); Assert.Empty(await uow.Games.ListAsync(new GamesFilterSpec(new(){Search="no match"})));
        Assert.Equal(2,await uow.Games.CountAsync(new GamesFilterSpec(new(){MinPrice=10,MaxPrice=15})));
    });
    [CatalogSqlFact] public Task LegacyMigrationPreservesIds() => WithDatabase(async cs =>
    {
        await using var db=Open(cs); await db.Database.MigrateAsync(); await DbInitializer.SeedAsync(db);
        var records=await db.Games.OrderBy(x=>x.Id).ToListAsync(); Assert.Equal(Enumerable.Range(1,10).Select(i=>(long)i),records.Select(x=>x.Id));
        Assert.Equal("Ashen Vale",records[0].Name); Assert.Equal("GS-1",records[0].Sku); Assert.Equal(12,await db.GameGenres.CountAsync());
    },legacy:true);
    [CatalogSqlFact] public Task ConstraintsAndConcurrency() => WithDatabase(async cs =>
    {
        await using var db=Open(cs); await db.Database.MigrateAsync(); await DbInitializer.SeedAsync(db);
        var uow=new UnitOfWork(db); var duplicate=new Game("Duplicate","GS-1",5,1,1); await uow.Games.AddAsync(duplicate);
        await Assert.ThrowsAsync<ConflictException>(()=>uow.SaveChangesAsync()); db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<SqlException>(()=>db.Database.ExecuteSqlRawAsync("UPDATE dbo.Games SET Price=0 WHERE Id=1"));
        var broken=new Game("Rollback","ROLLBACK-1",5,1,1); broken.AddGenre(99999); await uow.Games.AddAsync(broken);
        await Assert.ThrowsAsync<DbUpdateException>(()=>uow.SaveChangesAsync()); db.ChangeTracker.Clear(); Assert.False(await db.Games.AnyAsync(x=>x.Sku=="ROLLBACK-1"));
        await using var other=Open(cs); var first=await db.Games.SingleAsync(x=>x.Id==1); var second=await other.Games.SingleAsync(x=>x.Id==1);
        first.ChangePrice(51); await uow.SaveChangesAsync(); second.ChangePrice(52);
        await Assert.ThrowsAsync<ConflictException>(()=>new UnitOfWork(other).SaveChangesAsync());
    });
    [CatalogSqlFact] public Task RealApiLifecycle() => WithDatabase(async cs =>
    {
        await using(var db=Open(cs)){ await db.Database.MigrateAsync(); await DbInitializer.SeedAsync(db); }
        using var factory=new WebApplicationFactory<Program>().WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,cfg)=>cfg.AddInMemoryCollection(new Dictionary<string,string?> { ["ConnectionStrings:CatalogDb"]=cs,["Catalog:ApplyMigrations"]="false" })));
        using var client=factory.CreateClient();
        var input=new CreateGameDto { Name="Real Test",Sku="REAL-TEST",Price=15,DeveloperId=1,PublisherId=1,Description="Test",ReleaseDate=new DateOnly(2025,1,1),GenreIds=[1,2] };
        var response=await client.PostAsJsonAsync("/api/games",input); Assert.Equal(201,(int)response.StatusCode);
        var created=(await response.Content.ReadFromJsonAsync<GameDto>())!; Assert.NotNull(response.Headers.Location);
        Assert.Equal(409,(int)(await client.PostAsJsonAsync("/api/games",input)).StatusCode);
        var details=await client.GetFromJsonAsync<GameDetailsDto>($"/api/games/{created.Id}/details"); Assert.Equal(2,details!.Genres.Count);
        var patch=new ChangePriceDto { Price=20,RowVersion=created.RowVersion }; var updated=await client.PatchAsJsonAsync($"/api/games/{created.Id}/price",patch); Assert.Equal(200,(int)updated.StatusCode);
        Assert.Equal(409,(int)(await client.PatchAsJsonAsync($"/api/games/{created.Id}/price",patch)).StatusCode);
        Assert.Equal(204,(int)(await client.DeleteAsync($"/api/games/{created.Id}")).StatusCode); Assert.Equal(404,(int)(await client.GetAsync($"/api/games/{created.Id}")).StatusCode);
        await using var check=Open(cs); Assert.True((await check.Games.IgnoreQueryFilters().SingleAsync(x=>x.Id==created.Id)).IsDeleted);
    });
}
