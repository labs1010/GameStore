using Dapper;
using Microsoft.Data.SqlClient;
using Orders.Dal;
using Xunit;
namespace Orders.Tests;
public sealed class Lab08SqlIntegrationTests
{
    [SqlFact]
    public async Task SnapshotVersionsDuplicatesAndRollback()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GAMESTORE_TEST_SQL"));
        Assert.Equal("GameStoreOrders_Lab02Test",cs.InitialCatalog); Assert.Equal("gs_orders",cs.UserID);
        var id = Random.Shared.NextInt64(100000, long.MaxValue); var eventId = Guid.NewGuid();
        async Task<string> Apply(Guid e,string name,decimal price,string v,bool deleted=false,bool rollback=false)
        {
            await using var work=new UnitOfWork(cs.ConnectionString); await work.BeginTransactionAsync(default);
            var status=await work.ApplyGameSnapshotAsync(e,id,name,price,Convert.FromHexString(v),deleted,default);
            if(rollback) await work.RollbackAsync(); else await work.CommitAsync(default);
            return status;
        }
        const string first="0000000000000001", second="0000000000000002", third="0000000000000003";
        var results=await Task.WhenAll(Apply(eventId,"First",10,first),Apply(eventId,"First",10,first));
        Assert.Contains("Applied",results); Assert.Contains("Duplicate",results);
        Assert.Equal("Applied",await Apply(Guid.NewGuid(),"New",20,second));
        Assert.Equal("Stale",await Apply(Guid.NewGuid(),"Old",1,first));
        var rolledBack=Guid.NewGuid(); await Apply(rolledBack,"Rollback",30,third,rollback:true);
        await using var sql=new SqlConnection(cs.ConnectionString);
        Assert.Equal(20m,await sql.ExecuteScalarAsync<decimal>("SELECT Price FROM dbo.GameSnapshots WHERE GameId=@id",new{id}));
        Assert.Equal(0,await sql.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ProcessedEvents WHERE EventId=@rolledBack",new{rolledBack}));
        Assert.Equal("Applied",await Apply(rolledBack,"New",20,third,deleted:true));
        Assert.Equal(1,await sql.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.GameSnapshots WHERE GameId=@id AND IsDeleted=1",new{id}));
        await using var check=new UnitOfWork(cs.ConnectionString); Assert.Null(await check.Games.GetByIdAsync(id));
    }
}
