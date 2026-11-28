# Підготовка до здачі

1. Розпакувати архів; відновити Git з GameStore-Final.bundle, якщо `.git` відсутня. Архів містить усю історію в bundle та готовий working tree. Попередні bundles збережено як історичні артефакти.

```powershell
git init
git fetch .\GameStore-Final.bundle 'refs/heads/*:refs/heads/*'
git symbolic-ref HEAD refs/heads/feature/final-audit-and-fixes
git reset --mixed HEAD
git status
git branch -a
git log -5 --oneline
```

2. Виконати [setup-guide](setup-guide.md). Виправити можливі compile/runtime помилки на реальному SDK, згенерувати міграції Duende й Aspirate, виконати потрібні live тести. Зафіксувати фактичні результати та скриншоти. Не замінювати реальні докази припущеннями.
3. Перевірити структуру та [126 критеріїв](acceptance-matrix.md). Перед комітом виконати `git status --short`, `git diff --check`, переглянути staged файли. Не додавати .env, credentials, tokens, keys, Pulumi state, локальні БД та секретні YAML.
4. Додати перевірені файли явними шляхами, `git commit -m "Complete local validation and deployment evidence"`. Створити або використати свій GitHub repo. Якщо origin вже є, не змінювати його без перевірки. Для нового repo: `git remote add origin <URL_вашого_репозиторію>`, `git push -u origin feature/final-audit-and-fixes`. За необхідності зберегти всі попередні гілки на новому repo через `git push --all origin` (без force). Погодити з викладачем, яку гілку подавати для кожної ЛР: фінальна містить усі роботи, історичні гілки збережено без переписування.
5. На сайті перевірити правильну гілку, repository URL, структуру, доступ і вимоги до здачі. Скриншоти вказано у screenshots-checklist.md; використовувати лише власні реальні результати. Університетська перевірка не виконувалась під час аудиту.

Захист: `docs/defense.md` для ЛР01; `docs/lab02/defense.md` … `docs/lab10/defense.md`. Фінальні зміни додатково описано у fixed-issues.md та known-issues.md.
