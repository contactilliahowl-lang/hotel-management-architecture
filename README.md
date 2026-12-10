# Hotel Management - Clean Architecture + DDD

Навчальний проєкт з дисципліни "Архітектура ПЗ". ASP.NET Core Web API (.NET 10) для управління готелем:
реєстрація гостей, каталог кімнат, пошук вільних номерів і бронювання. Проєкт поетапно розширюється
в наступних практичних заняттях.

| Практичне | Тема | Звіт |
|---|---|---|
| №1 | Чиста архітектура та Domain-Driven Design | [звіт](reports/PZ1%20-%20Чиста%20архітектура%20та%20DDD.docx) |

## Предметна область і Bounded Contexts

Система обслуговує адміністратора готелю: зареєструвати гостя, знайти вільну кімнату на дати,
забронювати її або скасувати бронювання.

| Bounded Context | Відповідальність | Агрегат | Мова контексту |
|---|---|---|---|
| **Reservations** | Кімнати, ціни, бронювання, доступність на дати | `Room` (+ `Booking`) | кімната, період проживання, ніч, бронювання, скасування |
| **Guest Registry** | Профілі й контакти гостей | `Guest` | гість, ім'я, email, телефон |

Поняття "гість" має різний зміст у контекстах: у Guest Registry це повний профіль з контактами, а для
Reservations гість - лише `GuestId`, якого достатньо для бронювання. Модель Reservations не посилається на
сутність `Guest` і не має зовнішнього ключа на таблицю гостей - кожен контекст володіє своєю БД
(`reservations.db`, `guests.db`).

### Взаємодія контекстів (context map)

~~~text
 Reservations (downstream)                              Guest Registry (upstream)
 ReservationService -> IGuestVerifier -> GuestVerifierAdapter -> IGuestDirectory -> GuestDirectory -> IGuestStore
  (Application)          (порт, мова         (Infrastructure,         (опублікований        (Application)
                          Reservations)       anti-corruption layer)   контракт, OHS)
~~~

* **Guest Registry** публікує контракт `IGuestDirectory` і стабільну форму даних `GuestSummary`
  (Open Host Service + Published Language) - не віддаючи назовні доменну сутність `Guest`.
* **Reservations** описує, що йому потрібно, власним портом `IGuestVerifier` ("чи можна бронювати для цього
  гостя і як його звати").
* **GuestVerifierAdapter** (anti-corruption layer) перекладає одне на інше. Якщо Guest Registry стане окремим
  сервісом, зміниться лише адаптер (наприклад, на HTTP-клієнт).

## Доменна модель і бізнес-правила

| Тип | DDD-роль | Правила |
|---|---|---|
| `Room` | Сутність, корінь агрегату | місткість 1-6; ціна > 0; бронювання лише через `Room.Book` |
| `Booking` | Сутність усередині агрегату `Room` | вартість фіксується в момент бронювання; скасування лише до дня заїзду, не двічі |
| `StayPeriod` | Value Object | виїзд пізніше заїзду; не більше 30 ночей; інтервал [заїзд; виїзд) |
| `RoomNumber` | Value Object | 1-10 символів (літери, цифри, дефіс), верхній регістр |
| `Money` | Value Object | сума >= 0, код валюти з 3 літер (UAH) |
| `Guest` | Сутність, корінь агрегату | коректний телефон (7-15 цифр) або порожній |
| `FullName`, `Email` | Value Objects | ім'я/прізвище 1-50 символів; email коректний і в нижньому регістрі |

Інваріанти агрегату `Room` при бронюванні: гість указаний, дата заїзду не в минулому, кількість гостей
1..місткість, **немає перетину з активними бронюваннями** (день виїзду вільний для наступного гостя).
Правила над множиною агрегатів (унікальний email, унікальний номер кімнати) перевіряє прикладний шар
і дублює унікальний індекс у БД. Одночасні бронювання захищені оптимістичним блокуванням (`Room.Version`).

## Шари рішення

~~~text
src/
  HotelManagement.Domain          Сутності, Value Objects, інваріанти. Без залежностей.
    Common/ Reservations/ Guests/
  HotelManagement.Application     Сценарії (ReservationService, GuestService), порти та DTO.
    Common/ Reservations/ Guests/
  HotelManagement.Infrastructure  EF Core + SQLite, сховища, адаптер між контекстами, DI.
    Reservations/ Guests/ Integration/
  HotelManagement.WebApi          Minimal API, Swagger, обробка помилок, composition root.
tests/
  HotelManagement.Checks          Консольні перевірки Domain, Application та SQLite (35 перевірок).
~~~

Напрям залежностей - лише всередину:

~~~text
Domain          > (нічого)
Application     > Domain
Infrastructure  > Application (Domain транзитивно)
WebApi          > Application, Infrastructure (лише для реєстрації в DI)
~~~

Сценарій бронювання (`ReservationService.Book`): перевірити гостя через `IGuestVerifier` >
завантажити агрегат `Room` > `room.Book(...)` (усі правила - в домені) > `Save` > повернути DTO.
Ендпоінти лише делегують сценаріям, а `DomainRuleException`/`ApplicationRuleException` > 400,
`NotFoundException` > 404, `ConflictException` > 409.

## Запуск

Потрібен [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

~~~powershell
dotnet run --project src/HotelManagement.WebApi -- --urls http://localhost:5080
~~~

* http://localhost:5080 - стартова сторінка
* http://localhost:5080/swagger - Swagger UI

Демонстраційний сценарій (у другому терміналі, сервер має працювати):

~~~powershell
powershell -ExecutionPolicy Bypass -File .\demo.ps1
~~~

Скрипт реєструє гостя, шукає вільні кімнати, бронює, а потім показує відмови: зайнята кімната (400),
незареєстрований гість (400), перевищення місткості (400), неіснуюча кімната (404).

Перевірки (сервер не потрібен, використовуються тимчасові БД):

~~~powershell
dotnet run --project tests/HotelManagement.Checks
~~~

Очікується `All 35 checks passed.` Робочі БД створюються поруч із WebApi (`guests.db`, `reservations.db`)
з початковими даними (3 кімнати, 1 гість) і зберігаються між перезапусками.

### Маршрути

| Метод і адреса | Контекст | Призначення |
|---|---|---|
| `GET /guests` | Guest Registry | Список гостей |
| `GET /guests/{id}` | Guest Registry | Один гість |
| `POST /guests` | Guest Registry | `{"firstName":"Іван","lastName":"Петренко","email":"ivan@example.com","phone":"+380671234567"}` |
| `PUT /guests/{id}/contacts` | Guest Registry | `{"email":"new@example.com","phone":null}` |
| `GET /rooms` | Reservations | Кімнати з бронюваннями |
| `GET /rooms/{id}` | Reservations | Одна кімната |
| `GET /rooms/available?checkIn=2027-03-01&checkOut=2027-03-04&guests=2` | Reservations | Вільні кімнати й вартість |
| `POST /rooms` | Reservations | `{"number":"301","type":"Suite","capacity":4,"pricePerNight":3500}` |
| `POST /rooms/{id}/bookings` | Reservations | `{"guestId":"...","checkIn":"2027-03-01","checkOut":"2027-03-04","guestsCount":2}` |
| `POST /rooms/{id}/bookings/{bookingId}/cancel` | Reservations | Скасування бронювання |

Готові запити також є в `src/HotelManagement.WebApi/HotelManagement.http`.
