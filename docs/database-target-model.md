# Одобрен целеви модел на базата — Q6

## Статус и граници

Потребителят одобри като начална цел структурата по-долу след решенията Q1–Q5 и Q7. Това е бъдещият модел, а не текущата схема или разрешение за създаване/прилагане на миграции. Промените по реализацията се възлагат отделно. Следващи изменения се обсъждат и документират.

**21 бизнес + 7 стандартни Identity таблици = 28 приложни таблици.** Служебната `__EFMigrationsHistory` е допълнителна. Преходни legacy/архивни структури може да останат до проверен пренос; 28 не е условие за незабавен DROP.

Текущата схема е в [database.md](database.md) и [database-diagram.md](database-diagram.md). За конфликти, данни и последователност вижте [database-change-plan.md](database-change-plan.md); продуктовите правила и Q4 са в [project-specification.md](project-specification.md).

## Identity и акаунти

Запазват се `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`. Запазват се стандартните Identity ключове, password hashes, stamps и връзки; няма отделни Customer/Admin таблици.

`ApplicationUser` запазва `FirstName`, `LastName`, `PhoneNumber`, `CreatedAtUtc`, `IsActive` и получава `IsBlockPending`. Одобрените входни правила са Q4. Legacy ограниченията се променят едва след диагностика; например историческо име над 50 символа не се отрязва автоматично.

- `IsActive=true, IsBlockPending=false`: няма заявено блокиране.
- `IsActive=true, IsBlockPending=true`: новата работа и клиентските защитени действия са забранени; допуска се само договореното довършване на вече приетите поръчки/назначената доставка. Това състояние не запазва Customer правата.
- Окончателно блокиране: `IsActive=false`, приключено pending състояние и прекратени активни сесии. При липса на текуща работа настъпва веднага.
- При собственик чакаме всички вече приети поръчки да стигнат „Готова за вземане“; при доставчик — приключването на назначената доставка. Заявяването и приключването се координират с конкурентните checkout/accept/claim действия; enum/flag сам не налага процеса.
- Admin има само Admin. Стандартната релация за роли остава; валидните комбинации се налагат и на сървъра. Без масово преназначаване на legacy роли.

Не се добавят нови продуктови преходи за блокирането. Вече договореният административен неуспех при неполучена след вземане поръчка остава приложим; не се дава на Admin право за „Доставена“.

## Бизнес таблици и целеви полета

Таблицата е описание на целта. Запазените имена не означават запазване на старите продуктови ограничения. Използват се настоящите типове/FK, освен одобрените промени; имената на новите технически колони са за конкретизиране в миграционния дизайн, без разширяване на обхвата.

| № | Таблица | Целеви полета |
| --- | --- | --- |
| 1 | `DeliveryArea` | `Id`, `Name`, `NormalizedName`, `IsActive` |
| 2 | `CustomerAddress` | `Id`, `UserId`, `DeliveryAreaId`, `StreetAddress`, `Entrance`, `Floor`, `Apartment`, `DeliveryInstructions` |
| 3 | `Restaurant` | `Id`, `Name`, `Slug`, `Description`, `Address`, `PhoneNumber`, `ImagePath`, `ApprovalStatus`, `IsActive`, `IsAcceptingOrders`, `CreatedAtUtc`, `RowVersion`, `OwnerId`, `DeliveryAreaId`, `DeliveryFee` |
| 4 | `RestaurantWorkingPeriod` | `Id`, `RestaurantId`, `DayOfWeek`, `OpensAt`, `ClosesAt` |
| 5 | `RestaurantDeliveryArea` | `RestaurantId`, `DeliveryAreaId`, `IsActive` |
| 6 | `CourierProfile` | `UserId`, `ApprovalStatus`, `VehicleType`, `IsAvailable`, `CreatedAtUtc`, `ApprovedAtUtc`, `RowVersion`, `IsActive` |
| 7 | `CourierDeliveryArea` | `CourierId`, `DeliveryAreaId` |
| 8 | `RestaurantApprovalHistory` | `Id`, `RestaurantId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 9 | `CourierApprovalHistory` | `Id`, `CourierId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 10 | `MenuCategory` | `Id`, `Name`, `NormalizedName`, `IsActive`, `DisplayOrder`, `RestaurantId` |
| 11 | `Dish` | `Id`, `MenuCategoryId`, `Name`, `Description`, `ImagePath`, `IsActive`, `IsAvailable`, `DisplayOrder`, `CreatedAtUtc`, `RowVersion`, `Price`, `PortionText` |
| 12 | `Cart` | `Id`, `UserId`, `RestaurantId`, `UpdatedAtUtc`, `RowVersion` |
| 13 | `CartItem` | `Id`, `CartId`, `Quantity`, `DishId` |
| 14 | `Order` | `Id`, `OrderNumber`, `CustomerId`, `RestaurantId`, `Status`, `Subtotal`, `DeliveryFee`, `TotalAmount`, `CurrencyCode`, `CustomerNote`, `CreatedAtUtc`, `CheckoutToken`, `CheckoutRequestHash`, `RestaurantNameSnapshot`, `PickupCitySnapshot`, `PickupAddressSnapshot`, `PickupPhoneSnapshot`, `RowVersion` |
| 15 | `OrderDeliveryAddress` | `OrderId`, `DeliveryAreaId`, `RecipientName`, `PhoneNumber`, `CityName`, `AreaName`, `StreetAddress`, `Building`, `Entrance`, `Floor`, `Apartment`, `DeliveryInstructions` |
| 16 | `OrderItem` | `Id`, `OrderId`, `DishName`, `Quantity`, `LineTotal`, `DishId`, `UnitPrice` |
| 17 | `OrderStatusHistory` | `Id`, `OrderId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |
| 18 | `Payment` | `Id`, `OrderId`, `Method`, `Status`, `Amount`, `CurrencyCode`, `CollectedAtUtc`, `CollectedByUserId`, `RowVersion` |
| 19 | `Delivery` | `Id`, `OrderId`, `CourierId`, `DeliveryAreaId`, `Status`, `CreatedAtUtc`, `AssignedAtUtc`, `PickedUpAtUtc`, `DeliveredAtUtc`, `RowVersion` |
| 20 | `DeliveryAssignmentHistory` | `Id`, `DeliveryId`, `CourierId`, `AssignedAtUtc`, `ReleasedAtUtc`, `ReleaseReason` |
| 21 | `DeliveryStatusHistory` | `Id`, `DeliveryId`, `FromStatus`, `ToStatus`, `ChangedByUserId`, `ChangedAtUtc`, `Reason` |

`OrderDeliveryAddress.Building` и останалите исторически адресни полета се запазват за четене на стари snapshots, независимо че няма отделно Building поле във формуляра/CustomerAddress. Не се променят изпратени адреси при премахване на клиентски адрес.

`OrderItem.UnitPrice` е порционната цена за нови поръчки; `LineTotal = UnitPrice * Quantity`. Няма автоматично преобразуване на исторически вариант/добавки към нова единична цена. Старите snapshots и текстове се запазват чрез отделно одобрен пренос, преходно четене или архив.

В `DeliveryAssignmentHistory` са нужни извършители на поемане и освобождаване. Сегашната таблица няма отделни actor FK за всяко действие; необходимото техническо допълнение се описва в миграционния дизайн, включително неизвестните legacy извършители. Не се предполага, че CourierId е авторът на административно освобождаване.

## Връзки и ограничения

- `Restaurant.OwnerId → AspNetUsers.Id` с unique OwnerId: един owner/един ресторант. Текущи конфликти блокират преноса; не се избира първият owner.
- София е единственият град; `City` отпада. `DeliveryArea` съдържа официално сверени 24 района с уникално нормализирано име. `Restaurant.DeliveryAreaId` е районът на физическия адрес, а `RestaurantDeliveryArea` е покритието за доставка.
- `CustomerAddress → User, DeliveryArea`; CustomerAddress няма Label/IsDefault/Building. Улица и номер са в StreetAddress; Entrance/Floor/Apartment/DeliveryInstructions са незадължителни.
- `RestaurantWorkingPeriod` запазва Id и има UNIQUE RestaurantId/DayOfWeek, ден 0..6 и ClosesAt > OpensAt. Липсващ запис означава почивен ден. Няма нощни интервали.
- Свързващите таблици за райони запазват съставните си ключове. Не се премахват механично NONCLUSTERED настройките при дълги Identity ключове.
- `MenuCategory.RestaurantId → Restaurant.Id`; уникално NormalizedName в ресторанта. Отделна Menu таблица няма.
- `Dish.MenuCategoryId → MenuCategory.Id`; Price и PortionText заменят вариантите. Снимката е URL; алергените са текст в Description.
- `Cart.UserId` е unique; RestaurantId може да е NULL за празна количка. `CartItem → Cart, Dish`; цяло Quantity 1..99. Всички позиции са от ресторанта на количката, проверено в услугата.
- `Order → Customer, Restaurant`; OrderNumber и CheckoutToken са unique. Запазват се hash защитата, snapshots, сумите, валутата и RowVersion.
- `OrderDeliveryAddress.OrderId` е PK/FK; пази получател, район и адрес като snapshot. Няма FK към CustomerAddress.
- `OrderItem → Order, Dish`; запазва копие на името и цената. Използваното ястие се деактивира, а не се изтрива.
- `Payment.OrderId` и `Delivery.OrderId` са unique. CashOnDelivery остава единственият метод.
- Най-много една активна доставка на Courier и едно отворено назначаване на Delivery; запазват се concurrency и filtered-index защитите със съгласувани enum значения.
- Историите запазват връзките си към поръчка/доставка/кандидатура и извършителите. Причини, моменти и вече получени пари не се заличават.
- Домейн FK са NO ACTION; Identity cascade връзките остават стандартните. Историческите записи не се изтриват през приложението.

Новите входни стойности спазват одобрения Q4: име/фамилия 2–50, restaurant/dish имена 2–100, category име 2–50, ресторантско описание 10–1000, описание на ястие 5–1000, PortionText 1–50, Dish.Price 0,01–999,99 EUR, ресторантска такса 0–99,99 EUR и Quantity 1–99. Парите са decimal с два знака. Съществуващите финансови snapshots не получават механично нови максимуми.

## Какво отпада от целевия модел

City, RestaurantStaff, RestaurantScheduleException, RestaurantScheduleExceptionPeriod, CuisineType, RestaurantCuisineType, Menu, DishVariant, DishOptionGroup, DishOption, Allergen, DishAllergen, DishOptionAllergen, CartItemOption, OrderItemOption, Review, ReviewReply, SupportTicket, SupportTicketMessage, Notification и AuditLog: общо 21 от настоящите 42 бизнес таблици.

Отпадат минималната сума, таксите по райони, отделните ETA полета, ClosesNextDay, клиентските Label/IsDefault/Building и бележките към отделни cart/order позиции за новия модел. Премахването на legacy колони/таблици е след одобрен retention план, не вследствие само на този списък.

## Оставащо продуктово уточнение преди реализацията

За вече изпратени, но неприети поръчки „Нова“ при спрян ресторант или заявено/окончателно блокиране на собственика няма договорена обработка. Q7 разрешава довършване само на вече приетите. Уточнението е в [спецификацията](project-specification.md); не се добавят автоматична отмяна, статус или права по предположение. То не променя одобрения списък таблици, но се решава преди съответната реализация.

## Конкретна следваща задача за Codex — технически дизайн, без DB промени

Работи в подходящ отделен branch и запази потребителските промени. Прочети AGENTS, спецификацията, този модел, текущата схема и миграционния план.

1. Свери целевите 21 бизнес/7 Identity таблици с действителните entities/context/migrations, seeder, тестове и SQL. Опиши всяка column/FK/index/check промяна.
2. Подготви точен schema дизайн: нови имена/типове/nullability/defaults, Q4 към DataConstants, IsBlockPending и courier IsActive, assignment actor полета, снимки/URL и адресни snapshots. Не измисляй ограничения за непосочени полета.
3. Предложи явен source→target enum mapping за Order/Delivery/Payment и histories, без пренареждане на старите числа и без предполагаемо успешно доставяне.
4. Подготви списък на конфликтните legacy данни за отделна разрешена инвентаризация: owner, варианти/цени, такси, райони, графици, роли, snapshots и отпадащи данни. Не се свързвай към приложната база и не изтривай/сливай записи.
5. Раздели реализацията на expand, одобрен backfill, ограничения и contract, с критерии за SQL upgrade проверки, атомарност, seeding и запазване на историята.

Резултатът е Markdown технически дизайн и отчет за неизяснените legacy mappings. Не създавай миграции или код, не редактирай SQL/config/secrets и не прилагай база в тази следваща подготвителна задача. Реализацията се възлага отделно след преглед на конкретния дизайн.
