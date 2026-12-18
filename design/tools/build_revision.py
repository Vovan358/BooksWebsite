"""Build the revised five editable draw.io files without overwriting the first review."""
from pathlib import Path
import runpy
import xml.etree.ElementTree as ET
base=Path(__file__).resolve().parent.parent/'diagrams'
old=base/'draw io'
out=base/'new draw io'
out.mkdir(exist_ok=True)
def page(name,w=1680,h=1050):
    global root
    d=ET.Element('diagram',name=name,id=name.replace(' ','-'))
    m=ET.SubElement(d,'mxGraphModel',page='1',pageWidth=str(w),pageHeight=str(h),grid='1',gridSize='10')
    root=ET.SubElement(m,'root')
    ET.SubElement(root,'mxCell',id='0')
    ET.SubElement(root,'mxCell',id='1',parent='0')
    return d
def box(key,x,y,w,h,value,color='#e7f1ff',size=19):
    style=f'whiteSpace=wrap;html=0;rounded=1;arcSize=8;strokeColor=#56728b;fillColor={color};fontColor=#172f47;fontSize={size};spacing=9;'
    if color=='none':style+='strokeColor=none;align=left;fontStyle=1;'
    c=ET.SubElement(root,'mxCell',id=key,parent='1',vertex='1',value=value,style=style)
    ET.SubElement(c,'mxGeometry',x=str(x),y=str(y),width=str(w),height=str(h),attrib={'as':'geometry'})
def edge(a,b,label='',points=(),ports=(.5,1,.5,0),color='#3f6286'):
    x,y,u,v=ports
    c=ET.SubElement(root,'mxCell',id='edge'+str(len(root)),edge='1',parent='1',source=a,target=b,value=label,style=f'edgeStyle=none;exitX={x};exitY={y};entryX={u};entryY={v};strokeWidth=2;strokeColor={color};endArrow=open;endFill=0;fontSize=16;labelBackgroundColor=#ffffff;')
    g=ET.SubElement(c,'mxGeometry',relative='1',attrib={'as':'geometry'})
    arr=ET.SubElement(g,'Array',attrib={'as':'points'})
    for x,y in points:ET.SubElement(arr,'mxPoint',x=str(x),y=str(y))
def save(name,*pages):
    f=ET.Element('mxfile',host='app.diagrams.net',type='device')
    f.extend(pages)
    ET.indent(f)
    ET.ElementTree(f).write(out/(name+'.drawio'),encoding='utf-8',xml_declaration=True)
def title(t):box('title',30,12,1610,58,t,'none',28)
names=['Identity','Store','Community','Statistics']
green='#def4eb';gold='#fff1d6';purple='#eee8fb'
d=page('01 System')
title('BooksWebsite  /  Компоненты системы')
box('client',595,85,490,68,'Браузер  ·  React','#f1f5f9',22)
box('gateway',220,224,1240,94,'Nginx  ·  API Gateway  ·  единая точка входа\nHTTPS снаружи  /  HTTP внутри сети  /  только разрешённые маршруты /api/v1',green,21)
edge('client','gateway','HTTPS  ·  JSON')
for i,n in enumerate(names):
    x=40+i*410
    box(n,x,414,370,104,n+'Service\n'+['Профили, вход и удаление User','Книги, остатки и заказы','Отзывы, жалобы и избранное','Сводка и рейтинги'][i])
    edge('gateway',n,'H'+str(i+1)+'  ·  HTTP / JSON',ports=((x+185-220)/1240,1,.5,0))
    box(n+'Db',x,610,370,88,n+'Db\nSQL Server' if i<3 else 'InfluxDB OSS 2.x  ·  NoSQL\nBucket books_stats',gold)
    edge(n,n+'Db','SQL / TCP' if i<3 else 'HTTP  ·  запись и Flux')
box('cache',450,776,370,76,'Redis  ·  кэш каталога',purple)
edge('Store','cache','RESP',[(435,466),(435,814)],(0,.5,0,.5))
box('mq',860,776,780,76,'RabbitMQ  ·  события E1–E5  ·  AMQP  /  см. лист 02',gold)
for i,n in enumerate(names):
    x=40+i*410+370
    target=910+i*215
    edge(n,'mq','',[(x+10,490),(x+10,720+i*12),(target,720+i*12)],(1,.73,(target-860)/780,0),'#ae6c20')
    root[-1].set('style',root[-1].get('style').replace('endArrow=open','endArrow=none'))
box('note',40,884,1600,116,'Линии к RabbitMQ показывают подключение. Направления событий указаны на схеме 02.\nТри базы SQL Server и один bucket InfluxDB. Каждый сервис работает только со своими данными.\nNginx и RabbitMQ относятся к инфраструктуре. В системе четыре прикладных сервиса.','#f1f5f9')
save('components-01',d)
d=page('02 Routing')
title('Маршрутизация  /  Публичные и внутренние интерфейсы')
box('web',595,82,490,64,'React  ·  покупатель или Admin')
box('gateway',45,204,1590,92,'Nginx  ·  маршрутизация по HTTP-методу и полному пути  ·  JWT передаётся сервису\nВнешние запросы к /internal/* запрещены. Служебный X-Service-Key от браузера удаляется.',green)
edge('web','gateway','HTTPS')
for i,n in enumerate(names):
    x=40+i*410
    box(n,x,370,370,185,n+'Service\n\n'+['auth, profile, users/{id}/profile\nadmin/users\nDELETE profile или admin/users/{userId}','books, orders, orders/mine\nusers/{id}/orders\nadmin/books, admin/orders','books/{id}/reviews, reviews\nfavorites, users/{id}/favorites\nadmin/reviews, admin/books/{id}/reviews','leaderboard, statistics/mine\nusers/{id}/statistics\nstatistics/events/{eventId}\nadmin/statistics'][i],size=17)
    edge('gateway',n,'H'+str(i+1)+'  ·  /api/v1/',ports=((x+185-45)/1590,1,.5,0))
box('sync',40,610,770,322,'Синхронно  ·  HTTP / JSON  ·  служебный ключ\n\nI1  Store → Identity\nI2  Community → Identity\nI3  Statistics → Identity\nПроверка активности, приватности и поиск имён\n\nI4  Community → Store  ·  проверка книг\nI5  Store → Community  ·  оценки и счётчики\nВнутренние методы I4 и I5 читают только свою БД.',green)
box('async',850,610,790,322,'Асинхронно  ·  через RabbitMQ\n\nE1  Identity → Statistics  ·  UserRegistered\nE2  Store → Statistics  ·  OrderCreated\nE3  Community → Statistics  ·  ReviewChanged\nE4  Store → Community  ·  BookDeleted\nE5  Identity → Statistics  ·  UserDeleted\n\nУ каждого получателя своя очередь. При сбое\nсобытие остаётся в outbox до подтверждения публикации.',gold)
box('note',40,955,1600,65,'Пути приведены группами. Для /books/{id}/reviews и /admin/books/{id}/reviews приоритет имеет Community.','none',18)
internal=ET.parse(old/'components-02.drawio').find('diagram')
internal.set('name','02 Internal HTTP')
for c in internal.findall('.//mxCell'):
    if c.get('id')=='note1':c.set('value','JWT проверяется локально. Активность учётной записи проверяется через Identity. Внутренние методы требуют служебного ключа.')
    if c.get('id')=='note3':c.set('value','После удаления профиль закрыт. Заказы с адресами остаются у Admin. Отзывы сохраняются с прежним автором.')
save('components-02',d,internal)
d=ET.parse(old/'components-03.drawio').find('diagram')
root=d.find('mxGraphModel/root')
root.find("mxCell[@id='subtitle']").set('value','Четыре сервиса передают диагностику через OTLP. InfluxDB хранит бизнес-статистику отдельно.')

d.find('mxGraphModel').set('pageHeight','1250')
box('gateway',50,1100,1500,100,'Nginx передаёт traceparent и tracestate. Приложения связывают запросы, обращения к InfluxDB и сообщения RabbitMQ.\nЖурнал прокси содержит статус и длительность без JWT, параметров запроса и тела. Доступ к Grafana отдельный.',green,18)
save('components-03',d)
dbs=ET.parse(old/'databases.drawio').findall('diagram')
def addfield(d,key,line):
    c=d.find(f".//mxCell[@id='{key}']")
    c.set('value',c.get('value')+'\n'+line)
    c[0].set('height',str(int(c[0].get('height'))+30))
addfield(dbs[0],'Users','DeletedAt : datetime2(3)  [NULL]')
root=dbs[0].find('mxGraphModel/root')
box('deletion',50,830,1120,180,'Логическое удаление  ·  Users.DeletedAt заполняется один раз.\nУчётная запись и профиль сохраняются, вход закрыт, профиль скрыт.\nИмя остаётся занятым. Заказы и отзывы не меняются.\nВ той же транзакции в OutboxMessages записывается UserDeleted.',green)
d=page('InfluxDB books_stats')
title('StatisticsService  /  InfluxDB OSS 2.x  /  bucket books_stats')
box('intro',40,92,1600,112,'Одна точка на событие. Ключ точки — измерение, тег event_id и исходное время события в UTC.\nДля всех измерений event_id — строка UUID, time — timestamp, actor_user_id — int64 при наличии.\nБессрочное хранение для итогов за весь период. Доступ только у StatisticsService.',green)
for i,(key,fields,rule) in enumerate([
('user_registered','user_id  ·  int64','Регистрация пользователя. Считать уникальные user_id\nза вычетом удалённых, независимо от порядка доставки.'),
('user_deleted','user_id  ·  int64','Исключить из профиля и рейтинга.\nПоздняя регистрация не восстанавливает аккаунт.'),
('order_created','order_id, user_id  ·  int64\ntotal_price, books_count  ·  int64','Один вклад на order_id. Выручка сохраняется,\nв том числе после удаления пользователя.'),
('review_changed','comment_id, user_id, book_id  ·  int64\nrating, version  ·  int64     is_deleted  ·  bool','Взять максимальную version для каждого comment_id.\nТолько затем исключить удалённые отзывы.')]):
    box(key,40+i%2*815,250+i//2*235,785,200,key+'\n\n'+fields+'\n\n'+rule,'#e7f1ff',19)
box('read',40,745,1600,212,'Запись через HTTP /api/v2/write  ·  чтение через Flux /api/v2/query\n\nПовтор события использует тот же ключ точки и те же поля. Подтверждение RabbitMQ после успешной записи.\nСтатус ищется по event_id и проверяется по actor_user_id. Отдельной таблицы ProcessedMessages здесь нет.\nЗапросы берут всю историю. Подсчёт и объединение выполняет StatisticsService на учебном объёме.\nИмена, адреса, пароли и текст отзывов в InfluxDB не передаются.',gold)
save('databases',*dbs[:3],d,dbs[4])
def revise(pages,cls,dto,link):
    identity,store,community,stats=pages
    def node(p,k):return next(n for n in p['nodes'] if n['name']==k)
    for p in [identity,stats]:
        dto(p,'UserDeleted','UserId: int; DeletedAt: DateTime')
    node(identity,'User')['attrs'].append('+ DeletedAt: DateTime?')
    node(identity,'AdminUsersController')['methods'].append('+ Delete(userId: int): Task<IActionResult>')
    directory=node(identity,'UserDirectoryService')
    directory['attrs'].append('- outbox: OutboxWriter')
    directory['methods'].append('+ DeleteAsync(admin: Caller, userId: int): Task')
    link(identity,'UserDirectoryService','UserDeleted')
    node(identity,'ProfileController')['methods'].append('+ DeleteMine(): Task<IActionResult>')
    node(identity,'ProfileService')['attrs'].append('- directory: UserDirectoryService')
    node(identity,'ProfileService')['methods'].append('+ DeleteMineAsync(caller: Caller): Task')
    directory['methods'][-1]='+ DeleteAsync(caller: Caller, userId: int): Task'
    stats['nodes']=[n for n in stats['nodes'] if n['name'] not in ['StatisticsDbContext','ProcessedMessage']]
    stats['links']=[e for e in stats['links'] if not set(e[:2]) & {'StatisticsDbContext','ProcessedMessage'}]
    cls(stats,'InfluxClient',3,'- http: HttpClient; - bucket: string','+ WriteAsync(point: EventPoint): Task; + QueryAsync(flux: string): Task<EventPoint[]>')
    cls(stats,'EventPoint',5,'+ Measurement: string; + EventId: Guid; + Time: DateTime; + ActorUserId: int?; + Fields: Dictionary<string, object>',kind='point')
    cls(stats,'DeletedUser',5,'+ UserId: int; + DeletedAt: DateTime',kind='point')
    for k in ['RegisteredUser','OrderFact','ReviewFact']:
        node(stats,k)['kind']='projection'
    node(stats,'ReviewFact')['methods']=['+ IsNewerThan(other: ReviewFact): bool']
    node(stats,'StatisticsEventHandler')['attrs']=['- facts: FactWriter']
    node(stats,'StatisticsEventHandler')['methods'].append('+ HandleAsync(event: EventEnvelope<UserDeleted>): Task')
    for k in ['StatisticsQueries','FactWriter']:
        node(stats,k)['attrs']=['- influx: InfluxClient']
    node(stats,'FactWriter')['methods']=['+ WriteAsync(event: EventEnvelope<'+e+'>): Task' for e in ['UserRegistered','UserDeleted','OrderCreated','ReviewChanged']]
    node(stats,'StatisticsQueries')['methods'][-1]='+ FindProcessedAsync(eventId: Guid): Task<EventPoint?>'
    node(stats,'StatisticsQueries')['methods'].append('- LatestReviews(points: EventPoint[]): ReviewFact[]')
    for k in ['RegisteredUser','OrderFact','ReviewFact','DeletedUser']:
        link(stats,'StatisticsQueries',k)
    link(stats,'FactWriter','EventPoint')
    link(stats,'FactWriter','DeletedUser')
    for p in pages:
        if p!=identity:link(p,'AccessGuards','IdentityHttpClient')
model=runpy.run_path(str(Path(__file__).with_name('build_microservices.py')),init_globals={'revision':revise})
for f in out.glob('*.drawio'):
    for sheet in ET.parse(f).findall('diagram'):
        cells=sheet.findall('.//mxCell')
        ids={c.get('id') for c in cells}
        assert len(ids)==len(cells)
        for c in cells:
            assert all(c.get(a) is None or c.get(a) in ids for a in ('parent','source','target'))
        print(f.name,sheet.get('name'),len(cells))
