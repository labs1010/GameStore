using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using Reviews.Domain;
namespace Reviews.Infrastructure;
public static class MongoMappings
{
    private static readonly object Gate = new();
    private static bool registered;
    public static void Register()
    {
        lock (Gate)
        {
            if (registered) return;
            ConventionRegistry.Register("reviews-camelCase", new ConventionPack { new CamelCaseElementNameConvention(), new IgnoreExtraElementsConvention(true) }, t => t.Assembly == typeof(Review).Assembly);
            BsonClassMap.RegisterClassMap<BaseEntity>(cm => { cm.AutoMap(); cm.MapIdMember(x => x.Id); cm.MapProperty(x => x.Version).SetDefaultValue(0); cm.MapProperty(x => x.UpdatedAt); });
            BsonClassMap.RegisterClassMap<Author>(cm => {
                cm.MapProperty(x => x.Alias).SetElementName("alias");
                cm.MapProperty(x => x.UserId).SetElementName("userId").SetDefaultValue((object?)null);
                cm.MapProperty(x => x.DisplayName).SetElementName("displayName").SetDefaultValue((object?)null);
                cm.MapCreator(x => new Author(x.Alias, x.UserId, x.DisplayName)); cm.SetIgnoreExtraElements(true);
            });
            BsonClassMap.RegisterClassMap<Comment>(cm => { cm.MapProperty(x => x.Author).SetElementName("author"); cm.MapProperty(x => x.Text).SetElementName("text"); cm.MapProperty(x => x.CreatedAt).SetElementName("createdAt"); cm.MapCreator(x => new Comment(x.Author, x.Text, x.CreatedAt)); cm.SetIgnoreExtraElements(true); });
            BsonClassMap.RegisterClassMap<ReviewRating>(cm => { cm.MapProperty(x => x.Value).SetElementName("value"); cm.MapCreator(x => new ReviewRating(x.Value)); });
            BsonClassMap.RegisterClassMap<ReviewText>(cm => { cm.MapProperty(x => x.Value).SetElementName("value"); cm.MapCreator(x => new ReviewText(x.Value)); });
            BsonClassMap.RegisterClassMap<Review>(cm => {
                cm.AutoMap(); cm.MapProperty(x => x.Rating).SetElementName("rating"); cm.MapProperty(x => x.Text).SetElementName("text"); cm.MapField("_comments").SetElementName("comments");
                cm.MapProperty(x => x.DiscussionId).SetIgnoreIfNull(true); cm.MapField("_screenshots").SetElementName("screenshots").SetIgnoreIfNull(true); cm.MapProperty(x => x.PlaytimeHours).SetIgnoreIfNull(true);
            });
            BsonClassMap.RegisterClassMap<Discussion>(cm => cm.AutoMap());
            BsonClassMap.RegisterClassMap<Message>(cm => { cm.AutoMap(); cm.MapProperty(x => x.Text).SetElementName("text"); });
            registered = true;
        }
    }
}
