// Запускається лише адміністратором під час підготовки. API не працює від root.
{
  const store = db.getSiblingDB("GameStoreReviews");
  const role = "gs_reviews_initialize";
  const privileges = ["reviews", "discussions", "messages", "processedEvents", "gameNameSnapshots"].map(collection => ({
    resource: { db: store.getName(), collection },
    actions: ["find", "insert", "update", "createCollection", "createIndex", "listIndexes", "collMod"]
  }));
  if (!store.getRole(role)) store.createRole({ role, privileges, roles: [] });
  else store.updateRole(role, { privileges, roles: [] });
  const pwd = process.env.REVIEWS_INIT_PASSWORD;
  if (!pwd) throw new Error("Missing REVIEWS_INIT_PASSWORD");
  if (!store.getUser("gs_reviews_init")) store.createUser({ user: "gs_reviews_init", pwd, roles: [role] });
  else store.updateUser("gs_reviews_init", { pwd, roles: [role] });
}
