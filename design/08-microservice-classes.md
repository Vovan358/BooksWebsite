# Диаграммы классов микросервисов первой редакции

[Четыре UML по действующему коду](diagrams/new%20draw%20io/microservices.drawio) и [пояснения](15-task-audit.md). Ниже сохранена история первоначального проектирования.

Проектирование, не реализация. Четыре листа `diagrams/draw io/microservices.drawio`; PNG в `diagrams/png/`. Цвета слоёв соответствуют README преподавателя. Все классы — проектируемые, не утверждение об их наличии в текущем backend.

Поля и операции разделены в UML-блоках. `+` — public, `-` — private, `#` — protected. Пунктирная открытая стрелка — зависимость; пунктир с пустым треугольником — реализация интерфейса; сплошная линия с кратностью — ассоциация. Встроенные типы ASP.NET Core, EF Core, RabbitMQ и OpenTelemetry не разворачиваются.

Для публичных профилей Caller может отсутствовать; приватность проверяется и для гостя. Адрес доставки включается только для владельца/Admin; у остальных поле исключается из JSON. Бизнес-методы получают Caller/UserId явно; HttpContext остаётся на входном слое. Worker создаёт область DI для scoped-сервисов. OutboxWriter использует тот же DbContext и транзакцию, что бизнес-изменение. BookWriteGuard/FactWriter выполняются внутри транзакции вызывающего сервиса.

Политики JWT/Admin и служебные ключи применяются на контроллерах через AccessGuards/конфигурацию ASP.NET. Диаграммы не содержат серверных реализаций. Общие контракты на нескольких листах имеют одинаковый смысл, но не создают общей БД или пятого сервиса.

## 01. IdentityService

37 типов; 60 связей.

### Контракты · DTO / события

**Caller** (record)

```text
+ UserId: int
+ Username: string
+ IsAdmin: bool
```

**Page<T>** (record)

```text
+ Items: IReadOnlyList<T>
+ PageNumber: int
+ PageSize: int
+ TotalItems: int
```

**ListQuery** (record)

```text
+ Search: string?
+ SortBy: string
+ Descending: bool
+ PageNumber: int
+ PageSize: int
```

**ApiError** (record)

```text
+ Code: string
+ Message: string
+ TraceId: string
+ Errors: Dictionary<string, string[]>?
```

**RegisterRequest** (record)

```text
+ Username: string
+ Password: string
```

**LoginRequest** (record)

```text
+ Username: string
+ Password: string
```

**AuthResponse** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ Token: string
+ ExpiresAt: DateTime
```

**RegistrationResponse** (record)

```text
+ UserId: int
+ Username: string
+ StatisticsEventId: Guid
```

**UpdateProfileRequest** (record)

```text
+ AvatarUrl: string
+ Description: string
+ Email: string
+ Country: string
+ City: string
+ Street: string
+ House: string
+ Apartment: string
+ PickupPoint: string
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**PrivateProfileResponse** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ CreatedAt: DateTime
+ AvatarUrl: string
+ Description: string
+ Email: string
+ Country: string
+ City: string
+ Street: string
+ House: string
+ Apartment: string
+ PickupPoint: string
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**PublicProfileResponse** (record)

```text
+ UserId: int
+ Username: string
+ AvatarUrl: string
+ Description: string
+ CreatedAt: DateTime
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**ProfileAccessResponse** (record)

```text
+ Exists: bool
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**UserSummary** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ CreatedAt: DateTime
```

**EventEnvelope<T>** (record)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ Payload: T
+ TraceParent: string?
+ TraceState: string?
```

**UserRegistered** (record)

```text
+ UserId: int
+ RegisteredAt: DateTime
```

### Вход · контроллеры / workers

**ApiExceptionHandler** (class)

```text
- logger: ILogger<ApiExceptionHandler>
+ TryHandleAsync(http: HttpContext, error: Exception, ct: CancellationToken): ValueTask<bool>
```

**AccessGuards** (static)

```text
+ RequireCaller(user: ClaimsPrincipal): Caller
+ RequireAdmin(user: ClaimsPrincipal): Caller
+ RequireServiceKey(http: HttpContext): void
```

**AuthController** (class)

```text
- auth: AuthService
+ Register(request: RegisterRequest): Task<ActionResult<RegistrationResponse>>
+ Login(request: LoginRequest): Task<ActionResult<AuthResponse>>
```

**ProfileController** (class)

```text
- profiles: ProfileService
+ GetMine(): Task<ActionResult<PrivateProfileResponse>>
+ UpdateMine(request: UpdateProfileRequest): Task<ActionResult<PrivateProfileResponse>>
+ GetPublic(userId: int): Task<ActionResult<PublicProfileResponse>>
```

**AdminUsersController** (class)

```text
- directory: UserDirectoryService
+ List(query: ListQuery): Task<ActionResult<Page<UserSummary>>>
```

**InternalUsersController** (class)

```text
- profiles: ProfileService
- directory: UserDirectoryService
+ GetAccess(userId: int): Task<ActionResult<ProfileAccessResponse>>
+ GetMany(ids: int[]): Task<ActionResult<UserSummary[]>>
+ SearchIds(search: string): Task<ActionResult<int[]>>
```

**OutboxWorker** (BackgroundService)

```text
- scopes: IServiceScopeFactory
# ExecuteAsync(ct: CancellationToken): Task
```

### Бизнес-логика

**AuthService** (class)

```text
- db: IdentityDbContext
- passwords: PasswordHashService
- tokens: JwtTokenService
- outbox: OutboxWriter
+ RegisterAsync(request: RegisterRequest): Task<RegistrationResponse>
+ LoginAsync(request: LoginRequest): Task<AuthResponse>
- NormalizeUsername(username: string): string
```

**ProfileService** (class)

```text
- db: IdentityDbContext
+ GetMineAsync(caller: Caller): Task<PrivateProfileResponse>
+ UpdateAsync(caller: Caller, request: UpdateProfileRequest): Task<PrivateProfileResponse>
+ GetPublicAsync(userId: int): Task<PublicProfileResponse>
+ GetAccessAsync(userId: int): Task<ProfileAccessResponse>
```

**UserDirectoryService** (class)

```text
- db: IdentityDbContext
+ ListAsync(query: ListQuery): Task<Page<UserSummary>>
+ GetManyAsync(ids: int[]): Task<UserSummary[]>
+ SearchIdsAsync(search: string): Task<int[]>
```

**OutboxDispatcher** (class)

```text
- store: OutboxStore
- publisher: IEventPublisher
+ DispatchDueAsync(ct: CancellationToken): Task
```

### Инфраструктура

**TelemetrySetup** (static)

```text
+ Configure(services: IServiceCollection, config: IConfiguration): void
```

**PasswordHashService** (class)

```text
- hasher: IPasswordHasher<User>
+ Hash(user: User, password: string): string
+ Verify(user: User, password: string): bool
```

**JwtTokenService** (class)

```text
- signingKey: RSA
- lifetime: TimeSpan
+ Issue(user: User): AuthResponse
```

**IEventPublisher** (interface)

```text
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

**RabbitMqPublisher** (class)

```text
- connection: IConnection
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

### Доступ к данным

**OutboxWriter** (class)

```text
- db: IdentityDbContext
+ Add<T>(event: EventEnvelope<T>): void
```

**OutboxStore** (class)

```text
- scopes: IServiceScopeFactory
+ GetDueAsync(limit: int): Task<OutboxMessage[]>
+ MarkPublishedAsync(eventId: Guid): Task
+ RecordFailureAsync(eventId: Guid, code: string): Task
```

**IdentityDbContext** (DbContext)

```text
+ Users: DbSet<User>
+ UserProfiles: DbSet<UserProfile>
+ OutboxMessages: DbSet<OutboxMessage>
+ SaveChangesAsync(ct: CancellationToken): Task<int>
# OnModelCreating(model: ModelBuilder): void
```

### Доменные сущности

**User** (entity)

```text
+ Id: int
+ Username: string
+ NormalizedUsername: string
+ PasswordHash: string
+ Role: string
+ CreatedAt: DateTime
```

**UserProfile** (entity)

```text
+ UserId: int
+ AvatarUrl: string
+ Description: string
+ Email: string
+ Country: string
+ City: string
+ Street: string
+ House: string
+ Apartment: string
+ PickupPoint: string
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**OutboxMessage** (entity)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ PayloadJson: string
+ TraceParent: string?
+ TraceState: string?
+ PublishedAt: DateTime?
+ Attempts: int
+ NextAttemptAt: DateTime
+ LastErrorCode: string?
```

## 02. StoreService

43 типов; 75 связей.

### Контракты · DTO / события

**Caller** (record)

```text
+ UserId: int
+ Username: string
+ IsAdmin: bool
```

**Page<T>** (record)

```text
+ Items: IReadOnlyList<T>
+ PageNumber: int
+ PageSize: int
+ TotalItems: int
```

**ListQuery** (record)

```text
+ Search: string?
+ SortBy: string
+ Descending: bool
+ PageNumber: int
+ PageSize: int
```

**ApiError** (record)

```text
+ Code: string
+ Message: string
+ TraceId: string
+ Errors: Dictionary<string, string[]>?
```

**ProfileAccessResponse** (record)

```text
+ Exists: bool
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**UserSummary** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ CreatedAt: DateTime
```

**BookUpsertRequest** (record)

```text
+ Title: string
+ Author: string
+ Price: long
+ Stock: int
+ Description: string
+ ImageUrl: string
+ IsHidden: bool
+ RowVersion: byte[]?
```

**BookBaseResponse** (record)

```text
+ Id: int
+ Title: string
+ Author: string
+ Price: long
+ Stock: int
+ Description: string
+ ImageUrl: string
+ CreatedAt: DateTime
+ IsHidden: bool
+ IsDeleted: bool
+ RowVersion: byte[]
```

**BookSocialSummary** (record)

```text
+ BookId: int
+ CommentsCount: int
+ AverageRating: double?
+ FavoritesCount: int
```

**BookResponse** (record)

```text
+ Book: BookBaseResponse
+ Available: bool
+ SoldCount: long
+ Social: BookSocialSummary?
+ SocialAvailable: bool
```

**OrderLineRequest** (record)

```text
+ BookId: int
+ Quantity: int
```

**CreateOrderRequest** (record)

```text
+ Items: OrderLineRequest[]
+ DeliveryAddress: string
+ IdempotencyKey: Guid
```

**OrderLineResponse** (record)

```text
+ BookId: int
+ Title: string
+ Author: string
+ ImageUrl: string
+ Quantity: int
+ PriceAtMoment: long
```

**OrderResponse** (record)

```text
+ Id: int
+ UserId: int
+ Date: DateTime
+ TotalPrice: long
+ Items: OrderLineResponse[]
+ DeliveryAddress: string?
+ StatisticsEventId: Guid
```

**MutationReceipt** (record)

```text
+ EventIds: Guid[]
```

**EventEnvelope<T>** (record)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ Payload: T
+ TraceParent: string?
+ TraceState: string?
```

**OrderCreated** (record)

```text
+ OrderId: int
+ UserId: int
+ OrderedAt: DateTime
+ TotalPrice: long
+ BooksCount: int
```

**BookDeleted** (record)

```text
+ BookId: int
+ DeletedAt: DateTime
```

### Вход · контроллеры / workers

**ApiExceptionHandler** (class)

```text
- logger: ILogger<ApiExceptionHandler>
+ TryHandleAsync(http: HttpContext, error: Exception, ct: CancellationToken): ValueTask<bool>
```

**AccessGuards** (static)

```text
+ RequireCaller(user: ClaimsPrincipal): Caller
+ RequireAdmin(user: ClaimsPrincipal): Caller
+ RequireServiceKey(http: HttpContext): void
```

**BooksController** (class)

```text
- catalog: CatalogService
+ GetAll(): Task<ActionResult<BookResponse[]>>
+ Get(id: int): Task<ActionResult<BookResponse>>
```

**OrdersController** (class)

```text
- orders: OrderService
+ Create(request: CreateOrderRequest): Task<ActionResult<OrderResponse>>
+ Mine(): Task<ActionResult<OrderResponse[]>>
+ ForUser(userId: int): Task<ActionResult<OrderResponse[]>>
```

**AdminStoreController** (class)

```text
- books: BookManagementService
- orders: OrderService
+ Books(query: ListQuery): Task<ActionResult<Page<BookResponse>>>
+ Create(request: BookUpsertRequest): Task<ActionResult<BookResponse>>
+ Update(id: int, request: BookUpsertRequest): Task<ActionResult<BookResponse>>
+ SetHidden(id: int, hidden: bool, version: byte[]): Task<IActionResult>
+ Delete(id: int, version: byte[]): Task<ActionResult<MutationReceipt>>
+ Orders(query: ListQuery): Task<ActionResult<Page<OrderResponse>>>
```

**InternalBooksController** (class)

```text
- catalog: CatalogService
+ Lookup(ids: int[]): Task<ActionResult<BookBaseResponse[]>>
```

**OutboxWorker** (BackgroundService)

```text
- scopes: IServiceScopeFactory
# ExecuteAsync(ct: CancellationToken): Task
```

### Бизнес-логика

**CatalogService** (class)

```text
- db: StoreDbContext
- cache: CatalogCache
- social: CommunityHttpClient
+ GetAllAsync(): Task<BookResponse[]>
+ GetAsync(id: int): Task<BookResponse>
+ GetBaseAsync(ids: int[]): Task<BookBaseResponse[]>
```

**BookManagementService** (class)

```text
- db: StoreDbContext
- outbox: OutboxWriter
- cache: CatalogCache
- catalog: CatalogService
+ ListAsync(query: ListQuery): Task<Page<BookResponse>>
+ CreateAsync(caller: Caller, request: BookUpsertRequest): Task<BookResponse>
+ UpdateAsync(caller: Caller, id: int, request: BookUpsertRequest): Task<BookResponse>
+ SetHiddenAsync(id: int, hidden: bool, version: byte[]): Task
+ DeleteAsync(caller: Caller, id: int, version: byte[]): Task<MutationReceipt>
```

**OrderService** (class)

```text
- db: StoreDbContext
- outbox: OutboxWriter
- identity: IdentityHttpClient
- cache: CatalogCache
- hasher: OrderRequestHasher
+ CreateAsync(caller: Caller, request: CreateOrderRequest): Task<OrderResponse>
+ ForUserAsync(caller: Caller?, userId: int): Task<OrderResponse[]>
+ ListAdminAsync(query: ListQuery): Task<Page<OrderResponse>>
- Map(order: Order, includeAddress: bool): OrderResponse
```

**OutboxDispatcher** (class)

```text
- store: OutboxStore
- publisher: IEventPublisher
+ DispatchDueAsync(ct: CancellationToken): Task
```

### Инфраструктура

**TelemetrySetup** (static)

```text
+ Configure(services: IServiceCollection, config: IConfiguration): void
```

**IdentityHttpClient** (class)

```text
- http: HttpClient
+ GetAccessAsync(userId: int): Task<ProfileAccessResponse>
+ GetUsersAsync(ids: int[]): Task<UserSummary[]>
+ SearchIdsAsync(search: string): Task<int[]>
```

**OrderRequestHasher** (class)

```text
+ Compute(request: CreateOrderRequest): byte[]
```

**CommunityHttpClient** (class)

```text
- http: HttpClient
+ GetSummariesAsync(ids: int[]): Task<BookSocialSummary[]>
```

**IEventPublisher** (interface)

```text
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

**RabbitMqPublisher** (class)

```text
- connection: IConnection
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

### Доступ к данным

**CatalogCache** (class)

```text
- cache: IDistributedCache
+ GetAsync(): Task<BookBaseResponse[]?>
+ SetAsync(books: BookBaseResponse[]): Task
+ InvalidateAsync(): Task
```

**OutboxWriter** (class)

```text
- db: StoreDbContext
+ Add<T>(event: EventEnvelope<T>): void
```

**OutboxStore** (class)

```text
- scopes: IServiceScopeFactory
+ GetDueAsync(limit: int): Task<OutboxMessage[]>
+ MarkPublishedAsync(eventId: Guid): Task
+ RecordFailureAsync(eventId: Guid, code: string): Task
```

**StoreDbContext** (DbContext)

```text
+ Books: DbSet<Book>
+ Orders: DbSet<Order>
+ OrderItems: DbSet<OrderItem>
+ OutboxMessages: DbSet<OutboxMessage>
+ SaveChangesAsync(ct: CancellationToken): Task<int>
# OnModelCreating(model: ModelBuilder): void
```

### Доменные сущности

**Book** (entity)

```text
+ Id: int
+ Title: string
+ Author: string
+ Price: long
+ Stock: int
+ Description: string
+ ImageUrl: string
+ CreatedAt: DateTime
+ IsHidden: bool
+ DeletedAt: DateTime?
+ RowVersion: byte[]
+ EnsurePurchasable(quantity: int): void
+ DecreaseStock(quantity: int): void
+ Hide(hidden: bool): void
+ MarkDeleted(now: DateTime): void
```

**Order** (entity)

```text
+ Id: int
+ UserId: int
+ Date: DateTime
+ TotalPrice: long
+ DeliveryAddress: string
+ IdempotencyKey: Guid
+ RequestHash: byte[]
+ StatisticsEventId: Guid
+ CalculateTotal(items: IReadOnlyList<OrderItem>): long
```

**OrderItem** (entity)

```text
+ Id: int
+ OrderId: int
+ BookId: int
+ Quantity: int
+ PriceAtMoment: long
```

**OutboxMessage** (entity)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ PayloadJson: string
+ TraceParent: string?
+ TraceState: string?
+ PublishedAt: DateTime?
+ Attempts: int
+ NextAttemptAt: DateTime
+ LastErrorCode: string?
```

## 03. CommunityService

48 типов; 87 связей.

### Контракты · DTO / события

**Caller** (record)

```text
+ UserId: int
+ Username: string
+ IsAdmin: bool
```

**Page<T>** (record)

```text
+ Items: IReadOnlyList<T>
+ PageNumber: int
+ PageSize: int
+ TotalItems: int
```

**ListQuery** (record)

```text
+ Search: string?
+ SortBy: string
+ Descending: bool
+ PageNumber: int
+ PageSize: int
```

**ApiError** (record)

```text
+ Code: string
+ Message: string
+ TraceId: string
+ Errors: Dictionary<string, string[]>?
```

**ProfileAccessResponse** (record)

```text
+ Exists: bool
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**UserSummary** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ CreatedAt: DateTime
```

**CreateReviewRequest** (record)

```text
+ BookId: int
+ Text: string
+ Rating: byte
```

**VoteRequest** (record)

```text
+ Value: short
```

**ReviewResponse** (record)

```text
+ Id: int
+ BookId: int
+ UserId: int
+ Author: string
+ Text: string
+ Rating: byte
+ CreatedAt: DateTime
+ Score: int
+ MyVote: short
+ IsReportedByMe: bool
+ ReportsCount: int
```

**ReviewMutationResponse** (record)

```text
+ Review: ReviewResponse
+ StatisticsEventId: Guid
```

**MutationReceipt** (record)

```text
+ EventIds: Guid[]
```

**BookSocialSummary** (record)

```text
+ BookId: int
+ CommentsCount: int
+ AverageRating: double?
+ FavoritesCount: int
```

**BookLookupResponse** (record)

```text
+ Id: int
+ Title: string
+ Author: string
+ Price: long
+ Stock: int
+ Description: string
+ ImageUrl: string
+ CreatedAt: DateTime
+ IsHidden: bool
+ IsDeleted: bool
```

**FavoriteResponse** (record)

```text
+ Book: BookLookupResponse
+ AddedAt: DateTime
+ Social: BookSocialSummary
```

**AdminReviewResponse** (record)

```text
+ Review: ReviewResponse
+ BookTitle: string
```

**EventEnvelope<T>** (record)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ Payload: T
+ TraceParent: string?
+ TraceState: string?
```

**ReviewChanged** (record)

```text
+ CommentId: int
+ BookId: int
+ UserId: int
+ Rating: byte
+ Version: long
+ IsDeleted: bool
+ OccurredAt: DateTime
```

**BookDeleted** (record)

```text
+ BookId: int
+ DeletedAt: DateTime
```

### Вход · контроллеры / workers

**ApiExceptionHandler** (class)

```text
- logger: ILogger<ApiExceptionHandler>
+ TryHandleAsync(http: HttpContext, error: Exception, ct: CancellationToken): ValueTask<bool>
```

**AccessGuards** (static)

```text
+ RequireCaller(user: ClaimsPrincipal): Caller
+ RequireAdmin(user: ClaimsPrincipal): Caller
+ RequireServiceKey(http: HttpContext): void
```

**ReviewsController** (class)

```text
- reviews: ReviewService
+ ForBook(bookId: int): Task<ActionResult<ReviewResponse[]>>
+ Create(request: CreateReviewRequest): Task<ActionResult<ReviewMutationResponse>>
+ Vote(id: int, request: VoteRequest): Task<ActionResult<ReviewResponse>>
+ Report(id: int): Task<ActionResult<ReviewResponse>>
+ Delete(id: int): Task<ActionResult<MutationReceipt>>
```

**FavoritesController** (class)

```text
- favorites: FavoriteService
+ Mine(): Task<ActionResult<FavoriteResponse[]>>
+ ForUser(userId: int): Task<ActionResult<FavoriteResponse[]>>
+ Add(bookId: int): Task<IActionResult>
+ Remove(bookId: int): Task<IActionResult>
```

**AdminReviewsController** (class)

```text
- reviews: ReviewService
+ List(query: ListQuery, onlyReported: bool): Task<ActionResult<Page<AdminReviewResponse>>>
+ Delete(id: int): Task<ActionResult<MutationReceipt>>
+ ClearBook(bookId: int): Task<ActionResult<MutationReceipt>>
```

**InternalSocialController** (class)

```text
- summary: SocialSummaryService
+ Get(ids: int[]): Task<ActionResult<BookSocialSummary[]>>
```

**BookDeletedConsumer** (BackgroundService)

```text
- transport: RabbitMqConsumer
- scopes: IServiceScopeFactory
# ExecuteAsync(ct: CancellationToken): Task
- DispatchAsync(event: EventEnvelope<BookDeleted>): Task
```

**OutboxWorker** (BackgroundService)

```text
- scopes: IServiceScopeFactory
# ExecuteAsync(ct: CancellationToken): Task
```

### Бизнес-логика

**ReviewService** (class)

```text
- db: CommunityDbContext
- guard: BookWriteGuard
- books: StoreHttpClient
- identity: IdentityHttpClient
- outbox: OutboxWriter
+ ForBookAsync(bookId: int, viewerId: int?): Task<ReviewResponse[]>
+ CreateAsync(caller: Caller, request: CreateReviewRequest): Task<ReviewMutationResponse>
+ VoteAsync(caller: Caller, id: int, value: short): Task<ReviewResponse>
+ ReportAsync(caller: Caller, id: int): Task<ReviewResponse>
+ DeleteAsync(caller: Caller, id: int): Task<MutationReceipt>
+ ClearBookAsync(caller: Caller, bookId: int): Task<MutationReceipt>
+ ListAdminAsync(query: ListQuery, onlyReported: bool): Task<Page<AdminReviewResponse>>
```

**FavoriteService** (class)

```text
- db: CommunityDbContext
- guard: BookWriteGuard
- books: StoreHttpClient
- identity: IdentityHttpClient
- summary: SocialSummaryService
+ ForUserAsync(caller: Caller?, userId: int): Task<FavoriteResponse[]>
+ AddAsync(caller: Caller, bookId: int): Task
+ RemoveAsync(caller: Caller, bookId: int): Task
```

**SocialSummaryService** (class)

```text
- db: CommunityDbContext
+ GetAsync(ids: int[]): Task<BookSocialSummary[]>
```

**BookDeletionHandler** (class)

```text
- db: CommunityDbContext
- guard: BookWriteGuard
- outbox: OutboxWriter
+ HandleAsync(event: EventEnvelope<BookDeleted>): Task
```

**OutboxDispatcher** (class)

```text
- store: OutboxStore
- publisher: IEventPublisher
+ DispatchDueAsync(ct: CancellationToken): Task
```

### Инфраструктура

**TelemetrySetup** (static)

```text
+ Configure(services: IServiceCollection, config: IConfiguration): void
```

**IdentityHttpClient** (class)

```text
- http: HttpClient
+ GetAccessAsync(userId: int): Task<ProfileAccessResponse>
+ GetUsersAsync(ids: int[]): Task<UserSummary[]>
+ SearchIdsAsync(search: string): Task<int[]>
```

**StoreHttpClient** (class)

```text
- http: HttpClient
+ GetBooksAsync(ids: int[]): Task<BookLookupResponse[]>
+ RequireBookAsync(bookId: int): Task<BookLookupResponse>
```

**RabbitMqConsumer** (class)

```text
- connection: IConnection
+ RunAsync<T>(handler: Func<EventEnvelope<T>, Task>, ct: CancellationToken): Task
+ AckAsync(deliveryTag: ulong): Task
+ RetryOrDeadLetterAsync(deliveryTag: ulong): Task
```

**IEventPublisher** (interface)

```text
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

**RabbitMqPublisher** (class)

```text
- connection: IConnection
+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task
```

### Доступ к данным

**BookWriteGuard** (class)

```text
- db: CommunityDbContext
+ LockAsync(bookId: int): Task<BookState>
+ EnsureActive(state: BookState): void
```

**OutboxWriter** (class)

```text
- db: CommunityDbContext
+ Add<T>(event: EventEnvelope<T>): void
```

**OutboxStore** (class)

```text
- scopes: IServiceScopeFactory
+ GetDueAsync(limit: int): Task<OutboxMessage[]>
+ MarkPublishedAsync(eventId: Guid): Task
+ RecordFailureAsync(eventId: Guid, code: string): Task
```

**CommunityDbContext** (DbContext)

```text
+ BookStates: DbSet<BookState>
+ Comments: DbSet<Comment>
+ CommentVotes: DbSet<CommentVote>
+ CommentReports: DbSet<CommentReport>
+ FavoriteBooks: DbSet<FavoriteBook>
+ OutboxMessages: DbSet<OutboxMessage>
+ ProcessedMessages: DbSet<ProcessedMessage>
+ SaveChangesAsync(ct: CancellationToken): Task<int>
# OnModelCreating(model: ModelBuilder): void
```

### Доменные сущности

**BookState** (entity)

```text
+ BookId: int
+ IsDeleted: bool
+ EnsureActive(): void
+ MarkDeleted(): void
```

**Comment** (entity)

```text
+ Id: int
+ BookId: int
+ UserId: int
+ Author: string
+ Text: string
+ Rating: byte
+ CreatedAt: DateTime
+ Version: long
```

**CommentVote** (entity)

```text
+ Id: int
+ CommentId: int
+ UserId: int
+ Value: short
+ CreatedAt: DateTime
```

**CommentReport** (entity)

```text
+ Id: int
+ CommentId: int
+ UserId: int
+ Status: string
+ CreatedAt: DateTime
```

**FavoriteBook** (entity)

```text
+ Id: int
+ BookId: int
+ UserId: int
+ CreatedAt: DateTime
```

**OutboxMessage** (entity)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ PayloadJson: string
+ TraceParent: string?
+ TraceState: string?
+ PublishedAt: DateTime?
+ Attempts: int
+ NextAttemptAt: DateTime
+ LastErrorCode: string?
```

**ProcessedMessage** (entity)

```text
+ EventId: Guid
+ EventType: string
+ ActorUserId: int?
+ ProcessedAt: DateTime
```

## 04. StatisticsService

35 типов; 53 связей.

### Контракты · DTO / события

**Caller** (record)

```text
+ UserId: int
+ Username: string
+ IsAdmin: bool
```

**Page<T>** (record)

```text
+ Items: IReadOnlyList<T>
+ PageNumber: int
+ PageSize: int
+ TotalItems: int
```

**ListQuery** (record)

```text
+ Search: string?
+ SortBy: string
+ Descending: bool
+ PageNumber: int
+ PageSize: int
```

**ApiError** (record)

```text
+ Code: string
+ Message: string
+ TraceId: string
+ Errors: Dictionary<string, string[]>?
```

**ProfileAccessResponse** (record)

```text
+ Exists: bool
+ ShowFavorites: bool
+ ShowOrderHistory: bool
+ ShowStats: bool
```

**UserSummary** (record)

```text
+ UserId: int
+ Username: string
+ Role: string
+ CreatedAt: DateTime
```

**UserStatisticsResponse** (record)

```text
+ UserId: int
+ OrdersCount: long
+ BooksBought: long
+ MoneySpent: long
+ CommentsLeft: long
```

**LeaderboardRow** (record)

```text
+ UserId: int
+ Username: string
+ Rank: int
+ BooksBought: long
+ MoneySpent: long
+ CommentsLeft: long
```

**UserRanks** (record)

```text
+ BooksBoughtRank: int?
+ MoneySpentRank: int?
+ CommentsLeftRank: int?
```

**LeaderboardResponse** (record)

```text
+ Rows: Page<LeaderboardRow>
+ CurrentUserRanks: UserRanks?
+ SortBy: string
```

**DashboardResponse** (record)

```text
+ Revenue: long
+ OrdersCount: long
+ UsersCount: long
+ CommentsCount: long
+ BooksBought: long
+ AverageBookRating: double
```

**EventStatusResponse** (record)

```text
+ EventId: Guid
+ Processed: bool
```

**EventEnvelope<T>** (record)

```text
+ EventId: Guid
+ EventType: string
+ SchemaVersion: int
+ EntityId: int
+ ActorUserId: int?
+ OccurredAt: DateTime
+ Payload: T
+ TraceParent: string?
+ TraceState: string?
```

**UserRegistered** (record)

```text
+ UserId: int
+ RegisteredAt: DateTime
```

**OrderCreated** (record)

```text
+ OrderId: int
+ UserId: int
+ OrderedAt: DateTime
+ TotalPrice: long
+ BooksCount: int
```

**ReviewChanged** (record)

```text
+ CommentId: int
+ BookId: int
+ UserId: int
+ Rating: byte
+ Version: long
+ IsDeleted: bool
+ OccurredAt: DateTime
```

### Вход · контроллеры / workers

**ApiExceptionHandler** (class)

```text
- logger: ILogger<ApiExceptionHandler>
+ TryHandleAsync(http: HttpContext, error: Exception, ct: CancellationToken): ValueTask<bool>
```

**AccessGuards** (static)

```text
+ RequireCaller(user: ClaimsPrincipal): Caller
+ RequireAdmin(user: ClaimsPrincipal): Caller
+ RequireServiceKey(http: HttpContext): void
```

**LeaderboardController** (class)

```text
- statistics: StatisticsQueryService
+ Get(query: ListQuery): Task<ActionResult<LeaderboardResponse>>
```

**UserStatisticsController** (class)

```text
- statistics: StatisticsQueryService
+ Mine(): Task<ActionResult<UserStatisticsResponse>>
+ ForUser(userId: int): Task<ActionResult<UserStatisticsResponse>>
```

**AdminStatisticsController** (class)

```text
- statistics: StatisticsQueryService
+ Dashboard(): Task<ActionResult<DashboardResponse>>
```

**EventStatusController** (class)

```text
- statistics: StatisticsQueryService
+ Get(eventId: Guid): Task<ActionResult<EventStatusResponse>>
```

**StatisticsConsumer** (BackgroundService)

```text
- transport: RabbitMqConsumer
- scopes: IServiceScopeFactory
# ExecuteAsync(ct: CancellationToken): Task
- DispatchAsync(body: ReadOnlyMemory<byte>): Task
```

### Бизнес-логика

**StatisticsQueryService** (class)

```text
- queries: StatisticsQueries
- identity: IdentityHttpClient
+ LeaderboardAsync(query: ListQuery, viewerId: int?): Task<LeaderboardResponse>
+ ForUserAsync(caller: Caller?, userId: int): Task<UserStatisticsResponse>
+ DashboardAsync(): Task<DashboardResponse>
+ EventStatusAsync(caller: Caller, eventId: Guid): Task<EventStatusResponse>
```

**StatisticsEventHandler** (class)

```text
- db: StatisticsDbContext
- facts: FactWriter
+ HandleAsync(event: EventEnvelope<UserRegistered>): Task
+ HandleAsync(event: EventEnvelope<OrderCreated>): Task
+ HandleAsync(event: EventEnvelope<ReviewChanged>): Task
```

### Инфраструктура

**TelemetrySetup** (static)

```text
+ Configure(services: IServiceCollection, config: IConfiguration): void
```

**IdentityHttpClient** (class)

```text
- http: HttpClient
+ GetAccessAsync(userId: int): Task<ProfileAccessResponse>
+ GetUsersAsync(ids: int[]): Task<UserSummary[]>
+ SearchIdsAsync(search: string): Task<int[]>
```

**RabbitMqConsumer** (class)

```text
- connection: IConnection
+ RunAsync(handler: Func<ReadOnlyMemory<byte>, Task>, ct: CancellationToken): Task
+ AckAsync(deliveryTag: ulong): Task
+ RetryOrDeadLetterAsync(deliveryTag: ulong): Task
```

### Доступ к данным

**StatisticsQueries** (class)

```text
- db: StatisticsDbContext
+ GetUserAsync(userId: int): Task<UserStatisticsResponse>
+ GetAllUsersAsync(): Task<UserStatisticsResponse[]>
+ GetDashboardAsync(): Task<DashboardResponse>
+ FindProcessedAsync(eventId: Guid): Task<ProcessedMessage?>
```

**FactWriter** (class)

```text
- db: StatisticsDbContext
+ ApplyAsync(event: UserRegistered): Task
+ ApplyAsync(event: OrderCreated): Task
+ ApplyIfNewerAsync(event: ReviewChanged): Task
```

**StatisticsDbContext** (DbContext)

```text
+ RegisteredUsers: DbSet<RegisteredUser>
+ OrderFacts: DbSet<OrderFact>
+ ReviewFacts: DbSet<ReviewFact>
+ ProcessedMessages: DbSet<ProcessedMessage>
+ SaveChangesAsync(ct: CancellationToken): Task<int>
# OnModelCreating(model: ModelBuilder): void
```

### Доменные сущности

**RegisteredUser** (entity)

```text
+ UserId: int
+ RegisteredAt: DateTime
```

**OrderFact** (entity)

```text
+ OrderId: int
+ UserId: int
+ OrderedAt: DateTime
+ TotalPrice: long
+ BooksCount: int
```

**ReviewFact** (entity)

```text
+ CommentId: int
+ UserId: int
+ BookId: int
+ Rating: byte
+ Version: long
+ IsDeleted: bool
+ OccurredAt: DateTime
+ ApplyIfNewer(change: ReviewChanged): bool
```

**ProcessedMessage** (entity)

```text
+ EventId: Guid
+ EventType: string
+ ActorUserId: int?
+ ProcessedAt: DateTime
```
