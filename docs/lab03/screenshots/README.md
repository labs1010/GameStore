# Реальні знімки для здачі
Середовище підготовки не дозволяло запустити .NET/SQL Server, тому скриншоти не створено. На Windows після успішного запуску:
1. `01-swagger.png` — http://localhost:5083/swagger/index.html, усі контролери.
2. `02-pagination.png` — Swagger GET /api/games?page=2&pageSize=5, тіло з items і totalCount.
3. `03-validation.png` — POST з name="", price=0, інші поля коректні, 400 та errors.
4. `04-eager.png` — у консолі SQL для GET /api/games/1/details. Очистіть консоль або знайдіть X-Correlation-Id; потрібна одна команда EF Core із цим ідентифікатором.
5. `05-explicit.png` — GET /api/genres/1/games, дві команди з одним CorrelationId.
6. Додатково 201 + Location, 409 duplicate, 404, фільтр/сорт, dotnet test, Aspire Dashboard.
Не підмінюйте реальні скриншоти очікуваними результатами. Не показуйте паролі, .env, ліцензійний ключ.
