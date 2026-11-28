{
  const store = db.getSiblingDB("GameStoreReviews");
  const role = "gs_reviews_crud";
  const privileges = ["reviews", "discussions", "messages", "processedEvents", "gameNameSnapshots"].map(collection => ({
    resource: { db: store.getName(), collection }, actions: ["find", "insert", "update", "remove"]
  }));
  if (!store.getRole(role)) store.createRole({ role, privileges, roles: [] });
  else store.updateRole(role, { privileges, roles: [] });
  if (!store.getUser("gs_reviews"))
    store.createUser({ user: "gs_reviews", pwd: process.env.REVIEWS_PASSWORD, roles: [role] });
}
