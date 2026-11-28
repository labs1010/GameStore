# Виправлені проблеми (на рівні вихідного коду)

| Проблема | Зміна | Перевірка |
|---|---|---|
| Lab02: спільний контракт тільки для читання | IMutableRepository<T>, OrderRepository: Add/Update/Delete через процедури, audit/rowversion; read-only GameSnapshot залишено навмисно | Check-FinalStatic.py; SQL runtime очікується |
| Lab04: старий перелік проєктів і залежностей | Test-Lab04Static.py: перевірка актуального solution; дозволено лише спільну бібліотеку кешу, заборона залежностей від зовнішніх шарів збережена | статичний скрипт |
| Lab05: старий перелік reference та кількості volumes | Test-Lab05Static.py враховує розширену платформу; вимоги щодо базових ресурсів і залежностей збережено | 25/25 |
| Lab06: застарілі припущення про WaitFor, wrapper Redis, клієнти та інвалідацію | Test-Lab06Static.py перевіряє фактичну конфігурацію, optional Redis та окремі gRPC health clients | 34/34 |
| L1 застарівав між репліками | Platform.Caching/TwoLevelCache.cs: читання Redis generation перед L1, L1 ключ включає generation; обхід локального кешу при втраті Redis | статично; xUnit доповнено, не запущено |
| Збій публікації міг залишати кеш старим | Catalog.Bll/GameService.cs та Orders.Bll/OrderService.cs: інвалідація після commit до publish | статично |
| Mongo marker та оновлення не атомарні | Reviews.Infrastructure/Persistence/GameNameProjection.cs: спільна транзакція з majority для replica set/sharded; повтори та standalone fallback | статично; live Mongo не запущено |
| User міг отримати адміністративні scopes | Platform.IdentityServer/Configuration/RoleScopeValidator.cs, ConsentController, OAuthConfig, Seeder, Security: перевірка живих ролей при видачі токена, orders.create окремо від orders.write, лише read scopes для aggregator_service | статично; OAuth не запущено |
| Composite role відсутня | infra/keycloak/Program.cs: агрегатор успадковує client reader roles через realm composite | статично; Pulumi не запущено |
| CLI design-only передавався як параметр конфігурації | Program.cs Auth та IdentityServer: службовий аргумент видалено з аргументів WebApplication builder | статично |
| Немає єдиної перевірки | 4 PowerShell wrapper, Run-StaticChecks.py, Check-FinalStatic.py | Python виконано; PowerShell не запущено |

Тести не видалено. У cache-тесті очікування кількості Redis reads збільшено на одну перевірку покоління; вимога не читати повторно payload/БД збережена. Додано регресійний тест warmed L1 іншої репліки та перевірку дозволених user scopes. Старі результати в docs/labXX — історичні, не результати цього аудиту.
