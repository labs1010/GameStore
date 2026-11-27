// Файл прикладів є єдиним джерелом початкових документів.
{
  const store = db.getSiblingDB("GameStoreReviews");
  const fixtures = EJSON.parse(require("fs").readFileSync("docs/mongodb-examples.json", "utf8"), { relaxed: false });
  for (const name of ["discussions", "reviews", "messages"]) {
    for (const { _id, ...fields } of fixtures[name]) {
      store[name].updateOne({ _id }, { $setOnInsert: fields }, { upsert: true });
    }
  }
}
