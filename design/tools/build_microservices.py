"""Design diagrams only. Produces editable UML class diagrams and PNG, no app code."""
from pathlib import Path
import runpy, re, math, textwrap
import xml.etree.ElementTree as E
from PIL import Image, ImageDraw, ImageFont

OUT=Path(__file__).resolve().parent.parent/'diagrams'
PNG=OUT/'png'; DRAW=OUT/'draw io'
PNG.mkdir(exist_ok=True); DRAW.mkdir(exist_ok=True)
revision=globals().get('revision')
schema=runpy.run_path(str(Path(__file__).with_name('build_databases.py')),init_globals={'model_only':bool(revision)})
DBS=schema['DBS']
LAYERS=[('Контракты · DTO / события','#e7f1ff','#4c81b9'),('Вход · контроллеры / workers','#fcebea','#bc625b'),('Бизнес-логика','#eaf5e8','#62924e'),('Инфраструктура','#e2f5f3','#388d87'),('Доступ к данным','#fff0d9','#ba873a'),('Доменные сущности','#f0eafa','#8968a6')]
pages=[]
def page(name,db):
    p=dict(name=name,db=db,nodes=[],links=[]);pages.append(p);return p
def cls(p,name,layer,attrs='',methods='',kind='class'):
    p['nodes'].append(dict(name=name,layer=layer,attrs=[x.strip() for x in attrs.split(';') if x.strip()],methods=[x.strip() for x in methods.split(';') if x.strip()],kind=kind))
def dto(p,name,fields): cls(p,name,0,';'.join('+ '+f.strip() for f in fields.split(';') if f.strip()),kind='record')
def link(p,a,b,kind='dependency',label=''): p['links'].append((a,b,kind,label))

singular={'Users':'User','UserProfiles':'UserProfile','Books':'Book','Orders':'Order','OrderItems':'OrderItem','BookStates':'BookState','Comments':'Comment','CommentVotes':'CommentVote','CommentReports':'CommentReport','FavoriteBooks':'FavoriteBook','OutboxMessages':'OutboxMessage','ProcessedMessages':'ProcessedMessage','RegisteredUsers':'RegisteredUser','OrderFacts':'OrderFact','ReviewFacts':'ReviewFact'}
def cstype(c):
    t=c['type'];typ='string' if 'char' in t else 'Guid' if t=='uniqueidentifier' else 'DateTime' if t.startswith('datetime') else 'byte[]' if t.startswith('binary') or t=='rowversion' else 'long' if t=='bigint' else 'byte' if t=='tinyint' else 'short' if t=='smallint' else 'bool' if t=='bit' else 'int'
    return typ+('?' if 'NULL' in c['flags'] else '')
def domain(p):
    for t in DBS[p['db']]:
        name=singular[t['name']]
        attrs=';'.join('+ '+c['name']+': '+cstype(c) for c in t['cols'])
        methods=''
        if name=='Book':methods='+ EnsurePurchasable(quantity: int): void; + DecreaseStock(quantity: int): void; + Hide(hidden: bool): void; + MarkDeleted(now: DateTime): void'
        if name=='Order':methods='+ CalculateTotal(items: IReadOnlyList<OrderItem>): long'
        if name=='BookState':methods='+ EnsureActive(): void; + MarkDeleted(): void'
        if name=='ReviewFact':methods='+ ApplyIfNewer(change: ReviewChanged): bool'
        cls(p,name,5,attrs,methods,kind='entity')
    db=p['db'].replace('Db','DbContext')
    attrs=';'.join('+ '+t['name']+': DbSet<'+singular[t['name']]+'>' for t in DBS[p['db']])
    cls(p,db,4,attrs,'+ SaveChangesAsync(ct: CancellationToken): Task<int>; # OnModelCreating(model: ModelBuilder): void',kind='DbContext')
    for t in DBS[p['db']]:link(p,db,singular[t['name']],'dependency')
    for rdb,pa,pk,ch,fk,card,rule in schema['RELS']:
        if rdb==p['db']:link(p,singular[pa],singular[ch],'association',f'1 — {card} ({fk})')

def common(p):
    dto(p,'Caller','UserId: int; Username: string; IsAdmin: bool')
    dto(p,'Page<T>','Items: IReadOnlyList<T>; PageNumber: int; PageSize: int; TotalItems: int')
    dto(p,'ListQuery','Search: string?; SortBy: string; Descending: bool; PageNumber: int; PageSize: int')
    dto(p,'ApiError','Code: string; Message: string; TraceId: string; Errors: Dictionary<string, string[]>?')
    cls(p,'ApiExceptionHandler',1,'- logger: ILogger<ApiExceptionHandler>','+ TryHandleAsync(http: HttpContext, error: Exception, ct: CancellationToken): ValueTask<bool>')
    link(p,'ApiExceptionHandler','ApiError')
    cls(p,'TelemetrySetup',3,'','+ Configure(services: IServiceCollection, config: IConfiguration): void',kind='static')
    cls(p,'AccessGuards',1,'','+ RequireCaller(user: ClaimsPrincipal): Caller; + RequireAdmin(user: ClaimsPrincipal): Caller; + RequireServiceKey(http: HttpContext): void',kind='static')

def identity_client(p):
    dto(p,'ProfileAccessResponse','Exists: bool; ShowFavorites: bool; ShowOrderHistory: bool; ShowStats: bool')
    dto(p,'UserSummary','UserId: int; Username: string; Role: string; CreatedAt: DateTime')
    cls(p,'IdentityHttpClient',3,'- http: HttpClient','+ GetAccessAsync(userId: int): Task<ProfileAccessResponse>; + GetUsersAsync(ids: int[]): Task<UserSummary[]>; + SearchIdsAsync(search: string): Task<int[]>')

def events(p,names):
    dto(p,'EventEnvelope<T>','EventId: Guid; EventType: string; SchemaVersion: int; EntityId: int; ActorUserId: int?; OccurredAt: DateTime; Payload: T; TraceParent: string?; TraceState: string?')
    fields={
    'UserRegistered':'UserId: int; RegisteredAt: DateTime',
    'OrderCreated':'OrderId: int; UserId: int; OrderedAt: DateTime; TotalPrice: long; BooksCount: int',
    'ReviewChanged':'CommentId: int; BookId: int; UserId: int; Rating: byte; Version: long; IsDeleted: bool; OccurredAt: DateTime',
    'BookDeleted':'BookId: int; DeletedAt: DateTime'}
    for n in names:dto(p,n,fields[n])

def outbox(p):
    db=p['db'].replace('Db','DbContext')
    cls(p,'OutboxWriter',4,f'- db: {db}','+ Add<T>(event: EventEnvelope<T>): void')
    cls(p,'OutboxStore',4,f'- scopes: IServiceScopeFactory','+ GetDueAsync(limit: int): Task<OutboxMessage[]>; + MarkPublishedAsync(eventId: Guid): Task; + RecordFailureAsync(eventId: Guid, code: string): Task')
    cls(p,'IEventPublisher',3,'','+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task',kind='interface')
    cls(p,'RabbitMqPublisher',3,'- connection: IConnection','+ PublishAsync(message: OutboxMessage, ct: CancellationToken): Task')
    cls(p,'OutboxDispatcher',2,'- store: OutboxStore; - publisher: IEventPublisher','+ DispatchDueAsync(ct: CancellationToken): Task')
    cls(p,'OutboxWorker',1,'- scopes: IServiceScopeFactory','# ExecuteAsync(ct: CancellationToken): Task',kind='BackgroundService')
    link(p,'RabbitMqPublisher','IEventPublisher','realization')
    link(p,'OutboxWorker','OutboxDispatcher')
    link(p,'OutboxStore',db)
    link(p,'OutboxWriter','OutboxMessage')

p=page('IdentityService','IdentityDb');common(p)
dto(p,'RegisterRequest','Username: string; Password: string')
dto(p,'LoginRequest','Username: string; Password: string')
dto(p,'AuthResponse','UserId: int; Username: string; Role: string; Token: string; ExpiresAt: DateTime')
dto(p,'RegistrationResponse','UserId: int; Username: string; StatisticsEventId: Guid')
profile='AvatarUrl: string; Description: string; Email: string; Country: string; City: string; Street: string; House: string; Apartment: string; PickupPoint: string; ShowFavorites: bool; ShowOrderHistory: bool; ShowStats: bool'
dto(p,'UpdateProfileRequest',profile)
dto(p,'PrivateProfileResponse','UserId: int; Username: string; Role: string; CreatedAt: DateTime; '+profile)
dto(p,'PublicProfileResponse','UserId: int; Username: string; AvatarUrl: string; Description: string; CreatedAt: DateTime; ShowFavorites: bool; ShowOrderHistory: bool; ShowStats: bool')
dto(p,'ProfileAccessResponse','Exists: bool; ShowFavorites: bool; ShowOrderHistory: bool; ShowStats: bool')
dto(p,'UserSummary','UserId: int; Username: string; Role: string; CreatedAt: DateTime')
events(p,['UserRegistered'])
cls(p,'AuthController',1,'- auth: AuthService','+ Register(request: RegisterRequest): Task<ActionResult<RegistrationResponse>>; + Login(request: LoginRequest): Task<ActionResult<AuthResponse>>')
cls(p,'ProfileController',1,'- profiles: ProfileService','+ GetMine(): Task<ActionResult<PrivateProfileResponse>>; + UpdateMine(request: UpdateProfileRequest): Task<ActionResult<PrivateProfileResponse>>; + GetPublic(userId: int): Task<ActionResult<PublicProfileResponse>>')
cls(p,'AdminUsersController',1,'- directory: UserDirectoryService','+ List(query: ListQuery): Task<ActionResult<Page<UserSummary>>>')
cls(p,'InternalUsersController',1,'- profiles: ProfileService; - directory: UserDirectoryService','+ GetAccess(userId: int): Task<ActionResult<ProfileAccessResponse>>; + GetMany(ids: int[]): Task<ActionResult<UserSummary[]>>; + SearchIds(search: string): Task<ActionResult<int[]>>')
cls(p,'AuthService',2,'- db: IdentityDbContext; - passwords: PasswordHashService; - tokens: JwtTokenService; - outbox: OutboxWriter','+ RegisterAsync(request: RegisterRequest): Task<RegistrationResponse>; + LoginAsync(request: LoginRequest): Task<AuthResponse>; - NormalizeUsername(username: string): string')
cls(p,'ProfileService',2,'- db: IdentityDbContext','+ GetMineAsync(caller: Caller): Task<PrivateProfileResponse>; + UpdateAsync(caller: Caller, request: UpdateProfileRequest): Task<PrivateProfileResponse>; + GetPublicAsync(userId: int): Task<PublicProfileResponse>; + GetAccessAsync(userId: int): Task<ProfileAccessResponse>')
cls(p,'UserDirectoryService',2,'- db: IdentityDbContext','+ ListAsync(query: ListQuery): Task<Page<UserSummary>>; + GetManyAsync(ids: int[]): Task<UserSummary[]>; + SearchIdsAsync(search: string): Task<int[]>')
cls(p,'PasswordHashService',3,'- hasher: IPasswordHasher<User>','+ Hash(user: User, password: string): string; + Verify(user: User, password: string): bool')
cls(p,'JwtTokenService',3,'- signingKey: RSA; - lifetime: TimeSpan','+ Issue(user: User): AuthResponse')
link(p,'AuthService','UserRegistered')
outbox(p);domain(p)

p=page('StoreService','StoreDb');common(p);identity_client(p)
dto(p,'BookUpsertRequest','Title: string; Author: string; Price: long; Stock: int; Description: string; ImageUrl: string; IsHidden: bool; RowVersion: byte[]?')
dto(p,'BookBaseResponse','Id: int; Title: string; Author: string; Price: long; Stock: int; Description: string; ImageUrl: string; CreatedAt: DateTime; IsHidden: bool; IsDeleted: bool; RowVersion: byte[]')
dto(p,'BookSocialSummary','BookId: int; CommentsCount: int; AverageRating: double?; FavoritesCount: int')
dto(p,'BookResponse','Book: BookBaseResponse; Available: bool; SoldCount: long; Social: BookSocialSummary?; SocialAvailable: bool')
dto(p,'OrderLineRequest','BookId: int; Quantity: int')
dto(p,'CreateOrderRequest','Items: OrderLineRequest[]; DeliveryAddress: string; IdempotencyKey: Guid')
dto(p,'OrderLineResponse','BookId: int; Title: string; Author: string; ImageUrl: string; Quantity: int; PriceAtMoment: long')
dto(p,'OrderResponse','Id: int; UserId: int; Date: DateTime; TotalPrice: long; Items: OrderLineResponse[]; DeliveryAddress: string?; StatisticsEventId: Guid')
dto(p,'MutationReceipt','EventIds: Guid[]')
events(p,['OrderCreated','BookDeleted'])
cls(p,'BooksController',1,'- catalog: CatalogService','+ GetAll(): Task<ActionResult<BookResponse[]>>; + Get(id: int): Task<ActionResult<BookResponse>>')
cls(p,'OrdersController',1,'- orders: OrderService','+ Create(request: CreateOrderRequest): Task<ActionResult<OrderResponse>>; + Mine(): Task<ActionResult<OrderResponse[]>>; + ForUser(userId: int): Task<ActionResult<OrderResponse[]>>')
cls(p,'AdminStoreController',1,'- books: BookManagementService; - orders: OrderService','+ Books(query: ListQuery): Task<ActionResult<Page<BookResponse>>>; + Create(request: BookUpsertRequest): Task<ActionResult<BookResponse>>; + Update(id: int, request: BookUpsertRequest): Task<ActionResult<BookResponse>>; + SetHidden(id: int, hidden: bool, version: byte[]): Task<IActionResult>; + Delete(id: int, version: byte[]): Task<ActionResult<MutationReceipt>>; + Orders(query: ListQuery): Task<ActionResult<Page<OrderResponse>>>')
cls(p,'InternalBooksController',1,'- catalog: CatalogService','+ Lookup(ids: int[]): Task<ActionResult<BookBaseResponse[]>>')
cls(p,'CatalogService',2,'- db: StoreDbContext; - cache: CatalogCache; - social: CommunityHttpClient','+ GetAllAsync(): Task<BookResponse[]>; + GetAsync(id: int): Task<BookResponse>; + GetBaseAsync(ids: int[]): Task<BookBaseResponse[]>')
cls(p,'BookManagementService',2,'- db: StoreDbContext; - outbox: OutboxWriter; - cache: CatalogCache; - catalog: CatalogService','+ ListAsync(query: ListQuery): Task<Page<BookResponse>>; + CreateAsync(caller: Caller, request: BookUpsertRequest): Task<BookResponse>; + UpdateAsync(caller: Caller, id: int, request: BookUpsertRequest): Task<BookResponse>; + SetHiddenAsync(id: int, hidden: bool, version: byte[]): Task; + DeleteAsync(caller: Caller, id: int, version: byte[]): Task<MutationReceipt>')
cls(p,'OrderService',2,'- db: StoreDbContext; - outbox: OutboxWriter; - identity: IdentityHttpClient; - cache: CatalogCache; - hasher: OrderRequestHasher','+ CreateAsync(caller: Caller, request: CreateOrderRequest): Task<OrderResponse>; + ForUserAsync(caller: Caller?, userId: int): Task<OrderResponse[]>; + ListAdminAsync(query: ListQuery): Task<Page<OrderResponse>>; - Map(order: Order, includeAddress: bool): OrderResponse')
cls(p,'OrderRequestHasher',3,'','+ Compute(request: CreateOrderRequest): byte[]')
cls(p,'CommunityHttpClient',3,'- http: HttpClient','+ GetSummariesAsync(ids: int[]): Task<BookSocialSummary[]>')
cls(p,'CatalogCache',4,'- cache: IDistributedCache','+ GetAsync(): Task<BookBaseResponse[]?>; + SetAsync(books: BookBaseResponse[]): Task; + InvalidateAsync(): Task')
link(p,'OrderService','OrderCreated');link(p,'BookManagementService','BookDeleted')
outbox(p);domain(p)

p=page('CommunityService','CommunityDb');common(p);identity_client(p)
dto(p,'CreateReviewRequest','BookId: int; Text: string; Rating: byte')
dto(p,'VoteRequest','Value: short')
dto(p,'ReviewResponse','Id: int; BookId: int; UserId: int; Author: string; Text: string; Rating: byte; CreatedAt: DateTime; Score: int; MyVote: short; IsReportedByMe: bool; ReportsCount: int')
dto(p,'ReviewMutationResponse','Review: ReviewResponse; StatisticsEventId: Guid')
dto(p,'MutationReceipt','EventIds: Guid[]')
dto(p,'BookSocialSummary','BookId: int; CommentsCount: int; AverageRating: double?; FavoritesCount: int')
dto(p,'BookLookupResponse','Id: int; Title: string; Author: string; Price: long; Stock: int; Description: string; ImageUrl: string; CreatedAt: DateTime; IsHidden: bool; IsDeleted: bool')
dto(p,'FavoriteResponse','Book: BookLookupResponse; AddedAt: DateTime; Social: BookSocialSummary')
dto(p,'AdminReviewResponse','Review: ReviewResponse; BookTitle: string')
events(p,['ReviewChanged','BookDeleted'])
cls(p,'ReviewsController',1,'- reviews: ReviewService','+ ForBook(bookId: int): Task<ActionResult<ReviewResponse[]>>; + Create(request: CreateReviewRequest): Task<ActionResult<ReviewMutationResponse>>; + Vote(id: int, request: VoteRequest): Task<ActionResult<ReviewResponse>>; + Report(id: int): Task<ActionResult<ReviewResponse>>; + Delete(id: int): Task<ActionResult<MutationReceipt>>')
cls(p,'FavoritesController',1,'- favorites: FavoriteService','+ Mine(): Task<ActionResult<FavoriteResponse[]>>; + ForUser(userId: int): Task<ActionResult<FavoriteResponse[]>>; + Add(bookId: int): Task<IActionResult>; + Remove(bookId: int): Task<IActionResult>')
cls(p,'AdminReviewsController',1,'- reviews: ReviewService','+ List(query: ListQuery, onlyReported: bool): Task<ActionResult<Page<AdminReviewResponse>>>; + Delete(id: int): Task<ActionResult<MutationReceipt>>; + ClearBook(bookId: int): Task<ActionResult<MutationReceipt>>')
cls(p,'InternalSocialController',1,'- summary: SocialSummaryService','+ Get(ids: int[]): Task<ActionResult<BookSocialSummary[]>>')
cls(p,'ReviewService',2,'- db: CommunityDbContext; - guard: BookWriteGuard; - books: StoreHttpClient; - identity: IdentityHttpClient; - outbox: OutboxWriter','+ ForBookAsync(bookId: int, viewerId: int?): Task<ReviewResponse[]>; + CreateAsync(caller: Caller, request: CreateReviewRequest): Task<ReviewMutationResponse>; + VoteAsync(caller: Caller, id: int, value: short): Task<ReviewResponse>; + ReportAsync(caller: Caller, id: int): Task<ReviewResponse>; + DeleteAsync(caller: Caller, id: int): Task<MutationReceipt>; + ClearBookAsync(caller: Caller, bookId: int): Task<MutationReceipt>; + ListAdminAsync(query: ListQuery, onlyReported: bool): Task<Page<AdminReviewResponse>>')
cls(p,'FavoriteService',2,'- db: CommunityDbContext; - guard: BookWriteGuard; - books: StoreHttpClient; - identity: IdentityHttpClient; - summary: SocialSummaryService','+ ForUserAsync(caller: Caller?, userId: int): Task<FavoriteResponse[]>; + AddAsync(caller: Caller, bookId: int): Task; + RemoveAsync(caller: Caller, bookId: int): Task')
cls(p,'SocialSummaryService',2,'- db: CommunityDbContext','+ GetAsync(ids: int[]): Task<BookSocialSummary[]>')
cls(p,'BookDeletionHandler',2,'- db: CommunityDbContext; - guard: BookWriteGuard; - outbox: OutboxWriter','+ HandleAsync(event: EventEnvelope<BookDeleted>): Task')
cls(p,'BookWriteGuard',4,'- db: CommunityDbContext','+ LockAsync(bookId: int): Task<BookState>; + EnsureActive(state: BookState): void')
cls(p,'StoreHttpClient',3,'- http: HttpClient','+ GetBooksAsync(ids: int[]): Task<BookLookupResponse[]>; + RequireBookAsync(bookId: int): Task<BookLookupResponse>')
cls(p,'BookDeletedConsumer',1,'- transport: RabbitMqConsumer; - scopes: IServiceScopeFactory','# ExecuteAsync(ct: CancellationToken): Task; - DispatchAsync(event: EventEnvelope<BookDeleted>): Task',kind='BackgroundService')
cls(p,'RabbitMqConsumer',3,'- connection: IConnection','+ RunAsync<T>(handler: Func<EventEnvelope<T>, Task>, ct: CancellationToken): Task; + AckAsync(deliveryTag: ulong): Task; + RetryOrDeadLetterAsync(deliveryTag: ulong): Task')
link(p,'BookDeletedConsumer','BookDeletionHandler');link(p,'BookDeletionHandler','ProcessedMessage');link(p,'BookDeletionHandler','ReviewChanged');link(p,'ReviewService','ReviewChanged')
outbox(p);domain(p)

p=page('StatisticsService','StatisticsDb');common(p);identity_client(p)
dto(p,'UserStatisticsResponse','UserId: int; OrdersCount: long; BooksBought: long; MoneySpent: long; CommentsLeft: long')
dto(p,'LeaderboardRow','UserId: int; Username: string; Rank: int; BooksBought: long; MoneySpent: long; CommentsLeft: long')
dto(p,'UserRanks','BooksBoughtRank: int?; MoneySpentRank: int?; CommentsLeftRank: int?')
dto(p,'LeaderboardResponse','Rows: Page<LeaderboardRow>; CurrentUserRanks: UserRanks?; SortBy: string')
dto(p,'DashboardResponse','Revenue: long; OrdersCount: long; UsersCount: long; CommentsCount: long; BooksBought: long; AverageBookRating: double')
dto(p,'EventStatusResponse','EventId: Guid; Processed: bool')
events(p,['UserRegistered','OrderCreated','ReviewChanged'])
cls(p,'LeaderboardController',1,'- statistics: StatisticsQueryService','+ Get(query: ListQuery): Task<ActionResult<LeaderboardResponse>>')
cls(p,'UserStatisticsController',1,'- statistics: StatisticsQueryService','+ Mine(): Task<ActionResult<UserStatisticsResponse>>; + ForUser(userId: int): Task<ActionResult<UserStatisticsResponse>>')
cls(p,'AdminStatisticsController',1,'- statistics: StatisticsQueryService','+ Dashboard(): Task<ActionResult<DashboardResponse>>')
cls(p,'EventStatusController',1,'- statistics: StatisticsQueryService','+ Get(eventId: Guid): Task<ActionResult<EventStatusResponse>>')
cls(p,'StatisticsQueryService',2,'- queries: StatisticsQueries; - identity: IdentityHttpClient','+ LeaderboardAsync(query: ListQuery, viewerId: int?): Task<LeaderboardResponse>; + ForUserAsync(caller: Caller?, userId: int): Task<UserStatisticsResponse>; + DashboardAsync(): Task<DashboardResponse>; + EventStatusAsync(caller: Caller, eventId: Guid): Task<EventStatusResponse>')
cls(p,'StatisticsEventHandler',2,'- db: StatisticsDbContext; - facts: FactWriter','+ HandleAsync(event: EventEnvelope<UserRegistered>): Task; + HandleAsync(event: EventEnvelope<OrderCreated>): Task; + HandleAsync(event: EventEnvelope<ReviewChanged>): Task')
cls(p,'StatisticsQueries',4,'- db: StatisticsDbContext','+ GetUserAsync(userId: int): Task<UserStatisticsResponse>; + GetAllUsersAsync(): Task<UserStatisticsResponse[]>; + GetDashboardAsync(): Task<DashboardResponse>; + FindProcessedAsync(eventId: Guid): Task<ProcessedMessage?>')
cls(p,'FactWriter',4,'- db: StatisticsDbContext','+ ApplyAsync(event: UserRegistered): Task; + ApplyAsync(event: OrderCreated): Task; + ApplyIfNewerAsync(event: ReviewChanged): Task')
cls(p,'StatisticsConsumer',1,'- transport: RabbitMqConsumer; - scopes: IServiceScopeFactory','# ExecuteAsync(ct: CancellationToken): Task; - DispatchAsync(body: ReadOnlyMemory<byte>): Task',kind='BackgroundService')
cls(p,'RabbitMqConsumer',3,'- connection: IConnection','+ RunAsync(handler: Func<ReadOnlyMemory<byte>, Task>, ct: CancellationToken): Task; + AckAsync(deliveryTag: ulong): Task; + RetryOrDeadLetterAsync(deliveryTag: ulong): Task')
link(p,'StatisticsConsumer','StatisticsEventHandler');link(p,'StatisticsEventHandler','ProcessedMessage')
for fact in ['RegisteredUser','OrderFact','ReviewFact']:link(p,'FactWriter',fact)
domain(p)
link(p,'ReviewFact','ReviewChanged')

if revision:
    DRAW=OUT/'new draw io'
    DRAW.mkdir(exist_ok=True)
    revision(pages,cls,dto,link)

# Dependencies from typed members. All own signature types are present, no opaque DTO placeholders.
external={'Task','ValueTask','ActionResult','IActionResult','CancellationToken','DateTime','Guid','TimeSpan','RSA','HttpClient','HttpContext','ClaimsPrincipal','Exception','IServiceCollection','IConfiguration','IServiceScopeFactory','ILogger','IPasswordHasher','IConnection','IDistributedCache','DbSet','ModelBuilder','IReadOnlyList','Dictionary','ReadOnlyMemory','Func','T'}
for p in pages:
    names={n['name'].split('<')[0]:n['name'] for n in p['nodes']}
    assert len(names)==len(p['nodes'])
    for n in p['nodes']:
        for row in n['attrs']+n['methods']:
            # Every type starts after ':', including parameters and return types.
            for chunk in re.findall(r':\s*([^;()]+)',row):
                for typ in re.findall(r'\b[A-Z][A-Za-z0-9]*\b',chunk):
                    assert typ in names or typ in external,(p['name'],n['name'],typ,row)
            for target,full in names.items():
                if target==n['name'].split('<')[0]:continue
                if re.search(r':\s*[^;]*\b'+re.escape(target)+r'\b',row):
                    # Domain links are explicit associations, avoid duplicate opposite arrows.
                    if n['layer']!=5: link(p,n['name'],full)
        if n['layer']==1 and n['name'].endswith('Controller'):
            link(p,n['name'],'AccessGuards')
    seen=set();clean=[]
    for a,b,k,l in p['links']:
        assert a in [n['name'] for n in p['nodes']] and b in [n['name'] for n in p['nodes']],(a,b)
        if (a,b,k) not in seen:clean.append((a,b,k,l));seen.add((a,b,k))
    p['links']=clean

FONT=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',15)
HEAD=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',19)
SMALL=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
TITLE=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',32)
WIDTHS=[660,660,730,880,720,600]
GAP=115
X=[];acc=45
for w in WIDTHS:X.append(acc);acc+=w+GAP
W=acc-GAP+350
doc=['# Диаграммы классов микросервисов','',
     'Проектирование, не реализация. Четыре листа `diagrams/draw io/microservices.drawio`; PNG в `diagrams/png/`. Цвета слоёв соответствуют README преподавателя. Все классы — проектируемые, не утверждение об их наличии в текущем backend.','',
     'Поля и операции разделены в UML-блоках. `+` — public, `-` — private, `#` — protected. Пунктирная открытая стрелка — зависимость; пунктир с пустым треугольником — реализация интерфейса; сплошная линия с кратностью — ассоциация. Встроенные типы ASP.NET Core, EF Core, RabbitMQ и OpenTelemetry не разворачиваются.','',
     'Для публичных профилей Caller может отсутствовать; приватность проверяется и для гостя. Адрес доставки включается только для владельца/Admin; у остальных поле исключается из JSON. Бизнес-методы получают Caller/UserId явно; HttpContext остаётся на входном слое. Worker создаёт область DI для scoped-сервисов. OutboxWriter использует тот же DbContext и транзакцию, что бизнес-изменение. BookWriteGuard/FactWriter выполняются внутри транзакции вызывающего сервиса.','',
     'Политики JWT/Admin и служебные ключи применяются на контроллерах через AccessGuards/конфигурацию ASP.NET. Диаграммы не содержат серверных реализаций. Общие контракты на нескольких листах имеют одинаковый смысл, но не создают общей БД или пятого сервиса.','']
mx=E.Element('mxfile',host='app.diagrams.net',type='device')
summary=[]
for num,p in enumerate(pages,1):
    positions={}; maxy=0; columns={}; sections=[]
    bottoms=[185]*6
    for layer in range(6):
        section_start=min(bottoms[:2]) if layer==0 else bottoms[{1:2,2:3,3:4,4:4,5:5}[layer]]
        for n in [v for v in p['nodes'] if v['layer']==layer]:
            col=min(range(2),key=lambda c:bottoms[c]) if layer==0 else {1:2,2:3,3:4,4:4,5:5}[layer]
            y=bottoms[col];w=WIDTHS[col]
            wrap=lambda lines:[part for line in lines for part in textwrap.wrap(line,width=int((w-28)/9),subsequent_indent='  ',break_long_words=False,break_on_hyphens=False)]
            n['fa']=wrap(n['attrs']);n['fm']=wrap(n['methods'])
            ah=max(1,len(n['fa']))*21+14;mh=max(1,len(n['fm']))*21+14
            h=57+ah+mh
            positions[n['name']]=(X[col],y,w,h,ah);columns[n['name']]=col
            bottoms[col]=y+h+48
        cols=[0,1] if layer==0 else [{1:2,2:3,3:4,4:4,5:5}[layer]]
        section_end=max(bottoms[c] for c in cols)
        sections.append((layer,cols,section_start-55,section_end-24))
        if layer==3:bottoms[4]+=60
        maxy=max(maxy,section_end)
    # Long dependencies routed BELOW boxes. No line goes through any class body.
    distant=[e for e in p['links'] if abs(next(n['layer'] for n in p['nodes'] if n['name']==e[0])-next(n['layer'] for n in p['nodes'] if n['name']==e[1]))>1]
    H=maxy+len(distant)*5+160
    im=Image.new('RGB',(W,H),'white');dr=ImageDraw.Draw(im)
    d=E.SubElement(mx,'diagram',id=p['name'],name=f'{num:02} {p["name"]}')
    model=E.SubElement(d,'mxGraphModel',page='1',pageWidth=str(W),pageHeight=str(H),grid='1',gridSize='10')
    rt=E.SubElement(model,'root');E.SubElement(rt,'mxCell',id='0');E.SubElement(rt,'mxCell',id='1',parent='0')
    def vertex(id,value,x,y,w,h,style):
        parent='1'
        for suffix in ('-head','-attrs','-methods'):
            if id.endswith(suffix) and id[:-len(suffix)] in positions:
                parent=id[:-len(suffix)];px,py,*_=positions[parent];x-=px;y-=py
        c=E.SubElement(rt,'mxCell',id=id,value=value,style=style,vertex='1',parent=parent)
        E.SubElement(c,'mxGeometry',x=str(x),y=str(y),width=str(w),height=str(h),attrib={'as':'geometry'})
    title=f'{num:02} · {p["name"]} · UML-диаграмма классов · C# / ASP.NET Core'
    dr.text((45,22),title,font=TITLE,fill='#233348');vertex('title',title,45,17,W-90,50,'text;align=left;fontSize=32;fontStyle=1;')
    subtitle='Проектируемая структура • + public / - private / # protected • DTO и события показаны с полями • Библиотечные типы не разворачиваются'
    dr.text((45,78),subtitle,font=SMALL,fill='#526074');vertex('subtitle',subtitle,45,74,W-90,35,'text;align=left;fontSize=17;')
    for i,cols,top,bottom in sections:
        label,fill,stroke=LAYERS[i];left=X[cols[0]]-15;right=X[cols[-1]]+WIDTHS[cols[-1]]+15
        dr.rounded_rectangle((left,top,right,bottom),radius=12,fill=fill,outline=stroke,width=2)
        dr.text((left+23,top+15),label,font=HEAD,fill=stroke)
        vertex(f'layer{i}',label,left,top,right-left,bottom-top,f'rounded=1;fillColor={fill};strokeColor={stroke};fontColor={stroke};fontSize=19;fontStyle=1;verticalAlign=top;spacingTop=10;')
    lanes={};longidx=0
    for ei,(a,b,kind,label) in enumerate(p['links']):
        ax,ay,aw,ah,_=positions[a];bx,by,bw,bh,_=positions[b]
        al=columns[a];bl=columns[b]
        key=(al,bl);lane=lanes.get(key,0);lanes[key]=lane+1
        same=al==bl;right=bl>al
        if same:
            sx,sy=ax+aw,ay+28;tx,ty=bx+bw,by+28;mid=ax+aw+20+(lane%12)*5
            pts=[(sx,sy),(mid,sy),(mid,ty),(tx,ty)];ex,ix=1,1
        else:
            sx,sy=ax+(aw if right else 0),ay+28;tx,ty=bx+(0 if right else bw),by+28
            ex,ix=(1,0) if right else (0,1)
            sxx=sx+(20+(lane%12)*5)*(1 if right else -1)
            txx=tx-(20+(lane%12)*5)*(1 if right else -1)
            if abs(al-bl)==1:pts=[(sx,sy),(sxx,sy),(sxx,ty),(tx,ty)]
            else:
                candidates=[115,maxy+25+longidx*5]+[v[1]+v[3]+24 for v in positions.values()]
                middle=[v for name,v in positions.items() if min(al,bl)<columns[name]<max(al,bl)]
                free=[yy for yy in candidates if all(not(v[1]-12<yy<v[1]+v[3]+12) for v in middle)]
                yy=min(free,key=lambda yy:abs(sy-yy)+abs(ty-yy));longidx+=1
                pts=[(sx,sy),(sxx,sy),(sxx,yy),(txx,yy),(txx,ty),(tx,ty)]
        col='#718095' if kind=='dependency' else '#4a5568'
        for aa,bb in zip(pts,pts[1:]):
            if kind in ('dependency','realization'):
                dist=math.dist(aa,bb)
                if dist:
                    for off in range(0,int(dist),14):
                        stop=min(off+8,dist)
                        dr.line([(aa[0]+(bb[0]-aa[0])*off/dist,aa[1]+(bb[1]-aa[1])*off/dist),(aa[0]+(bb[0]-aa[0])*stop/dist,aa[1]+(bb[1]-aa[1])*stop/dist)],fill=col,width=1)
            else:dr.line([aa,bb],fill=col,width=2)
        if kind!='association':
            aa,bb=pts[-2:];angle=math.atan2(bb[1]-aa[1],bb[0]-aa[0]);ws=[(bb[0]-12*math.cos(angle+sg),bb[1]-12*math.sin(angle+sg)) for sg in [-.45,.45]]
            if kind=='realization':dr.polygon([ws[0],bb,ws[1]],fill='white',outline=col)
            else:dr.line([ws[0],bb,ws[1]],fill=col,width=2)
        edge=E.SubElement(rt,'mxCell',id=f'e{ei}',source=a,target=b,parent='1',edge='1',value=label,style=f'edgeStyle=none;dashed={0 if kind=="association" else 1};endArrow={"block" if kind=="realization" else "none" if kind=="association" else "open"};endFill=0;strokeColor={col};fontSize=14;labelBackgroundColor=#ffffff;exitX={ex};exitY={28/ah};entryX={ix};entryY={28/bh};exitPerimeter=0;entryPerimeter=0;')
        geo=E.SubElement(edge,'mxGeometry',relative='1',attrib={'as':'geometry'});arr=E.SubElement(geo,'Array',attrib={'as':'points'})
        for x,y in pts[1:-1]:E.SubElement(arr,'mxPoint',x=str(x),y=str(y))
        if label:
            dr.text((pts[1][0]+5,(sy+ty)/2),label,font=SMALL,fill='#25354b')
    for n in p['nodes']:
        x,y,w,h,ah=positions[n['name']];fill=LAYERS[n['layer']][1];stroke=LAYERS[n['layer']][2]
        dr.rectangle((x,y,x+w,y+h),fill='white',outline=stroke,width=2)
        dr.rectangle((x,y,x+w,y+57),fill=fill,outline=stroke,width=2)
        dr.text((x+12,y+5),f'«{n["kind"]}»',font=SMALL,fill='#526074');dr.text((x+12,y+29),n['name'],font=HEAD,fill='#233348')
        dr.line([(x,y+57+ah),(x+w,y+57+ah)],fill=stroke,width=1)
        for j,line in enumerate(n['fa']):dr.text((x+12,y+64+j*21),line,font=FONT,fill='#233348')
        for j,line in enumerate(n['fm']):dr.text((x+12,y+64+ah+j*21),line,font=FONT,fill='#233348')
        vertex(n['name'],'',x,y,w,h,f'fillColor=#ffffff;strokeColor={stroke};')
        vertex(n['name']+'-head',f'«{n["kind"]}»\n{n["name"]}',x,y,w,57,f'fillColor={fill};strokeColor={stroke};fontSize=18;fontStyle=1;align=left;spacingLeft=12;whiteSpace=wrap;')
        vertex(n['name']+'-attrs','\n'.join(n['fa']),x,y+57,w,ah,f'fillColor=none;strokeColor={stroke};fontFamily=Consolas;fontSize=15;align=left;verticalAlign=top;spacing=10;whiteSpace=wrap;')
        vertex(n['name']+'-methods','\n'.join(n['fm']),x,y+57+ah,w,h-57-ah,f'fillColor=none;strokeColor={stroke};fontFamily=Consolas;fontSize=15;align=left;verticalAlign=top;spacing=10;whiteSpace=wrap;')
        for line in n['fa']+n['fm']:assert dr.textlength(line,font=FONT)<w-20,(p['name'],n['name'],line)
    footer='Пунктир → зависимость; пустой треугольник → реализация интерфейса; сплошная линия → ассоциация. Связи проходят вне классов.'
    dr.text((45,H-75),footer,font=SMALL,fill='#526074');vertex('footer',footer,45,H-80,W-90,45,'text;align=left;fontSize=17;')
    if not revision: im.save(PNG/f'microservices-{num:02}-{p["name"]}.png')
    doc += [f'## {num:02}. {p["name"]}','',f'{len(p["nodes"])} типов; {len(p["links"])} связей.','']
    for layer in range(6):
        doc += [f'### {LAYERS[layer][0]}','']
        for n in [n for n in p['nodes'] if n['layer']==layer]:
            doc += [f'**{n["name"]}** ({n["kind"]})','', '```text']+n['attrs']+n['methods']+['```','']
    summary.append(dict(service=p['name'],classes=len(p['nodes']),edges=len(p['links']),width=W,height=H))
E.indent(mx);E.ElementTree(mx).write(DRAW/'microservices.drawio',encoding='utf-8',xml_declaration=True)
E.parse(DRAW/'microservices.drawio')
if not revision: (OUT.parent/'08-microservice-classes.md').write_text('\n'.join(doc),encoding='utf-8')
print(summary)
