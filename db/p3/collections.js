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
  const author = object({ alias: text, userId: text, displayName: text });
  const version = { bsonType: "int", minimum: 0 };
  const updatedAt = { bsonType: ["date", "null"] };
  const comment = object({ author, text, createdAt: date });
  const reviews = object({
    _id: oid, gameId, gameName: text, author,
    rating: { bsonType: "int", minimum: 1, maximum: 5 },
    text, createdAt: date, version, updatedAt,
    comments: { bsonType: "array", maxItems: 20, items: comment },
    discussionId: oid, screenshots: { bsonType: "array", items: text },
    playtimeHours: { bsonType: "int", minimum: 0 }
  }, ["_id", "gameId", "gameName", "author", "rating", "text", "createdAt", "comments", "version", "updatedAt"]);
  const discussions = object({ _id: oid, gameId, gameName: text, title: text, author, createdAt: date, version, updatedAt }, ["_id", "gameId", "gameName", "title", "author", "createdAt", "version", "updatedAt"]);
  const messages = object({ _id: oid, discussionId: oid, author, text, createdAt: date, version, updatedAt }, ["_id", "discussionId", "author", "text", "createdAt", "version", "updatedAt"]);
  for (const [name, schema] of Object.entries({ reviews, discussions, messages })) {
    const options = { validator: { $jsonSchema: schema }, validationLevel: "strict", validationAction: "error" };
    const exists = store.getCollectionInfos({ name }).length > 0;
    const result = store.runCommand(exists ? { collMod: name, ...options } : { create: name, ...options });
    if (result.ok !== 1) throw new Error(EJSON.stringify(result));
  }
  // Оновлення існуючих документів до нової схеми без заміни інших полів.
  const normalizeAuthor = path => ({ $mergeObjects: [path, {
    userId: { $ifNull: [path + ".userId", { $concat: ["legacy:", path + ".alias"] }] },
    displayName: { $ifNull: [path + ".displayName", path + ".alias"] }
  }] });
  for (const name of ["discussions", "reviews", "messages"]) {
    const fields = { author: normalizeAuthor("$author"), version: { $ifNull: ["$version", Int32(0)] }, updatedAt: { $ifNull: ["$updatedAt", null] } };
    if (name === "reviews") fields.comments = { $map: { input: "$comments", as: "c", in: { $mergeObjects: ["$$c", { author: normalizeAuthor("$$c.author") }] } } };
    store[name].updateMany({}, [{ $set: fields }]);
  }
  store.reviews.createIndex({ gameId: 1, createdAt: -1, _id: -1 }, { name: "reviews_game_date" });
  store.messages.createIndex({ discussionId: 1, createdAt: 1, _id: 1 }, { name: "messages_thread_date" });
}

{
  const store = db.getSiblingDB("GameStoreReviews");
  for (const name of ["processedEvents", "gameNameSnapshots"]) {
    if (!store.getCollectionNames().includes(name)) store.createCollection(name);
  }
  store.processedEvents.createIndex({eventId:1},{name:"processed_event_id_unique",unique:true});
}
