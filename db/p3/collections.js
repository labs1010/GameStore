// Запуск через mongosh. Повторний виклик оновлює правила наявних колекцій.
{
  const store = db.getSiblingDB("GameStoreReviews");
  const text = { bsonType: "string", minLength: 1 };
  const oid = { bsonType: "objectId" };
  const date = { bsonType: "date" };
  const gameId = { bsonType: "long", minimum: Long("1") };
  const object = (properties, required = Object.keys(properties)) => ({
    bsonType: "object", required, properties
  });
  const author = object({ alias: text });
  const comment = object({ author, text, createdAt: date });
  const reviews = object({
    _id: oid, gameId, gameName: text, author,
    rating: { bsonType: "int", minimum: 1, maximum: 5 },
    text, createdAt: date,
    comments: { bsonType: "array", maxItems: 20, items: comment },
    discussionId: oid, screenshots: { bsonType: "array", items: text },
    playtimeHours: { bsonType: "int", minimum: 0 }
  }, ["_id", "gameId", "gameName", "author", "rating", "text", "createdAt", "comments"]);
  const discussions = object({ _id: oid, gameId, gameName: text, title: text, author, createdAt: date });
  const messages = object({ _id: oid, discussionId: oid, author, text, createdAt: date });
  for (const [name, schema] of Object.entries({ reviews, discussions, messages })) {
    const options = { validator: { $jsonSchema: schema }, validationLevel: "strict", validationAction: "error" };
    const exists = store.getCollectionInfos({ name }).length > 0;
    const result = store.runCommand(exists ? { collMod: name, ...options } : { create: name, ...options });
    if (result.ok !== 1) throw new Error(EJSON.stringify(result));
  }
  store.reviews.createIndex({ gameId: 1, createdAt: -1, _id: -1 }, { name: "reviews_game_date" });
  store.messages.createIndex({ discussionId: 1, createdAt: 1, _id: 1 }, { name: "messages_thread_date" });
}
