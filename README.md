# Hotel Management

Навчальний проєкт з дисципліни "Архітектура ПЗ". Web API для готелю: гості, кімнати, бронювання.

ASP.NET Core, .NET 10, EF Core, SQLite, FluentValidation.

## Практичні роботи

| № | Тема | Звіт |
|---|---|---|
| 1 | Чиста архітектура та DDD | [звіт](reports/PZ1%20-%20Чиста%20архітектура%20та%20DDD.docx) |
| 2 | Event-Driven Design | [звіт](reports/PZ2%20-%20Event-Driven%20Design.docx) |
| 3 | Принципи SOLID | [звіт](reports/PZ3%20-%20Принципи%20SOLID.docx) |
| 4 | Dependency Injection | [звіт](reports/PZ4%20-%20Dependency%20Injection.docx) |
| 5 | Repository та Unit of Work | [звіт](reports/PZ5%20-%20Repository%20та%20Unit%20of%20Work.docx) |
| 6 | DTO та мапінг між шарами | [звіт](reports/PZ6%20-%20DTO%20та%20мапінг.docx) |
| 7 | Архітектурні стилі та компроміси | [звіт](reports/PZ7%20-%20Архітектурні%20стилі.docx) |
| 8 | Валідація даних з FluentValidation | [звіт](reports/PZ8%20-%20FluentValidation.docx) |

## Структура

```text
src/
  HotelManagement.Domain          сутності, правила, доменні події
  HotelManagement.Application     сценарії та інтерфейси
  HotelManagement.Infrastructure  база даних, шина подій, налаштування DI
  HotelManagement.WebApi          HTTP API, Swagger
tests/
  HotelManagement.Checks          автоматичні перевірки
docs/adr/                         архітектурні рішення
reports/                          звіти до практичних робіт
```

## Запуск

Потрібен [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
.\run.ps1      # API на http://localhost:5080 (Swagger: /swagger)
.\demo.ps1     # демо-сценарій, у другому терміналі
.\check.ps1    # перевірки, сервер не потрібен
```
