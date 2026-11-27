# Політика дублювання

| Поле | Місце зберігання | Джерело / власник | Політика узгодженості |
|---|---|---|---|
| GameSnapshots.GameId | Orders | Catalog · Games.Id | Логічне посилання BIGINT. Ідентифікатор передається без повторної генерації. |
| GameSnapshots.Name | Orders | Catalog · Games.Name | Локальна модель читання. У ЛР №8 оновлюватиметься подіями каталогу. |
| GameSnapshots.Price | Orders | Catalog · Games.Price | Та сама модель читання. Після події нові позиції отримуватимуть нову ціну. |
| OrderItems.GameId | Orders | Catalog · Games.Id | Незмінна ідентичність гри в замовленні. Є локальний FK на GameSnapshots. |
| OrderItems.GameName | Orders | Catalog · Games.Name через GameSnapshots | Історичний знімок під час додавання позиції. Подальші події його не змінюють. |
| OrderItems.UnitPrice | Orders | Catalog · Games.Price через GameSnapshots | Історична ціна одиниці. Зберігається разом з кількістю. |
| reviews.gameId | Reviews | Catalog · Games.Id | Стабільне логічне посилання BSON Long, у .NET відповідає Int64. |
| discussions.gameId | Reviews | Catalog · Games.Id | Таке саме логічне посилання в обговоренні. |
| reviews.gameName | Reviews | Catalog · Games.Name | Модель читання для списку відгуків. Оновлення подіями у ЛР №8. |
| discussions.gameName | Reviews | Catalog · Games.Name | Модель читання для заголовка дискусії. Оновлення подіями у ЛР №8. |

**Snapshot** фіксує значення для конкретної операції. **Read Model** зберігає останню відому версію для локального читання. Наприклад, зміна ціни з 5 до 8 залишає стару позицію по 5, а нова після оновлення проєкції коштуватиме 8. **Eventual Consistency** допускає затримку між зміною власника та доставкою події. Початкові копії ЛР №1 узгоджує seed.

**Dual Write** виник би, якби редактор ціни окремо записував у дві БД. Відмова другого запису залишила б різні ціни без визначеного джерела істини. Власником ціни є Catalog. Orders і Reviews напряму не взаємодіють. Підписи авторів належать Reviews, контактна пошта замовлення належить Orders.
