using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Reviews.Domain;
using Reviews.Infrastructure;
using Xunit;
namespace Reviews.Tests;
public class DomainTests
{
    private static Author Author => new("QA", "qa-1", "QA");
    [Fact] public void Rating10ThrowsWithoutDatabase() => Assert.Throws<DomainException>(() => new Review(1,"Game",Author,10,"Text"));
    [Fact] public void ValueObjectsCompareByValue()
    {
        Assert.Equal(new Author("QA","qa-1","QA"), Author); Assert.Equal(new ReviewRating(4),new ReviewRating(4));
        Assert.Equal(new ReviewText("text").GetHashCode(), new ReviewText("text").GetHashCode());
        Assert.NotEqual(new ReviewRating(4),new ReviewRating(5)); Assert.NotEqual(new ReviewText("x"),new ReviewText("y"));
    }
    [Fact] public void InvalidEditDoesNotPartiallyMutate()
    {
        var r = new Review(1,"Game",Author,5,"Text"); Assert.Throws<DomainException>(() => r.Edit(2," "));
        Assert.Equal(5,r.Rating); Assert.Null(r.UpdatedAt); r.Edit(3,"New"); Assert.Equal(3,r.Rating); Assert.NotNull(r.UpdatedAt);
        Assert.False(typeof(Review).GetProperty(nameof(Review.Rating))!.SetMethod!.IsPublic);
    }
    [Fact] public void CommentLimitAndEncapsulation()
    {
        var r = new Review(1,"Game",Author,5,"Text"); for (var i=0;i<20;i++) r.AddComment(Author,"Text");
        Assert.Throws<DomainException>(() => r.AddComment(Author,"overflow")); Assert.Equal(20,r.Comments.Count);
        Assert.Throws<NotSupportedException>(() => ((IList<Comment>)r.Comments).Clear());
    }
    [Fact] public void LegacyBsonAndRoundTrip()
    {
        MongoMappings.Register(); var id = ObjectId.GenerateNewId();
        var raw = new BsonDocument { {"_id",id},{"gameId",new BsonInt64(1)},{"gameName","Game"},{"author",new BsonDocument("alias","Lynx")},{"rating",5},{"text","Old"},{"createdAt",new BsonDateTime(DateTime.UtcNow)},{"comments",new BsonArray { new BsonDocument { {"author",new BsonDocument("alias","Nova")},{"text","Hi"},{"createdAt",new BsonDateTime(DateTime.UtcNow)} } } },{"screenshots",new BsonArray { "old.png" }},{"extra","keep"} };
        var review = BsonSerializer.Deserialize<Review>(raw); Assert.Equal(id,review.Id); Assert.Equal(0,review.Version); Assert.Equal("legacy:Lynx",review.Author.UserId); Assert.Equal("legacy:Nova",review.Comments[0].Author.UserId);
        var encoded = review.ToBsonDocument(); Assert.Equal(BsonType.Int64,encoded["gameId"].BsonType); Assert.True(encoded.Contains("comments")); Assert.False(encoded.Contains("_comments")); Assert.Equal("old.png",encoded["screenshots"][0].AsString);
        Assert.Equal(BsonType.Int32, encoded["rating"].BsonType);
        Assert.Equal(BsonType.String, encoded["text"].BsonType);
        Assert.Equal(BsonType.String, encoded["comments"][0]["text"].BsonType);
        Assert.False(encoded.Contains("_rating")); Assert.False(encoded.Contains("_text"));
        var roundTrip = BsonSerializer.Deserialize<Review>(encoded);
        Assert.Equal(review.Author,roundTrip.Author); Assert.Equal(5, roundTrip.Rating);
        Assert.Equal("Old", roundTrip.Text); Assert.Equal("Hi", roundTrip.Comments[0].Text);
        roundTrip.Edit(3,"New"); Assert.Equal(3,roundTrip.ToBsonDocument()["rating"].AsInt32);
    }
    [Fact] public void LegacyNormalizationRetainsFieldsAndIsIdempotent()
    {
        var d = BsonDocument.Parse("{author:{alias:'Nova',extra:'keep'},comments:[{author:{alias:'Lynx'},text:'Hi'}],version:3,foo:42}");
        LegacyCompatibility.Normalize(d); var snapshot = d.DeepClone(); LegacyCompatibility.Normalize(d);
        Assert.Equal(snapshot,d); Assert.Equal(3,d["version"].AsInt32); Assert.Equal("keep",d["author"]["extra"].AsString); Assert.Equal(42,d["foo"].AsInt32);
    }
}
