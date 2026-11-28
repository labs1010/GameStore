{
  const assert = require("node:assert/strict");
  const store = db.getSiblingDB("GameStoreReviews");
  const reviews = store.reviews;
  const names = ["discussions", "reviews", "messages"];
  function snapshot() {
    const result = [];
    for (const name of names) {
      const docs = store[name].find().sort({ _id: 1 }).toArray();
      result.push(EJSON.stringify(docs, { relaxed: false }));
    }
    return result;
  }
  const before = snapshot();
  load("db/p3/seed.js");
  assert.deepEqual(snapshot(), before, "Повторний seed змінив документи");
  const game = Long("1");
  const sample = reviews.findOne({ gameId: game, discussionId: { $exists: true }, "comments.0": { $exists: true } });
  assert(sample && sample.author.alias && sample.comments[0].author.alias);
  assert(store.discussions.findOne({ _id: sample.discussionId, gameId: game }));
  assert(store.messages.find({ discussionId: sample.discussionId }).sort({ createdAt: 1, _id: 1 }).hasNext());
  assert(reviews.find({ screenshots: { $exists: true } }).hasNext());
  assert(reviews.find({ screenshots: { $exists: false } }).hasNext());
  const page = n => reviews.find({ gameId: game }).sort({ createdAt: -1, _id: -1 }).skip(n).limit(1).next();
  assert.notEqual(page(0)._id.toString(), page(1)._id.toString());
  const stats = reviews.aggregate([{ $match: { gameId: game } }, { $group: {
    _id: "$gameId", average: { $avg: "$rating" }, total: { $sum: 1 }
  }}]).next();
  const buckets = reviews.aggregate([{ $match: { gameId: game } }, { $group: { _id: "$rating", count: { $sum: 1 } } }]).toArray();
  const count = buckets.reduce((n, b) => n + b.count, 0);
  assert.equal(stats.total, count);
  assert.equal(stats.average, buckets.reduce((s, b) => s + b._id * b.count, 0) / count);
  printjson({ stats, buckets });
  assert(reviews.getIndexes().some(i => i.name === "reviews_game_date"));
  assert(store.messages.getIndexes().some(i => i.name === "messages_thread_date"));
  const id = new ObjectId();
  try {
    const doc = { ...sample, _id: id, text: "QA", author: { alias: "QA-" + id, userId: "qa:" + id, displayName: "QA" } };
    reviews.insertOne(doc);
    assert.equal("QA", reviews.findOne({ _id: id }).text);
    assert.equal(1, reviews.updateOne({ _id: id }, { $set: { text: "QA2" } }).modifiedCount);
    for (const bad of [{ rating: Int32(6) }, { gameId: "1" }, { author: {} }]) {
      let code;
      try { reviews.updateOne({ _id: id }, { $set: bad }); } catch (e) { code = e.code; }
      assert.equal(121, code, "Очікується DocumentValidationFailure");
    }
    assert.equal("QA2", reviews.findOne({ _id: id }).text);
  } finally { reviews.deleteOne({ _id: id }); }
  assert.equal(null, reviews.findOne({ _id: id }));
  print("PASS Reviews");
}
