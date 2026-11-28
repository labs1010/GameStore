using Google.Protobuf;
using O=GameStore.Grpc.Orders;
using C=GameStore.Grpc.Catalog;
using Platform.Aggregator.Clients;
using Xunit;
namespace Platform.Tests;
public sealed class GrpcMappingTests
{
    [Fact] public void MoneyBigintAndRowVersionRoundTrip()
    {
        var proto=new C.GameReply { Id=long.MaxValue,Name="Game",Sku="G",Price="9999999999.99",DeveloperId=long.MaxValue-1,PublisherId=1,RowVersion=ByteString.CopyFrom(new byte[]{1,2,3,4,5,6,7,8}) };
        var result=GrpcMapping.Map(C.GameReply.Parser.ParseFrom(proto.ToByteArray()));
        Assert.Equal(long.MaxValue,result.Id);Assert.Equal(9999999999.99m,result.Price);Assert.Equal(proto.RowVersion.ToByteArray(),result.RowVersion);
    }
    [Fact] public void ChangedFieldNumberIsNotCompatible()
    {
        // Isolated test message: same int64 value written as field 99 instead of id field 1.
        var bytes=new byte[3];using(var output=new CodedOutputStream(bytes)) {output.WriteTag(99,WireFormat.WireType.Varint);output.WriteInt64(7);output.CheckNoSpaceLeft();}
        Assert.Equal(0L,O.GetOrderRequest.Parser.ParseFrom(bytes).Id);
        Assert.Equal(7L,O.GetOrderRequest.Parser.ParseFrom(new O.GetOrderRequest{Id=7}.ToByteArray()).Id);
    }
}
