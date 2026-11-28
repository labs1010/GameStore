# Захист ЛР №4 (3–5 хв)

## Сценарій

**0:00–0:40.** Мета: додати Reviews до GameStore, використовуючи MongoDB з першої лабораторної. У попередніх сервісах використовували тришарову архітектуру; тут Domain не залежить від DAL або WebApi, а Infrastructure реалізує інтерфейси внутрішніх шарів. Показати Platform.slnx та чотири csproj.

**0:40–1:20.** Відкрити BaseEntity, Review, Author, ValueObject. Review має ObjectId, Int64 gameId, рейтинг, текст, коментарі, версію. Приватні setter-и захищають стан; рейтинг 10 відхиляється доменом. Author порівнюється за значеннями. BsonClassMap з Infrastructure перетворює класи в документи, не прив'язуючи Domain до драйвера.

**1:20–2:00.** Показати CreateReviewCommand, GetReviewsListQuery, IReviewQueries, DependencyInjection. Команда змінює, запит читає. Контролер передає ISender.Send, MediatR знаходить handler. Перед handler проходять Logging, ExceptionHandling, Validation, Performance. Невалідний рейтинг не допускається навіть до звернення в MongoDB для перевірки дубліката.

**2:00–2:50.** Показати MongoDbContext, ReviewRepository, ReviewQueries, IndexCreationService. MongoClient один на процес, сервер виконує агрегацію й пагінацію. Версія захищає від втрати змін: фільтр _id+version і $inc. Для старих документів доповнюємо author та version без заміни інших полів. Seed використовує фіксовані ID, upsert та $setOnInsert. Індекси зберігають старі й забезпечують пошук та унікальність.

**2:50–4:30.** Swagger, GET списку, POST з rating=10 (400; у логах Validation rejected, немає Invoking handler для цієї команди), валідний POST (201 Location), повторний POST (409), PUT з актуальною версією (204) і повторний PUT зі старою (409). Показати MongoDB Compass та db.reviews.getIndexes(). Пояснити, що реальні результати отримані лише під час запуску на власному ПК; не називати неперевірені тести пройденими.

## Контрольні питання (с. 20 методички)

1. **Правило залежностей Clean Architecture. Відмінність від трьох шарів.** Внутрішні шари не знають зовнішніх. Domain не посилається на Infrastructure; Application залежить від Domain. У звичайній тришаровій схемі API → BLL → DAL, бізнес-шар часто залежить від реалізації DAL. Тут напрямок на рівні посилань інвертований через інтерфейси.
2. **Чому Domain не залежить від MongoDB.Driver?** Бізнес-правила мають працювати без бази, їх простіше тестувати й переносити. ObjectId з MongoDB.Bson — дозволений методичкою компроміс для цієї роботи; доступ до бази залишається зовні.
3. **Чому IReviewQueries, а не IMongoCollection?** Application описує потрібний результат, не реалізацію збереження. Infrastructure може замінити спосіб читання без зміни handler, і handler тестується з підміною інтерфейсу.
4. **Command і Query.** Command змінює стан, Query читає. Окремі handlers дозволяють окремо оптимізувати й тестувати ці сценарії; для читання можна отримати DTO через проєкцію без повного доменного об'єкта.
5. **Value Object.** Об'єкт без власної ідентичності, визначається значеннями компонентів. Незмінність забезпечує стабільну рівність, hash та інваріанти. Наприклад, два Author з однаковими компонентами рівні.
6. **Чому BsonClassMap в Infrastructure?** Це деталь способу збереження: camelCase, приватні поля, конструктори. Домен не має залежати від атрибутів конкретного сховища; зміна BSON-мапінгу не змінює бізнес-правила.
7. **Pipeline Behavior і middleware.** Обидва обгортають наступний елемент ланцюга. Middleware працює на рівні HTTP, behavior — на рівні MediatR. Порядок важливий: Validation перед handler блокує некоректні операції; Performance охоплює виконання handler, Logging фіксує вхід/результат.
8. **Version, ETag та If-Match.** Клієнт читає версію та повертає її під час запису. MongoDB змінює документ тільки якщо поточна версія збігається, і атомарно збільшує її. Другий одночасний запис відхиляється. ETag/If-Match — HTTP-спосіб передати версію; у цьому API GET має ETag, PUT/DELETE приймають expectedVersion, If-Match окремо не обробляється.
9. **Cursor vs skip/limit.** skip пропускає N записів і може сповільнюватися на глибоких сторінках. Курсор обмежує вибірку за останнім ключем сортування (наприклад ObjectId), що дозволяє індексу швидко знайти наступну сторінку. У роботі обов'язкова серверна skip/limit реалізована, cursor — додатковий і не реалізований.
10. **Навіщо ProductName/GameName?** Це денормалізований знімок назви для читання без запиту до Catalog. Недолік: назва може застаріти після перейменування гри; її синхронізація є окремим рішенням, не завданням цієї роботи.

## Файли для демонстрації

`Reviews.Domain/Common/BaseEntity.cs`, `Entities/Review.cs`, `ValueObjects/Author.cs`; `Reviews.Application/DependencyInjection.cs`, `Common/Behaviors/Behaviors.cs`, команди/запити; `Reviews.Infrastructure/Persistence/MongoMappings.cs`, `ReviewRepository.cs`, `ReviewQueries.cs`, `Seeding/IndexCreationService.cs`; `Reviews.WebApi/Controllers/ReviewsController.cs`, `GlobalExceptionHandler.cs`; `Reviews.Tests/DomainTests.cs`, `ApplicationTests.cs`, `MongoIntegrationTests.cs`.
