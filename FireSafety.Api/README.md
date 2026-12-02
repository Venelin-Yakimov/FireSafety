# Пожарна безопасност — бекенд

ASP.NET Core Web API за учебния проект „Пожарна безопасност“. Системата е предназначена за клиенти, специалисти по пожарна безопасност и администратор.

**Технологии:** ASP.NET Core Web API (.NET 10) · Entity Framework Core · SQL Server LocalDB · OpenAPI / Swagger UI

## Какво има в тази папка

| Път | Съдържание |
|---|---|
| `Model/Entities/` | Модели за потребители, услуги, заявки, оферти и отзиви; статуси и модели за SQL изгледите |
| `Model/Data/AppDbContext.cs` | EF Core конфигурация на таблиците и начални видове услуги |
| `Model/Data/Migrations/` | Миграции за създаване на схемата и SQL обектите |
| `Model/Data/Sql/SqlObjects.cs` | SQL дефиниции на процедурите, изгледите и табличния тип |
| `Controllers/` | По един CRUD контролер за всяка от шестте таблици; отделно контролер за регистрация и вход |
| `Infrastructure/Auth/` | JWT токени, роли и claims |
| `Infrastructure/Errors/` | Централно преобразуване на грешки към ProblemDetails |
| `View/DTOs/` | Данни за вход и изход; хешът и телефонът не се връщат от Auth API |
| `Model/Services/` | Бизнес логика за вход и управление на видовете услуги |
| `Database/02_objects.sql` | SQL скрипт за обектите от стъпка 8 |
| `Program.cs` | Регистрация на базата и настройка на API и Swagger UI |

## Стартиране

Нужно е .NET 10 SDK и SQL Server LocalDB (включен например с Visual Studio).

1. Отворете `FireSafety.sln` в Visual Studio или терминал в главната папка на хранилището.
2. Проверете `appsettings.json` за връзката `ConnectionStrings:Default`. Текущата настройка използва LocalDB и базата `FireSafety`.
3. Настройте локални User Secrets за JWT ключа и паролата на примерните акаунти:

   ```powershell
   dotnet user-secrets init --project FireSafety.Api
   $jwtKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   dotnet user-secrets set "Jwt:Key" $jwtKey --project FireSafety.Api
   dotnet user-secrets set "Seed:DemoPassword" "избери-своя-парола" --project FireSafety.Api
   ```

   Не записвайте JWT ключа или паролата в Git.
4. Създайте или актуализирайте базата от Package Manager Console:

   ```powershell
   Update-Database -Project FireSafety.Api -StartupProject FireSafety.Api
   ```

   Или с .NET CLI:

   ```powershell
   dotnet ef database update --project FireSafety.Api --startup-project FireSafety.Api
   ```

5. Стартирайте проекта `FireSafety.Api` с профил `https`. В Development Swagger UI е достъпен на `/swagger`. След вход копирайте само стойността на токена в бутона **Authorize**.

При зададена `Seed:DemoPassword` в Development се създават акаунтите `admin@firesafety.local`, `client@firesafety.local` и `specialist@firesafety.local`. Паролата им е тази от User Secrets.

## База данни

Миграцията `InitialCreate` създава шестте таблици от заданието: `Users`, `FireServiceTypes`, `SpecialistFireServiceTypes`, `SafetyRequests`, `Offers` и `Reviews`. Миграцията `SqlObjects` добавя `dbo.IdListType`, процедурите `usp_AcceptOffer`, `usp_AddReview`, `usp_SetFireSpecialistServiceTypes` и изгледите `vw_OpenSafetyRequests`, `vw_FireSpecialistProfiles`.

Изгледите не връщат телефон или точен адрес. EF Core поддържа допълнителната системна таблица `__EFMigrationsHistory` за приложените миграции.

ER диаграмата на шестте таблици е в [`doc/database-diagram.md`](../doc/database-diagram.md). CRUD крайните точки са достъпни само за администратор; `FireServiceTypes` пази съществуващото публично четене и административно управление. `Users` отговорите никога не включват хеш на паролата.

За да я отворите директно от Solution Explorer, визуалното копие е `Database/FireSafetyDatabaseDiagram.svg`.

## Стъпки 10b, 10c и 10d

- `RequestsController` и `RequestWorkflowService`: клиентът създава, редактира и отказва свои отворени заявки; специалистът вижда отворените заявки в своя вид услуга и може да приключва възложените му; администраторът вижда всички. Точният адрес и телефонът се връщат само на собственика, администратора и специалиста с приета оферта.
- `OffersWorkflowController` и `OfferWorkflowService`: специалистът изпраща и оттегля оферти; клиентът вижда офертите по собствена заявка и приема една чрез `usp_AcceptOffer`, която атомарно назначава заявката и отхвърля останалите оферти.
- `AdminController` и `AdminService`: администраторът филтрира потребителите по роля и блокиран статус и блокира/отблокира клиент или специалист. Блокиран потребител не може да влезе.
- `POST /api/v1/requests/{id}/reviews` използва `usp_AddReview`, която допуска само отзив за завършена заявка от нейния клиент.

Миграцията `AddUserBlocking` добавя `Users.IsBlocked`. Прилагайте я с `Update-Database` преди използване на административните операции. Примерите за ръчно изпълнение са в `FireSafety.Api.http`; задайте `@DemoPassword` на стойността от User Secrets.

Деактивираните видове услуги не се изтриват от базата, защото могат да бъдат свързани със заявки или специалисти.
