# Проектный словарь первой редакции

Для работающего стенда используйте [фактическую структуру SQL и InfluxDB](14-runtime-data.md).

Сгенерировано из `tools/build_databases.py`. SQL Server. PK — первичный ключ; FK — локальный внешний ключ; UK — уникальность; EXT — идентификатор другой системы без межбазового FK. NULL указан явно, прочие поля обязательны. IDENTITY — автоинкремент. Значения, включая UTC-время и начальные флаги, задаёт приложение; неявных DEFAULT нет.

## IdentityDb

### Users

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| Username | nvarchar(64) | — |
| NormalizedUsername | nvarchar(64) | UK |
| PasswordHash | nvarchar(512) | — |
| Role | varchar(5) | — |
| CreatedAt | datetime2(3) | — |

- UNIQUE: NormalizedUsername.
- CHECK: `Role IN ('User', 'Admin')`.
- CHECK: `LEN(LTRIM(RTRIM(Username))) > 0`.
- CHECK: `LEN(NormalizedUsername) > 0`.

### UserProfiles

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| UserId | int | PK FK |
| AvatarUrl | nvarchar(max) | — |
| Description | nvarchar(60) | — |
| Email | nvarchar(254) | — |
| Country | nvarchar(100) | — |
| City | nvarchar(100) | — |
| Street | nvarchar(200) | — |
| House | nvarchar(32) | — |
| Apartment | nvarchar(32) | — |
| PickupPoint | nvarchar(300) | — |
| ShowFavorites | bit | — |
| ShowOrderHistory | bit | — |
| ShowStats | bit | — |


### OutboxMessages — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| EventId | uniqueidentifier | PK |
| EventType | varchar(64) | — |
| SchemaVersion | int | — |
| EntityId | int | — |
| ActorUserId | int | NULL EXT |
| OccurredAt | datetime2(3) | — |
| PayloadJson | nvarchar(max) | — |
| TraceParent | varchar(55) | NULL |
| TraceState | varchar(512) | NULL |
| PublishedAt | datetime2(3) | NULL |
| Attempts | int | — |
| NextAttemptAt | datetime2(3) | — |
| LastErrorCode | varchar(64) | NULL |

- CHECK: `SchemaVersion > 0`.
- CHECK: `Attempts >= 0`.
- CHECK: `ISJSON(PayloadJson) = 1`.
- INDEX: NextAttemptAt, OccurredAt; WHERE PublishedAt IS NULL.

- Связь: Users.Id (1) → UserProfiles.UserId (0..1), ON DELETE CASCADE.

## StoreDb

### Books

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| Title | nvarchar(300) | — |
| Author | nvarchar(200) | — |
| Price | bigint | — |
| Stock | int | — |
| Description | nvarchar(1000) | — |
| ImageUrl | nvarchar(max) | — |
| CreatedAt | datetime2(3) | — |
| IsHidden | bit | — |
| DeletedAt | datetime2(3) | NULL |
| RowVersion | rowversion | — |

- CHECK: `Price >= 0`.
- CHECK: `Stock >= 0`.
- CHECK: `LEN(LTRIM(RTRIM(Title))) > 0`.
- CHECK: `LEN(LTRIM(RTRIM(Author))) > 0`.

### Orders

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| UserId | int | EXT |
| Date | datetime2(3) | — |
| TotalPrice | bigint | — |
| DeliveryAddress | nvarchar(1000) | — |
| IdempotencyKey | uniqueidentifier | — |
| RequestHash | binary(32) | — |
| StatisticsEventId | uniqueidentifier | — |

- UNIQUE: UserId, IdempotencyKey.
- CHECK: `TotalPrice >= 0`.
- CHECK: `LEN(LTRIM(RTRIM(DeliveryAddress))) > 0`.
- INDEX: UserId, Date DESC.

### OrderItems

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| OrderId | int | FK |
| BookId | int | FK |
| Quantity | int | — |
| PriceAtMoment | bigint | — |

- UNIQUE: OrderId, BookId.
- CHECK: `Quantity > 0`.
- CHECK: `PriceAtMoment >= 0`.
- INDEX: BookId.

### OutboxMessages — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| EventId | uniqueidentifier | PK |
| EventType | varchar(64) | — |
| SchemaVersion | int | — |
| EntityId | int | — |
| ActorUserId | int | NULL EXT |
| OccurredAt | datetime2(3) | — |
| PayloadJson | nvarchar(max) | — |
| TraceParent | varchar(55) | NULL |
| TraceState | varchar(512) | NULL |
| PublishedAt | datetime2(3) | NULL |
| Attempts | int | — |
| NextAttemptAt | datetime2(3) | — |
| LastErrorCode | varchar(64) | NULL |

- CHECK: `SchemaVersion > 0`.
- CHECK: `Attempts >= 0`.
- CHECK: `ISJSON(PayloadJson) = 1`.
- INDEX: NextAttemptAt, OccurredAt; WHERE PublishedAt IS NULL.

- Связь: Orders.Id (1) → OrderItems.OrderId (0..*), ON DELETE NO ACTION.
- Связь: Books.Id (1) → OrderItems.BookId (0..*), ON DELETE NO ACTION.

## CommunityDb

### BookStates — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| BookId | int | PK EXT |
| IsDeleted | bit | — |


### Comments

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| BookId | int | FK EXT |
| UserId | int | EXT |
| Author | nvarchar(64) | — |
| Text | nvarchar(1000) | — |
| Rating | tinyint | — |
| CreatedAt | datetime2(3) | — |
| Version | bigint | — |

- UNIQUE: BookId, UserId.
- CHECK: `Rating BETWEEN 0 AND 10`.
- CHECK: `Version > 0`.
- INDEX: UserId.

### CommentVotes

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| CommentId | int | FK |
| UserId | int | EXT |
| Value | smallint | — |
| CreatedAt | datetime2(3) | — |

- UNIQUE: CommentId, UserId.
- CHECK: `Value IN (-1, 1)`.

### CommentReports

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| CommentId | int | FK |
| UserId | int | EXT |
| Status | varchar(16) | — |
| CreatedAt | datetime2(3) | — |

- UNIQUE: CommentId, UserId.
- CHECK: `Status = 'Open'`.

### FavoriteBooks

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| Id | int | PK IDENTITY |
| BookId | int | FK EXT |
| UserId | int | EXT |
| CreatedAt | datetime2(3) | — |

- UNIQUE: UserId, BookId.
- INDEX: BookId.

### OutboxMessages — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| EventId | uniqueidentifier | PK |
| EventType | varchar(64) | — |
| SchemaVersion | int | — |
| EntityId | int | — |
| ActorUserId | int | NULL EXT |
| OccurredAt | datetime2(3) | — |
| PayloadJson | nvarchar(max) | — |
| TraceParent | varchar(55) | NULL |
| TraceState | varchar(512) | NULL |
| PublishedAt | datetime2(3) | NULL |
| Attempts | int | — |
| NextAttemptAt | datetime2(3) | — |
| LastErrorCode | varchar(64) | NULL |

- CHECK: `SchemaVersion > 0`.
- CHECK: `Attempts >= 0`.
- CHECK: `ISJSON(PayloadJson) = 1`.
- INDEX: NextAttemptAt, OccurredAt; WHERE PublishedAt IS NULL.

### ProcessedMessages — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| EventId | uniqueidentifier | PK |
| EventType | varchar(64) | — |
| ActorUserId | int | NULL EXT |
| ProcessedAt | datetime2(3) | — |


- Связь: BookStates.BookId (1) → Comments.BookId (0..*), ON DELETE NO ACTION.
- Связь: BookStates.BookId (1) → FavoriteBooks.BookId (0..*), ON DELETE NO ACTION.
- Связь: Comments.Id (1) → CommentVotes.CommentId (0..*), ON DELETE CASCADE.
- Связь: Comments.Id (1) → CommentReports.CommentId (0..*), ON DELETE CASCADE.

## StatisticsDb

### RegisteredUsers

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| UserId | int | PK EXT |
| RegisteredAt | datetime2(3) | — |


### OrderFacts

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| OrderId | int | PK EXT |
| UserId | int | EXT |
| OrderedAt | datetime2(3) | — |
| TotalPrice | bigint | — |
| BooksCount | int | — |

- CHECK: `TotalPrice >= 0`.
- CHECK: `BooksCount > 0`.
- INDEX: UserId.

### ReviewFacts

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| CommentId | int | PK EXT |
| UserId | int | EXT |
| BookId | int | EXT |
| Rating | tinyint | — |
| Version | bigint | — |
| IsDeleted | bit | — |
| OccurredAt | datetime2(3) | — |

- CHECK: `Rating BETWEEN 0 AND 10`.
- CHECK: `Version > 0`.
- INDEX: UserId; WHERE IsDeleted = 0.

### ProcessedMessages — техническая таблица

| Поле | Тип SQL Server | Назначение ключа / NULL |
|---|---|---|
| EventId | uniqueidentifier | PK |
| EventType | varchar(64) | — |
| ActorUserId | int | NULL EXT |
| ProcessedAt | datetime2(3) | — |



