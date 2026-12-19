# Проектные API-контракты и Swagger

Рабочие обработчики приведены в [реестре реализации](16-runtime-routes.md), ссылки на действующий Swagger — в [итоговой проверке](15-task-audit.md). Ответ 501 ниже относится только к заготовкам.

Статус: проектные сигнатуры без бизнес-реализации. Swagger JSON генерируется ASP.NET Core и Swashbuckle из контроллеров и DTO. Все вызовы операций на стенде возвращают 501 DESIGN_ONLY.

## Реестр методов

### IdentityService

| Метод и путь | Доступ | Результат | Назначение |
|---|---|---|---|
| POST `/api/v1/auth/register` | Public | 201 RegistrationResponse | Регистрация пользователя |
| POST `/api/v1/auth/login` | Public | 200 AuthResponse | Вход и получение JWT |
| GET `/api/v1/profile` | User | 200 PrivateProfileResponse | Свой полный профиль |
| PUT `/api/v1/profile` | User | 200 PrivateProfileResponse | Сохранить свой профиль |
| GET `/api/v1/users/{userId}/profile` | Public | 200 PublicProfileResponse | Публичная часть профиля |
| GET `/api/v1/admin/users` | Admin | 200 Page<UserSummary> | Список пользователей |
| GET `/internal/v1/users/{userId}/access` | Service | 200 ProfileAccessResponse | Существование и приватность пользователя |
| GET `/internal/v1/users` | Service | 200 UserSummary[] | Имена пользователей по списку ID |
| GET `/internal/v1/users/search` | Service | 200 int[] | Найти ID по имени |
| DELETE `/api/v1/admin/users/{userId}` | Admin | 204 без тела | Удалить учётную запись обычного пользователя |
| DELETE `/api/v1/profile` | User | 204 без тела | Удалить свой аккаунт |

### StoreService

| Метод и путь | Доступ | Результат | Назначение |
|---|---|---|---|
| GET `/api/v1/books` | Public | 200 BookResponse[] | Полный доступный каталог |
| GET `/api/v1/books/{id}` | Public | 200 BookResponse | Карточка доступной книги |
| POST `/api/v1/orders` | User | 201 OrderResponse | Оформить заказ |
| GET `/api/v1/orders/mine` | User | 200 OrderResponse[] | Свои заказы |
| GET `/api/v1/users/{userId}/orders` | Optional | 200 OrderResponse[] | Разрешённая история пользователя |
| GET `/api/v1/admin/books` | Admin | 200 Page<BookResponse> | Каталог администратора |
| POST `/api/v1/admin/books` | Admin | 201 BookResponse | Добавить книгу |
| PUT `/api/v1/admin/books/{id}` | Admin | 200 BookResponse | Изменить книгу |
| PATCH `/api/v1/admin/books/{id}/visibility` | Admin | 204 без тела | Скрыть или вернуть книгу в продажу |
| DELETE `/api/v1/admin/books/{id}` | Admin | 200 MutationReceipt | Удалить допустимую книгу |
| GET `/api/v1/admin/orders` | Admin | 200 Page<OrderResponse> | Заказы всех пользователей |
| GET `/internal/v1/books` | Service | 200 BookBaseResponse[] | Основные данные книг |

### CommunityService

| Метод и путь | Доступ | Результат | Назначение |
|---|---|---|---|
| GET `/api/v1/books/{bookId}/reviews` | Optional | 200 ReviewResponse[] | Отзывы книги |
| POST `/api/v1/reviews` | User | 201 ReviewMutationResponse | Оставить отзыв |
| POST `/api/v1/reviews/{id}/vote` | User | 200 ReviewResponse | Проголосовать за отзыв |
| POST `/api/v1/reviews/{id}/report` | User | 200 ReviewResponse | Пожаловаться на отзыв |
| DELETE `/api/v1/reviews/{id}` | User | 200 MutationReceipt | Удалить свой отзыв |
| GET `/api/v1/favorites` | User | 200 FavoriteResponse[] | Своё избранное |
| GET `/api/v1/users/{userId}/favorites` | Optional | 200 FavoriteResponse[] | Разрешённое избранное пользователя |
| PUT `/api/v1/favorites/{bookId}` | User | 204 без тела | Добавить книгу в избранное |
| DELETE `/api/v1/favorites/{bookId}` | User | 204 без тела | Убрать книгу из избранного |
| GET `/api/v1/admin/reviews` | Admin | 200 Page<AdminReviewResponse> | Отзывы для модерации |
| DELETE `/api/v1/admin/reviews/{id}` | Admin | 200 MutationReceipt | Удалить отзыв администратором |
| DELETE `/api/v1/admin/books/{bookId}/reviews` | Admin | 200 MutationReceipt | Очистить отзывы книги |
| GET `/internal/v1/books/social-summary` | Service | 200 BookSocialSummary[] | Социальная сводка книг |

### StatisticsService

| Метод и путь | Доступ | Результат | Назначение |
|---|---|---|---|
| GET `/api/v1/leaderboard` | Optional | 200 LeaderboardResponse | Рейтинг покупателей |
| GET `/api/v1/statistics/mine` | User | 200 UserStatisticsResponse | Свои показатели |
| GET `/api/v1/users/{userId}/statistics` | Optional | 200 UserStatisticsResponse | Разрешённая статистика пользователя |
| GET `/api/v1/admin/statistics` | Admin | 200 DashboardResponse | Сводка магазина |
| GET `/api/v1/statistics/events/{eventId}` | User | 200 EventStatusResponse | Проверить обработку своего события |

## Правила отдельных операций

### IdentityService POST /api/v1/auth/register

Имя 1–64 символа после trim, пароль 8–128. Имя нормализуется invariant uppercase; роль только User. USERNAME_TAKEN при конфликте. Возвращает EventId регистрации; токен получается отдельным входом.

Проектные ошибки: 400, 409, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService POST /api/v1/auth/login

Неверное имя или пароль: одинаковый INVALID_CREDENTIALS. Пароль 1–128; не нормализуется. JWT содержит sub, role, iss, aud, exp; время UTC.

Проектные ошибки: 400, 401, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /api/v1/profile

Свой полный профиль

Проектные ошибки: 400, 401, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService PUT /api/v1/profile

Полная замена полей профиля. Email может быть пустым; непустой должен иметь формат email. Роль, имя и UserId не меняются. Лимиты строк соответствуют IdentityDb; изображения/data URL не более 2 MiB UTF-8.

Проектные ошибки: 400, 401, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /api/v1/users/{userId}/profile

Не содержит email и адресных полей даже для Admin; собственный полный профиль доступен через /profile.

Проектные ошибки: 400, 404, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /api/v1/admin/users

SortBy: username (по умолчанию), createdAt. Search ищет по имени. PageNumber ≥ 1, PageSize 1–100, по умолчанию 20; второй порядок UserId.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /internal/v1/users/{userId}/access

Нет пользователя: 200 с Exists=false и всеми флагами false. Разрешены служебные клиенты Store, Community, Statistics.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /internal/v1/users

ids передаётся повторяемым query-параметром, 1–200 положительных ID. Неизвестные ID пропускаются. Клиенты Store, Community, Statistics.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService GET /internal/v1/users/search

search: 1–64 символа после trim; весь результат для небольшого учебного набора. Клиенты Store, Community, Statistics.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService DELETE /api/v1/admin/users/{userId}

Admin удаляет User. Цель Admin защищена (409 PROTECTED_ACCOUNT). Неизвестный ID — 404. Повтор для удалённого User — 204. Профиль скрывается, вход закрывается, заказы с адресами и отзывы сохраняются без изменений. UserDeleted поступает в Statistics.

Проектные ошибки: 400, 401, 403, 404, 409, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### IdentityService DELETE /api/v1/profile

Без тела. ID берётся только из JWT. Обычный User удаляет только себя. Удаление Admin защищено (409 PROTECTED_ACCOUNT). Профиль скрывается, доступ прекращается, клиент удаляет токен. Заказы и отзывы сохраняются. Повтор со старым токеном — 401.

Проектные ошибки: 401, 409, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/books

Без скрытых/удалённых книг; поиск, фильтры, сортировка и пагинация выполняются в браузере. Нет отзывов: SocialAvailable=true, AverageRating=null, CommentsCount=0. Сбой Community: SocialAvailable=false, Social=null, ответ 200.

Проектные ошибки: 400, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/books/{id}

Скрытая/удалённая/неизвестная книга: BOOK_NOT_FOUND. Сбой Community даёт 200 с SocialAvailable=false; SoldCount читается из StoreDb.

Проектные ошибки: 400, 404, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService POST /api/v1/orders

1–100 позиций; BookId > 0, Quantity 1–100000. Повторные BookId объединяются с проверкой переполнения. Адрес 1–1000 символов после trim. Непустой UUID IdempotencyKey. Цены определяет сервер. Повтор того же ключа/содержимого: 200 с прежним заказом; другая нагрузка: IDEMPOTENCY_CONFLICT. Нет доступной книги/остатка: BOOK_UNAVAILABLE/INSUFFICIENT_STOCK; конкуренция: CONCURRENCY_CONFLICT (409). Брокер/Redis не отменяют сохранённый заказ.

Проектные ошибки: 400, 401, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/orders/mine

С адресами; Date по убыванию, затем Id. Без серверной пагинации для учебного объёма.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/users/{userId}/orders

Владелец/Admin обходят флаг ShowOrderHistory и видят DeliveryAddress. Прочие получают историю только при открытом флаге, поле DeliveryAddress отсутствует в JSON. Закрыто: PRIVATE_SECTION; нет пользователя: USER_NOT_FOUND; сбой проверки: DEPENDENCY_UNAVAILABLE. Без токена допускается открытая история. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.

Проектные ошибки: 400, 401, 403, 404, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/admin/books

Включает скрытые, исключает логически удалённые. SortBy: title (default), price, stock, createdAt; Search по названию/автору. При сбое Community социальная часть недоступна, основные данные возвращаются.

Проектные ошибки: 400, 401, 403, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService POST /api/v1/admin/books

Title 1–300, Author 1–200; Price ≥ 0, Stock ≥ 0; Description до 1000; изображение до 2 MiB UTF-8. RowVersion должен отсутствовать/null. CSV-импорт остаётся последовательными запросами клиента.

Проектные ошибки: 400, 401, 403, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService PUT /api/v1/admin/books/{id}

Полная замена полей BookUpsertRequest; RowVersion обязателен, 8 байтов в Base64. Устаревшая версия: CONCURRENCY_CONFLICT. Удалённая книга: BOOK_NOT_FOUND.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService PATCH /api/v1/admin/books/{id}/visibility

hidden — обязательный query bool, version — обязательный query Base64 из 8 байтов (URL-encoded). Удалённую книгу восстановить нельзя.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService DELETE /api/v1/admin/books/{id}

version — обязательный query Base64 из 8 байтов. При наличии позиций заказов: BOOK_HAS_ORDERS (409), используйте скрытие. Возвращённый EventId относится к BookDeleted для Community, а не к статусу Statistics. Клиент перечитывает каталог; статистика после цепочки очистки обновляется обычным периодическим чтением.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /api/v1/admin/orders

С адресами. SortBy: date (default descending), totalPrice; Search по имени через Identity. При сбое зависимого поиска: 503. PageSize 1–100.

Проектные ошибки: 400, 401, 403, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StoreService GET /internal/v1/books

Клиент Community. ids: 1–200 положительных значений. Возвращает существующие, включая скрытые и отметки удаления; неизвестные пропускаются. Читает только StoreDb, Community не вызывает.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService GET /api/v1/books/{bookId}/reviews

Порядок CreatedAt descending, затем Id; без токена MyVote=0, IsReportedByMe=false. Пустой список означает отсутствие отзывов. Недоступность Store при проверке книги: 503, удалённая книга: 404. ReportsCount — число жалоб, их авторы не раскрываются.

Проектные ошибки: 400, 401, 404, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService POST /api/v1/reviews

Rating обязателен 0–10; Text обязателен, может быть пустым, до 1000 символов. Один отзыв пользователя на книгу; повтор: REVIEW_EXISTS. Книга проверяется в Store. Возвращает StatisticsEventId для проверки обработки.

Проектные ошибки: 400, 401, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService POST /api/v1/reviews/{id}/vote

Value только -1 или 1. Повтор текущего голоса снимает голос, противоположный меняет. За собственный отзыв нельзя: OWN_REVIEW_ACTION. Команда переключающая, автоматический сетевой повтор запрещён.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService POST /api/v1/reviews/{id}/report

Без тела. На собственный отзыв нельзя. Повторная жалоба не создаёт дубль, возвращает текущее состояние.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService DELETE /api/v1/reviews/{id}

Владелец или Admin; остальные FORBIDDEN. EventIds содержит ReviewChanged для Statistics. Повторное удаление: 404.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService GET /api/v1/favorites

Сортировка AddedAt descending, затем Book.Id. Данные книг проверяются пакетно через Store, удалённые исключаются. Сбой Store: 503.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService GET /api/v1/users/{userId}/favorites

Владелец/Admin обходят ShowFavorites; остальные, включая гостя, только при открытом флаге. Закрыто: PRIVATE_SECTION. Сбой проверки прав или книги: DEPENDENCY_UNAVAILABLE. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.

Проектные ошибки: 400, 401, 403, 404, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService PUT /api/v1/favorites/{bookId}

Без тела. Повторное добавление: 204, дубликата нет. Книга должна существовать и не быть удалённой.

Проектные ошибки: 400, 401, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService DELETE /api/v1/favorites/{bookId}

Повторное удаление также 204.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService GET /api/v1/admin/reviews

onlyReported default false. SortBy: createdAt (default descending), rating, reportsCount. Search по тексту/автору; названия книг пакетно из Store; сбой зависимости 503.

Проектные ошибки: 400, 401, 403, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService DELETE /api/v1/admin/reviews/{id}

Возвращает EventIds событий ReviewChanged.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService DELETE /api/v1/admin/books/{bookId}/reviews

По событию ReviewChanged на удалённый отзыв. EventIds может быть пустым при отсутствии отзывов. Книга проверяется в Store; сбой 503.

Проектные ошибки: 400, 401, 403, 404, 409, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### CommunityService GET /internal/v1/books/social-summary

Клиент Store. ids: 1–200 положительных значений. Один результат на каждый уникальный ID; при отсутствии данных счётчики 0, средняя null. Читает только CommunityDb; существование книги здесь не проверяется.

Проектные ошибки: 400, 401, 403, 500. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StatisticsService GET /api/v1/leaderboard

SortBy: booksBought (default), moneySpent, commentsLeft; только descending=true. Показатели > 0, затем текущее Username по возрастанию, затем UserId. Rank — последовательный номер в полном рейтинге до поиска/пагинации. Search по имени. Без JWT CurrentUserRanks=null; нулевой показатель даёт null для места. PageSize 1–100.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StatisticsService GET /api/v1/statistics/mine

При отсутствии фактов показатели 0.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StatisticsService GET /api/v1/users/{userId}/statistics

Владелец/Admin обходят ShowStats; остальные, включая гостя, только при открытом флаге. Нет пользователя: 404; закрыто:403; сбой Identity:503. Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.

Проектные ошибки: 400, 401, 403, 404, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StatisticsService GET /api/v1/admin/statistics

Число пользователей, заказов, книг, отзывов, выручка и средняя всех активных оценок. Нет отзывов: средняя 0. Только локальные факты, показатели могут отставать до обработки события.

Проектные ошибки: 400, 401, 403, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.

### StatisticsService GET /api/v1/statistics/events/{eventId}

Непустой UUID. Для обработанного события инициатора/Admin Processed=true. Для неизвестного, ещё не обработанного и недоступного чужого события одинаковый 200 Processed=false. Принимаются EventId UserRegistered, OrderCreated, ReviewChanged, не BookDeleted. Опрос до 30 секунд с интервалом 500 мс, затем сообщение об отставании и периодическое чтение 5 секунд только видимой вкладки; это не задержка операции.

Проектные ошибки: 400, 401, 500, 503. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.
