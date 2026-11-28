# Реальні скриншоти для здачі (с. 19)

Скриншоти не згенеровано: у середовищі підготовки немає .NET/Docker/MongoDB. Зробіть після запуску на Windows.

1. `01-swagger.png` — браузер `http://localhost:5084/swagger`, видно 9 операцій Reviews/Discussion/Message. За потреби розкрийте POST і GET.
2. `02-compass-review.png` — MongoDB Compass, `GameStoreReviews` → `reviews`, фільтр `{_id: ObjectId("000000000000000000000003")}`. Показати author.alias/userId/displayName, comments, version, updatedAt. Для читання достатньо `gs_reviews`, але Compass може потребувати прав на метадані; за потреби використайте локальний root лише в Compass, не в API. Паролі приховати.
3. `03-indexes.png` — PowerShell з кореня проєкту: `.\scripts\Show-Lab04Indexes.ps1` (виконує `db.reviews.getIndexes()` через mongosh у контейнері). На знімку має бути `_id_`, `reviews_game_date`, `reviews_text`, `reviews_game_author_unique`.
4. `04-validation.png` — Swagger або `Verify-Lab04.ps1`: rating=10 → 400; термінал сервера має повідомлення `Validation rejected ... handler not invoked`.
5. `05-conflict.png` — повторний POST або повторний PUT з тією ж expectedVersion → 409.

Не додавайте вигадані зображення. Не показуйте пароль або connection string; за необхідності обріжте відповідну частину екрана.
