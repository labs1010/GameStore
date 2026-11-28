// Файл прикладів є єдиним джерелом початкових документів.
{
  const store = db.getSiblingDB("GameStoreReviews");
  const fixtures = EJSON.parse(require("fs").readFileSync("docs/mongodb-examples.json", "utf8"), { relaxed: false });
  for (const name of ["discussions", "reviews", "messages"]) {
    for (const { _id, ...fields } of fixtures[name]) {
      const normalize = a => { a.userId ??= "legacy:" + a.alias; a.displayName ??= a.alias; };
      normalize(fields.author);
      for (const c of fields.comments ?? []) normalize(c.author);
      fields.version ??= Int32(0); fields.updatedAt ??= null;
      store[name].updateOne({ _id }, { $setOnInsert: fields }, { upsert: true });
    }
  }
}
