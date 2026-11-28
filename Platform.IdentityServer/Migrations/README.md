# Міграції IdentityServer

`ApplicationDbContext/` містить вручну адаптовану міграцію ASP.NET Identity, Designer і ModelSnapshot на основі існуючого моделювання Identity EF Core 8.0.22 (без таблиці RefreshTokens). Обмеження ключів та унікальний індекс email явно налаштовано в контексті. Ці файли **не** згенеровано EF CLI; їх компіляція, застосування й відсутність pending model changes не перевірені.

Для `ConfigurationDbContext` та `PersistedGrantDbContext` (Duende 7.0.8) артефакти відсутні. `scripts/Initialize-Lab09Migrations.ps1 -Mode IdentityServer` генерує відсутні набори через EF CLI 8.0.22 і перевіряє всі три моделі. Якщо перевірка ApplicationDbContext виявить розбіжності, виправте міграцію до першого застосування; не реєструйте фіктивну історію. Seeder перевіряє наявність усіх трьох наборів до застосування будь-якої міграції.
