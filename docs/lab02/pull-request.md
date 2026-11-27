# Git і текст Pull Request

Історія збережена у GameStore-Lab02.bundle в корені розпакованого проєкту. main і develop вказують на імпорт ЛР №1. Робочі зміни містяться в feature/lab02-ado-dapper. Для відновлення з каталогу GameStore:

```powershell
git clone -b feature/lab02-ado-dapper .\GameStore-Lab02.bundle ..\GameStore-git
cd ..\GameStore-git
git branch main origin/main
git branch develop origin/develop
git log --oneline --decorate --graph --all
```

Для порожнього репозиторію GitHub створіть його без README. Виконайте у відновленому каталозі:

```powershell
$remote = Read-Host 'HTTPS URL вашого порожнього репозиторію GitHub'
git remote set-url origin $remote
git push -u origin main develop feature/lab02-ado-dapper
gh pr create --base develop --head feature/lab02-ado-dapper --title "Lab02 — Orders на ADO.NET та Dapper" --body-file docs/lab02/pr-body.md
```

Для чинного віддаленого репозиторію з іншою історією імпортуйте коміти feature поверх його develop через cherry-pick у новій гілці. Команди вище призначено для порожнього репозиторію. Віддалений PR не створювався.
