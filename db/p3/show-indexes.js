const reviewsDb = db.getSiblingDB("GameStoreReviews");
printjson(reviewsDb.reviews.getIndexes());
