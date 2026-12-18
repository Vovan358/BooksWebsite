"""Generate design-only controller signatures from the class model and route register."""
from pathlib import Path
import runpy,re,json,html
ROOT=Path(__file__).resolve().parent.parent
API=ROOT/'api';API.mkdir(exist_ok=True)
model=runpy.run_path(str(Path(__file__).with_name('build_revision.py')))['model']
routes=[]
def route(service,controller,action,verb,path,access,success,errors,summary,notes=''):
    routes.append(dict(service=service,controller=controller,action=action,verb=verb,path=path,access=access,success=success,errors=errors,summary=summary,notes=notes))
def r(c,a,v,p,access='Public',ok=200,errors='400,500',summary='',notes=''):
    route(s,c,a,v,p,access,ok,errors,summary,notes)
s='IdentityService'
r('AuthController','Register','POST','/api/v1/auth/register',ok=201,errors='400,409,500',summary='Регистрация пользователя',notes='Имя 1–64 символа после trim, пароль 8–128. Имя нормализуется invariant uppercase; роль только User. USERNAME_TAKEN при конфликте. Возвращает EventId регистрации; токен получается отдельным входом.')
r('AuthController','Login','POST','/api/v1/auth/login',errors='400,401,500',summary='Вход и получение JWT',notes='Неверное имя или пароль: одинаковый INVALID_CREDENTIALS. Пароль 1–128; не нормализуется. JWT содержит sub, role, iss, aud, exp; время UTC.')
r('ProfileController','GetMine','GET','/api/v1/profile','User',summary='Свой полный профиль')
r('ProfileController','UpdateMine','PUT','/api/v1/profile','User',summary='Сохранить свой профиль',notes='Полная замена полей профиля. Email может быть пустым; непустой должен иметь формат email. Роль, имя и UserId не меняются. Лимиты строк соответствуют IdentityDb; изображения/data URL не более 2 MiB UTF-8.')
r('ProfileController','GetPublic','GET','/api/v1/users/{userId}/profile',errors='400,404,500',summary='Публичная часть профиля',notes='Не содержит email и адресных полей даже для Admin; собственный полный профиль доступен через /profile.')
r('AdminUsersController','List','GET','/api/v1/admin/users','Admin',summary='Список пользователей',notes='SortBy: username (по умолчанию), createdAt. Search ищет по имени. PageNumber ≥ 1, PageSize 1–100, по умолчанию 20; второй порядок UserId.')
r('InternalUsersController','GetAccess','GET','/internal/v1/users/{userId}/access','Service',summary='Существование и приватность пользователя',notes='Нет пользователя: 200 с Exists=false и всеми флагами false. Разрешены служебные клиенты Store, Community, Statistics.')
r('InternalUsersController','GetMany','GET','/internal/v1/users','Service',summary='Имена пользователей по списку ID',notes='ids передаётся повторяемым query-параметром, 1–200 положительных ID. Неизвестные ID пропускаются. Клиенты Store, Community, Statistics.')
r('InternalUsersController','SearchIds','GET','/internal/v1/users/search','Service',summary='Найти ID по имени',notes='search: 1–64 символа после trim; весь результат для небольшого учебного набора. Клиенты Store, Community, Statistics.')
r('AdminUsersController','Delete','DELETE','/api/v1/admin/users/{userId}','Admin',204,'400,404,409,500',summary='Удалить учётную запись обычного пользователя',notes='Admin удаляет User. Цель Admin защищена (409 PROTECTED_ACCOUNT). Неизвестный ID — 404. Повтор для удалённого User — 204. Профиль скрывается, вход закрывается, заказы с адресами и отзывы сохраняются без изменений. UserDeleted поступает в Statistics.')
r('ProfileController','DeleteMine','DELETE','/api/v1/profile','User',204,'409,500',summary='Удалить свой аккаунт',notes='Без тела. ID берётся только из JWT. Обычный User удаляет только себя. Удаление Admin защищено (409 PROTECTED_ACCOUNT). Профиль скрывается, доступ прекращается, клиент удаляет токен. Заказы и отзывы сохраняются. Повтор со старым токеном — 401.')
s='StoreService'
r('BooksController','GetAll','GET','/api/v1/books',summary='Полный доступный каталог',notes='Без скрытых/удалённых книг; поиск, фильтры, сортировка и пагинация выполняются в браузере. Нет отзывов: SocialAvailable=true, AverageRating=null, CommentsCount=0. Сбой Community: SocialAvailable=false, Social=null, ответ 200.')
r('BooksController','Get','GET','/api/v1/books/{id}',errors='400,404,500',summary='Карточка доступной книги',notes='Скрытая/удалённая/неизвестная книга: BOOK_NOT_FOUND. Сбой Community даёт 200 с SocialAvailable=false; SoldCount читается из StoreDb.')
r('OrdersController','Create','POST','/api/v1/orders','User',201,'400,409,500',summary='Оформить заказ',notes='1–100 позиций; BookId > 0, Quantity 1–100000. Повторные BookId объединяются с проверкой переполнения. Адрес 1–1000 символов после trim. Непустой UUID IdempotencyKey. Цены определяет сервер. Повтор того же ключа/содержимого: 200 с прежним заказом; другая нагрузка: IDEMPOTENCY_CONFLICT. Нет доступной книги/остатка: BOOK_UNAVAILABLE/INSUFFICIENT_STOCK; конкуренция: CONCURRENCY_CONFLICT (409). Брокер/Redis не отменяют сохранённый заказ.')
r('OrdersController','Mine','GET','/api/v1/orders/mine','User',summary='Свои заказы',notes='С адресами; Date по убыванию, затем Id. Без серверной пагинации для учебного объёма.')
r('OrdersController','ForUser','GET','/api/v1/users/{userId}/orders','Optional',errors='400,403,404,503,500',summary='Разрешённая история пользователя',notes='Владелец/Admin обходят флаг ShowOrderHistory и видят DeliveryAddress. Прочие получают историю только при открытом флаге, поле DeliveryAddress отсутствует в JSON. Закрыто: PRIVATE_SECTION; нет пользователя: USER_NOT_FOUND; сбой проверки: DEPENDENCY_UNAVAILABLE. Без токена допускается открытая история.')
r('AdminStoreController','Books','GET','/api/v1/admin/books','Admin',summary='Каталог администратора',notes='Включает скрытые, исключает логически удалённые. SortBy: title (default), price, stock, createdAt; Search по названию/автору. При сбое Community социальная часть недоступна, основные данные возвращаются.')
r('AdminStoreController','Create','POST','/api/v1/admin/books','Admin',201,'400,500',summary='Добавить книгу',notes='Title 1–300, Author 1–200; Price ≥ 0, Stock ≥ 0; Description до 1000; изображение до 2 MiB UTF-8. RowVersion должен отсутствовать/null. CSV-импорт остаётся последовательными запросами клиента.')
r('AdminStoreController','Update','PUT','/api/v1/admin/books/{id}','Admin',200,'400,404,409,500',summary='Изменить книгу',notes='Полная замена полей BookUpsertRequest; RowVersion обязателен, 8 байтов в Base64. Устаревшая версия: CONCURRENCY_CONFLICT. Удалённая книга: BOOK_NOT_FOUND.')
r('AdminStoreController','SetHidden','PATCH','/api/v1/admin/books/{id}/visibility','Admin',204,'400,404,409,500',summary='Скрыть или вернуть книгу в продажу',notes='hidden — обязательный query bool, version — обязательный query Base64 из 8 байтов (URL-encoded). Удалённую книгу восстановить нельзя.')
r('AdminStoreController','Delete','DELETE','/api/v1/admin/books/{id}','Admin',200,'400,404,409,500',summary='Удалить допустимую книгу',notes='version — обязательный query Base64 из 8 байтов. При наличии позиций заказов: BOOK_HAS_ORDERS (409), используйте скрытие. Возвращённый EventId относится к BookDeleted для Community, а не к статусу Statistics. Клиент перечитывает каталог; статистика после цепочки очистки обновляется обычным периодическим чтением.')
r('AdminStoreController','Orders','GET','/api/v1/admin/orders','Admin',summary='Заказы всех пользователей',notes='С адресами. SortBy: date (default descending), totalPrice; Search по имени через Identity. При сбое зависимого поиска: 503. PageSize 1–100.')
r('InternalBooksController','Lookup','GET','/internal/v1/books','Service',summary='Основные данные книг',notes='Клиент Community. ids: 1–200 положительных значений. Возвращает существующие, включая скрытые и отметки удаления; неизвестные пропускаются. Читает только StoreDb, Community не вызывает.')
s='CommunityService'
r('ReviewsController','ForBook','GET','/api/v1/books/{bookId}/reviews','Optional',errors='400,404,503,500',summary='Отзывы книги',notes='Порядок CreatedAt descending, затем Id; без токена MyVote=0, IsReportedByMe=false. Пустой список означает отсутствие отзывов. Недоступность Store при проверке книги: 503, удалённая книга: 404. ReportsCount — число жалоб, их авторы не раскрываются.')
r('ReviewsController','Create','POST','/api/v1/reviews','User',201,'400,404,409,503,500',summary='Оставить отзыв',notes='Rating обязателен 0–10; Text обязателен, может быть пустым, до 1000 символов. Один отзыв пользователя на книгу; повтор: REVIEW_EXISTS. Книга проверяется в Store. Возвращает StatisticsEventId для проверки обработки.')
r('ReviewsController','Vote','POST','/api/v1/reviews/{id}/vote','User',200,'400,403,404,409,503,500',summary='Проголосовать за отзыв',notes='Value только -1 или 1. Повтор текущего голоса снимает голос, противоположный меняет. За собственный отзыв нельзя: OWN_REVIEW_ACTION. Команда переключающая, автоматический сетевой повтор запрещён.')
r('ReviewsController','Report','POST','/api/v1/reviews/{id}/report','User',200,'400,403,404,409,503,500',summary='Пожаловаться на отзыв',notes='Без тела. На собственный отзыв нельзя. Повторная жалоба не создаёт дубль, возвращает текущее состояние.')
r('ReviewsController','Delete','DELETE','/api/v1/reviews/{id}','User',200,'400,403,404,409,500',summary='Удалить свой отзыв',notes='Владелец или Admin; остальные FORBIDDEN. EventIds содержит ReviewChanged для Statistics. Повторное удаление: 404.')
r('FavoritesController','Mine','GET','/api/v1/favorites','User',errors='400,503,500',summary='Своё избранное',notes='Сортировка AddedAt descending, затем Book.Id. Данные книг проверяются пакетно через Store, удалённые исключаются. Сбой Store: 503.')
r('FavoritesController','ForUser','GET','/api/v1/users/{userId}/favorites','Optional',errors='400,403,404,503,500',summary='Разрешённое избранное пользователя',notes='Владелец/Admin обходят ShowFavorites; остальные, включая гостя, только при открытом флаге. Закрыто: PRIVATE_SECTION. Сбой проверки прав или книги: DEPENDENCY_UNAVAILABLE.')
r('FavoritesController','Add','PUT','/api/v1/favorites/{bookId}','User',204,'400,404,409,503,500',summary='Добавить книгу в избранное',notes='Без тела. Повторное добавление: 204, дубликата нет. Книга должна существовать и не быть удалённой.')
r('FavoritesController','Remove','DELETE','/api/v1/favorites/{bookId}','User',204,'400,500',summary='Убрать книгу из избранного',notes='Повторное удаление также 204.')
r('AdminReviewsController','List','GET','/api/v1/admin/reviews','Admin',errors='400,503,500',summary='Отзывы для модерации',notes='onlyReported default false. SortBy: createdAt (default descending), rating, reportsCount. Search по тексту/автору; названия книг пакетно из Store; сбой зависимости 503.')
r('AdminReviewsController','Delete','DELETE','/api/v1/admin/reviews/{id}','Admin',200,'400,404,409,500',summary='Удалить отзыв администратором',notes='Возвращает EventIds событий ReviewChanged.')
r('AdminReviewsController','ClearBook','DELETE','/api/v1/admin/books/{bookId}/reviews','Admin',200,'400,404,409,503,500',summary='Очистить отзывы книги',notes='По событию ReviewChanged на удалённый отзыв. EventIds может быть пустым при отсутствии отзывов. Книга проверяется в Store; сбой 503.')
r('InternalSocialController','Get','GET','/internal/v1/books/social-summary','Service',summary='Социальная сводка книг',notes='Клиент Store. ids: 1–200 положительных значений. Один результат на каждый уникальный ID; при отсутствии данных счётчики 0, средняя null. Читает только CommunityDb; существование книги здесь не проверяется.')
s='StatisticsService'
r('LeaderboardController','Get','GET','/api/v1/leaderboard','Optional',errors='400,503,500',summary='Рейтинг покупателей',notes='SortBy: booksBought (default), moneySpent, commentsLeft; только descending=true. Показатели > 0, затем текущее Username по возрастанию, затем UserId. Rank — последовательный номер в полном рейтинге до поиска/пагинации. Search по имени. Без JWT CurrentUserRanks=null; нулевой показатель даёт null для места. PageSize 1–100.')
r('UserStatisticsController','Mine','GET','/api/v1/statistics/mine','User',summary='Свои показатели',notes='При отсутствии фактов показатели 0.')
r('UserStatisticsController','ForUser','GET','/api/v1/users/{userId}/statistics','Optional',errors='400,403,404,503,500',summary='Разрешённая статистика пользователя',notes='Владелец/Admin обходят ShowStats; остальные, включая гостя, только при открытом флаге. Нет пользователя: 404; закрыто:403; сбой Identity:503.')
r('AdminStatisticsController','Dashboard','GET','/api/v1/admin/statistics','Admin',summary='Сводка магазина',notes='Число пользователей, заказов, книг, отзывов, выручка и средняя всех активных оценок. Нет отзывов: средняя 0. Только локальные факты, показатели могут отставать до обработки события.')
r('EventStatusController','Get','GET','/api/v1/statistics/events/{eventId}','User',summary='Проверить обработку своего события',notes='Непустой UUID. Для обработанного события инициатора/Admin Processed=true. Для неизвестного, ещё не обработанного и недоступного чужого события одинаковый 200 Processed=false. Принимаются EventId UserRegistered, OrderCreated, ReviewChanged, не BookDeleted. Опрос до 30 секунд с интервалом 500 мс, затем сообщение об отставании и периодическое чтение 5 секунд только видимой вкладки; это не задержка операции.')

for row in routes:
    if row['action']=='ForUser': row['notes']+=' Удалённый профиль недоступен по этому маршруту даже Admin (404). Администратор видит сохранённые заказы через общий список заказов.'
    errors=set(map(int,row['errors'].split(',')))
    if row['access']!='Public':errors.add(401)
    if row['service']!='IdentityService' and row['access'] in ['User','Admin','Optional']:errors.add(503)
    if row['access'] in ['Admin','Service']:errors.add(403)
    if row['controller']=='AdminStoreController' and row['action']=='Orders':errors.add(503)
    row['errors']=sorted(errors)

limits={'Username':64,'Password':128,'Title':300,'Author':200,'Description':1000,'Email':254,'Country':100,'City':100,'Street':200,'House':32,'Apartment':32,'PickupPoint':300,'DeliveryAddress':1000,'Text':1000,'Search':200,'SortBy':32,'ImageUrl':2097152,'AvatarUrl':2097152}
for idx,p in enumerate(model['pages'],1):
    service=p['name'];folder=API/service;folder.mkdir(exist_ok=True)
    (folder/f'{service}.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup><TargetFramework>net9.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><GenerateDocumentationFile>true</GenerateDocumentationFile><NoWarn>1591</NoWarn><NuGetAudit>false</NuGetAudit></PropertyGroup>
  <ItemGroup><PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.0" /><Compile Include="../Support.cs" Link="Support.cs" /></ItemGroup>
</Project>
''',encoding='utf-8')
    code=['using System.ComponentModel.DataAnnotations;','using System.Text.Json.Serialization;','namespace Contracts;']
    for n in p['nodes']:
        if n['layer']!=0:continue
        code += [f'public sealed class {n["name"]}','{']
        for attr in n['attrs']:
            name,typ=attr.removeprefix('+ ').split(': ',1)
            if not typ.endswith('?') and n['name']!='ListQuery':code.append('    [Required(AllowEmptyStrings = true)]')
            if typ.rstrip('?')=='string' and name in limits:
                limit=60 if name=='Description' and 'Profile' in n['name'] else limits[name]
                code.append(f'    [MaxLength({limit})]')
            if n['name']=='ListQuery' and name=='PageNumber':code.append('    [Range(1, int.MaxValue)]')
            if n['name']=='ListQuery' and name=='PageSize':code.append('    [Range(1, 100)]')
            if name=='Rating':code.append('    [Range(0, 10)]')
            if name=='Value' and n['name']=='VoteRequest':code.append('    [Range(-1, 1)]')
            if name=='Quantity' and n['name']=='OrderLineRequest':code.append('    [Range(1, 100000)]')
            if name in ['Stock','Price'] and n['name']=='BookUpsertRequest':code.append('    [Range(0, long.MaxValue)]')
            if name=='Items' and n['name']=='CreateOrderRequest':code+=['    [MinLength(1), MaxLength(100)]']
            if name=='DeliveryAddress' and n['name']=='OrderResponse':code.append('    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]')
            init=' = default!;'
            if n['name']=='ListQuery':init={'Search':'','SortBy':' = "";','Descending':' = true;','PageNumber':' = 1;','PageSize':' = 20;'}[name]
            code.append(f'    public {typ} {name} {{ get; set; }}{init}')
        code+=['}']
    (folder/'Contracts.cs').write_text('\n'.join(code)+'\n',encoding='utf-8')
    ctrl=['using Microsoft.AspNetCore.Mvc;','using System.ComponentModel.DataAnnotations;','using Contracts;','using DesignSupport;']
    for n in p['nodes']:
        if not n['name'].endswith('Controller'):continue
        ctrl += ['[ApiController]',f'public sealed class {n["name"]} : ControllerBase','{']
        for method in n['methods']:
            match=re.fullmatch(r'\+ (\w+)\((.*)\): (.+)',method);action,params,ret=match.groups()
            row=next(x for x in routes if x['service']==service and x['controller']==n['name'] and x['action']==action)
            response=ret.removeprefix('Task<').removesuffix('>')
            response_type=response.removeprefix('ActionResult<').removesuffix('>') if response.startswith('ActionResult<') else None
            row['response']=response_type
            ctrl += [f'    /// <summary>{html.escape(row["summary"])}</summary>',f'    /// <remarks>{html.escape(row["notes"])}</remarks>',f'    [Http{row["verb"].title()}("{row["path"]}")]',f'    [ContractAccess("{row["access"]}")]',f'    [ProducesResponseType({"typeof("+response_type+"), " if response_type else ""}{row["success"]})]']
            if n['name']=='OrdersController' and action=='Create':ctrl+=['    [ProducesResponseType(typeof(OrderResponse), 200)]']
            for status in row['errors']:ctrl.append(f'    [ProducesResponseType(typeof(ApiError), {status})]')
            parts=[]
            for param in params.split(', ') if params else []:
                name,typ=param.split(': ')
                source='Body' if name=='request' else 'Route' if '{'+name+'}' in row['path'] else 'Query'
                annot=f'[From{source}] '
                if name in ['id','bookId','userId']:annot+='[Range(1, int.MaxValue)] '
                if name=='ids':annot+='[Required, MinLength(1), MaxLength(200)] '
                if name=='version':annot+='[Required, MinLength(8), MaxLength(8)] '
                if name=='hidden':annot+='[Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] '
                default=' = false' if name=='onlyReported' else ''
                parts.append(f'{annot}{typ} {name}{default}')
            ctrl += [f'    public {ret} {action}({", ".join(parts)}) => throw new NotImplementedException("Design only");','']
        ctrl+=['}']
    (folder/'Controllers.cs').write_text('\n'.join(ctrl)+'\n',encoding='utf-8')
    (folder/'Program.cs').write_text(f'''using DesignSupport;
await DesignHost.RunAsync(args, "{service}", {5180+idx});
''',encoding='utf-8')

(API/'routes.json').write_text(json.dumps(routes,ensure_ascii=False,indent=2),encoding='utf-8')
lines=['# API контракты и Swagger','', 'Статус: проектные сигнатуры без бизнес-реализации. Swagger JSON генерируется ASP.NET Core и Swashbuckle из контроллеров и DTO. Все вызовы операций на стенде возвращают 501 DESIGN_ONLY.','', '## Реестр методов','']
for service in [p['name'] for p in model['pages']]:
    lines += [f'### {service}','', '| Метод и путь | Доступ | Результат | Назначение |','|---|---|---|---|']
    for row in routes:
        if row['service']==service:lines.append(f'| {row["verb"]} `{row["path"]}` | {row["access"]} | {row["success"]} {row["response"] or "без тела"} | {row["summary"]} |')
    lines+=['']
lines+=['## Правила отдельных операций','']
for row in routes:
    lines += [f'### {row["service"]} {row["verb"]} {row["path"]}','',row['notes'] or row['summary'], '', 'Проектные ошибки: '+', '.join(map(str,row['errors']))+'. Каждый ответ ошибки содержит ApiError; 501 используется только в проектном стенде.','']
(ROOT/'10-api-contracts.md').write_text('\n'.join(lines),encoding='utf-8')
print('Generated controller signatures:',len(routes))
