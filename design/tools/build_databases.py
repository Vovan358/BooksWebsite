"""Single source for proposed SQL Server tables, dictionary and editable ER views.
Generates files only; never connects to or changes a database.
"""
from pathlib import Path
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

OUT=Path(__file__).resolve().parent.parent/'diagrams'
PNG=OUT/'png'
DRAW=OUT/'draw io'
PNG.mkdir(exist_ok=True)
DRAW.mkdir(exist_ok=True)
model_only=globals().get('model_only',False)
DBS={}
def table(db,name,cols,checks=(),unique=(),indexes=(),technical=False):
    rows=[]
    for line in cols.strip().splitlines():
        n,t,flags=line.strip().split('|')
        rows.append(dict(name=n,type=t,flags=flags))
    DBS.setdefault(db,[]).append(dict(name=name,cols=rows,checks=checks,unique=unique,indexes=indexes,technical=technical))

def outbox(db):
    table(db,'OutboxMessages','''
EventId|uniqueidentifier|PK
EventType|varchar(64)|
SchemaVersion|int|
EntityId|int|
ActorUserId|int|NULL EXT
OccurredAt|datetime2(3)|
PayloadJson|nvarchar(max)|
TraceParent|varchar(55)|NULL
TraceState|varchar(512)|NULL
PublishedAt|datetime2(3)|NULL
Attempts|int|
NextAttemptAt|datetime2(3)|
LastErrorCode|varchar(64)|NULL
''',checks=['SchemaVersion > 0','Attempts >= 0','ISJSON(PayloadJson) = 1'],indexes=[('NextAttemptAt, OccurredAt','PublishedAt IS NULL')],technical=True)

def inbox(db):
    table(db,'ProcessedMessages','''
EventId|uniqueidentifier|PK
EventType|varchar(64)|
ActorUserId|int|NULL EXT
ProcessedAt|datetime2(3)|
''',technical=True)

table('IdentityDb','Users','''
Id|int|PK IDENTITY
Username|nvarchar(64)|
NormalizedUsername|nvarchar(64)|UK
PasswordHash|nvarchar(512)|
Role|varchar(5)|
CreatedAt|datetime2(3)|
''',checks=["Role IN ('User', 'Admin')","LEN(LTRIM(RTRIM(Username))) > 0","LEN(NormalizedUsername) > 0"])
table('IdentityDb','UserProfiles','''
UserId|int|PK FK
AvatarUrl|nvarchar(max)|
Description|nvarchar(60)|
Email|nvarchar(254)|
Country|nvarchar(100)|
City|nvarchar(100)|
Street|nvarchar(200)|
House|nvarchar(32)|
Apartment|nvarchar(32)|
PickupPoint|nvarchar(300)|
ShowFavorites|bit|
ShowOrderHistory|bit|
ShowStats|bit|
''')
outbox('IdentityDb')

table('StoreDb','Books','''
Id|int|PK IDENTITY
Title|nvarchar(300)|
Author|nvarchar(200)|
Price|bigint|
Stock|int|
Description|nvarchar(1000)|
ImageUrl|nvarchar(max)|
CreatedAt|datetime2(3)|
IsHidden|bit|
DeletedAt|datetime2(3)|NULL
RowVersion|rowversion|
''',checks=['Price >= 0','Stock >= 0','LEN(LTRIM(RTRIM(Title))) > 0','LEN(LTRIM(RTRIM(Author))) > 0'])
table('StoreDb','Orders','''
Id|int|PK IDENTITY
UserId|int|EXT
Date|datetime2(3)|
TotalPrice|bigint|
DeliveryAddress|nvarchar(1000)|
IdempotencyKey|uniqueidentifier|
RequestHash|binary(32)|
StatisticsEventId|uniqueidentifier|
''',checks=['TotalPrice >= 0','LEN(LTRIM(RTRIM(DeliveryAddress))) > 0'],unique=[('UserId','IdempotencyKey')],indexes=[('UserId, Date DESC',None)])
table('StoreDb','OrderItems','''
Id|int|PK IDENTITY
OrderId|int|FK
BookId|int|FK
Quantity|int|
PriceAtMoment|bigint|
''',checks=['Quantity > 0','PriceAtMoment >= 0'],unique=[('OrderId','BookId')],indexes=[('BookId',None)])
outbox('StoreDb')

table('CommunityDb','BookStates','''
BookId|int|PK EXT
IsDeleted|bit|
''',technical=True)
table('CommunityDb','Comments','''
Id|int|PK IDENTITY
BookId|int|FK EXT
UserId|int|EXT
Author|nvarchar(64)|
Text|nvarchar(1000)|
Rating|tinyint|
CreatedAt|datetime2(3)|
Version|bigint|
''',checks=['Rating BETWEEN 0 AND 10','Version > 0'],unique=[('BookId','UserId')],indexes=[('UserId',None)])
table('CommunityDb','CommentVotes','''
Id|int|PK IDENTITY
CommentId|int|FK
UserId|int|EXT
Value|smallint|
CreatedAt|datetime2(3)|
''',checks=['Value IN (-1, 1)'],unique=[('CommentId','UserId')])
table('CommunityDb','CommentReports','''
Id|int|PK IDENTITY
CommentId|int|FK
UserId|int|EXT
Status|varchar(16)|
CreatedAt|datetime2(3)|
''',checks=["Status = 'Open'"],unique=[('CommentId','UserId')])
table('CommunityDb','FavoriteBooks','''
Id|int|PK IDENTITY
BookId|int|FK EXT
UserId|int|EXT
CreatedAt|datetime2(3)|
''',unique=[('UserId','BookId')],indexes=[('BookId',None)])
outbox('CommunityDb'); inbox('CommunityDb')

table('StatisticsDb','RegisteredUsers','''
UserId|int|PK EXT
RegisteredAt|datetime2(3)|
''')
table('StatisticsDb','OrderFacts','''
OrderId|int|PK EXT
UserId|int|EXT
OrderedAt|datetime2(3)|
TotalPrice|bigint|
BooksCount|int|
''',checks=['TotalPrice >= 0','BooksCount > 0'],indexes=[('UserId',None)])
table('StatisticsDb','ReviewFacts','''
CommentId|int|PK EXT
UserId|int|EXT
BookId|int|EXT
Rating|tinyint|
Version|bigint|
IsDeleted|bit|
OccurredAt|datetime2(3)|
''',checks=['Rating BETWEEN 0 AND 10','Version > 0'],indexes=[('UserId','IsDeleted = 0')])
inbox('StatisticsDb')

# (database, parent table, parent key, child table, child key, child cardinality, delete rule)
RELS=[
('IdentityDb','Users','Id','UserProfiles','UserId','0..1','CASCADE'),
('StoreDb','Orders','Id','OrderItems','OrderId','0..*','NO ACTION'),
('StoreDb','Books','Id','OrderItems','BookId','0..*','NO ACTION'),
('CommunityDb','BookStates','BookId','Comments','BookId','0..*','NO ACTION'),
('CommunityDb','BookStates','BookId','FavoriteBooks','BookId','0..*','NO ACTION'),
('CommunityDb','Comments','Id','CommentVotes','CommentId','0..*','CASCADE'),
('CommunityDb','Comments','Id','CommentReports','CommentId','0..*','CASCADE')]

sql=['-- DESIGN ONLY. Not a migration; never applied by the generator.',
     '-- Run only in separately provisioned EMPTY design databases, if explicitly needed.',
     '-- All timestamps UTC; all amounts whole RUB; application supplies values.',
     '-- No CREATE DATABASE, DROP, cross-database FK or data changes.']
md=['# Словарь физических таблиц','',
    'Сгенерировано из `tools/build_databases.py`. SQL Server. PK — первичный ключ; FK — локальный внешний ключ; UK — уникальность; EXT — идентификатор другой системы без межбазового FK. NULL указан явно, прочие поля обязательны. IDENTITY — автоинкремент. Значения, включая UTC-время и начальные флаги, задаёт приложение; неявных DEFAULT нет.','']
for db,tables in DBS.items():
    sql += [f'\nUSE [{db}];','GO']
    md += [f'## {db}','']
    for t in tables:
        defs=[]; cols=t['cols']; name=t['name']
        md += [f'### {name}'+(' — техническая таблица' if t['technical'] else ''),'','| Поле | Тип SQL Server | Назначение ключа / NULL |','|---|---|---|']
        for c in cols:
            f=c['flags']; typ=c['type']
            definition=f"[{c['name']}] {typ}"+(' IDENTITY(1,1)' if 'IDENTITY' in f else '')+(' NULL' if 'NULL' in f else ' NOT NULL')
            defs.append(definition)
            md.append(f"| {c['name']} | {typ} | {f or '—'} |")
        pk=[c['name'] for c in cols if 'PK' in c['flags']]
        defs.append(f'CONSTRAINT [PK_{name}] PRIMARY KEY ('+', '.join(f'[{x}]' for x in pk)+')')
        uniques=list(t['unique'])+[(c['name'],) for c in cols if 'UK' in c['flags']]
        for u in uniques:
            defs.append(f'CONSTRAINT [UQ_{name}_{"_".join(u)}] UNIQUE ('+', '.join(f'[{x}]' for x in u)+')')
        for i,ch in enumerate(t['checks']): defs.append(f'CONSTRAINT [CK_{name}_{i+1}] CHECK ({ch})')
        sql += [f'CREATE TABLE [dbo].[{name}] (\n    '+',\n    '.join(defs)+'\n);','GO']
        for i,(keys,where) in enumerate(t['indexes']):
            sql += [f'CREATE INDEX [IX_{name}_{i+1}] ON [dbo].[{name}] ({keys})'+(f' WHERE {where}' if where else '')+';','GO']
        md+=['']
        for u in uniques: md += [f'- UNIQUE: {", ".join(u)}.']
        for ch in t['checks']: md += [f'- CHECK: `{ch}`.']
        for keys,where in t['indexes']: md += [f'- INDEX: {keys}'+(f'; WHERE {where}' if where else '')+'.']
        md+=['']
    for rdb,pa,pk,ch,fk,card,rule in RELS:
        if rdb==db:
            sql += [f'ALTER TABLE [dbo].[{ch}] ADD CONSTRAINT [FK_{ch}_{fk}] FOREIGN KEY ([{fk}]) REFERENCES [dbo].[{pa}] ([{pk}]) ON DELETE {rule};','GO']
            md += [f'- Связь: {pa}.{pk} (1) → {ch}.{fk} ({card}), ON DELETE {rule}.']
    md+=['']

if not model_only: (OUT.parent/'database-design.sql').write_text('\n'.join(sql)+'\n',encoding='utf-8')
if not model_only: (OUT.parent/'07-data-dictionary.md').write_text('\n'.join(md)+'\n',encoding='utf-8')

# Physical tables arranged in columns, connected through reserved gutters.
layouts={
'IdentityDb':{'Users':(50,150),'UserProfiles':(650,150),'OutboxMessages':(1250,150)},
'StoreDb':{'Books':(50,150),'OrderItems':(650,150),'Orders':(1250,150),'OutboxMessages':(650,690)},
'CommunityDb':{'BookStates':(50,150),'Comments':(650,150),'CommentVotes':(1250,150),'FavoriteBooks':(50,530),'OutboxMessages':(650,620),'CommentReports':(1250,540),'ProcessedMessages':(1250,950)},
'StatisticsDb':{'RegisteredUsers':(50,150),'OrderFacts':(650,150),'ReviewFacts':(1250,150),'ProcessedMessages':(650,650)}}
W,H,BW=1840,1350,520
mx=ET.Element('mxfile',host='app.diagrams.net',type='device')
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',19)
small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',17)
bold=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',25)
for db,tables in DBS.items():
    im=Image.new('RGB',(W,H),'white'); dr=ImageDraw.Draw(im)
    d=ET.SubElement(mx,'diagram',name=db,id=db)
    model=ET.SubElement(d,'mxGraphModel',page='1',pageWidth=str(W),pageHeight=str(H),grid='1',gridSize='10')
    rt=ET.SubElement(model,'root');ET.SubElement(rt,'mxCell',id='0');ET.SubElement(rt,'mxCell',id='1',parent='0')
    def cell(id,txt,x,y,w,h,style):
        c=ET.SubElement(rt,'mxCell',id=id,value=txt,style=style,vertex='1',parent='1')
        ET.SubElement(c,'mxGeometry',x=str(x),y=str(y),width=str(w),height=str(h),attrib={'as':'geometry'})
    title=f'BooksWebsite · {db} · SQL Server'
    dr.text((50,30),title,font=bold,fill='#18314b')
    legend='PK — ключ; FK — связь внутри БД; EXT — внешняя ссылка без FK; NULL — необязательное поле'
    dr.text((50,78),legend,font=font,fill='#405574')
    cell('title',title,50,25,1700,40,'text;align=left;fontSize=25;fontStyle=1;')
    cell('legend',legend,50,73,1700,35,'text;align=left;fontSize=19;')
    bounds={}
    for t in tables:
        name=t['name'];x,y=layouts[db][name]
        extras=['UQ: '+', '.join(u) for u in t['unique']]
        lines=[f"{c['name']} : {c['type']}"+(f"  [{c['flags']}]" if c['flags'] else '') for c in t['cols']]
        for line in lines: assert dr.textlength(line,font=small)<BW-24,(db,name,line)
        hh=46+(len(lines)+len(extras))*27+12
        bounds[name]=(x,y,hh)
        color='#fff4dc' if t['technical'] else '#eaf2ff'
        dr.rectangle((x,y,x+BW,y+hh),fill='#fafcff',outline='#52677e',width=2)
        dr.rectangle((x,y,x+BW,y+42),fill=color,outline='#52677e',width=2)
        dr.text((x+12,y+8),name,font=bold,fill='#18314b')
        for i,line in enumerate(lines+extras): dr.text((x+12,y+48+i*27),line,font=small,fill='#18314b')
        cell(name,name+'\n'+'\n'.join(lines+extras),x,y,BW,hh,f'whiteSpace=wrap;html=0;align=left;verticalAlign=top;spacing=12;fontSize=17;fillColor={color};strokeColor=#52677e;')
    n=0
    for rdb,pa,pk,ch,fk,card,rule in RELS:
        if rdb!=db:continue
        ax,ay,ah=bounds[pa];bx,by,bh=bounds[ch]
        if ax==bx:
            sx,sy=ax+BW/2,ay+ah;tx,ty=bx+BW/2,by;pts=[(sx,sy),(tx,ty)]
            lx,ly=sx+10,(sy+ty)/2
            ex,ey,ix,iy=.5,1,.5,0
        else:
            right=bx>ax
            sx,sy=ax+(BW if right else 0),ay+ah/2
            tx,ty=bx+(0 if right else BW),by+bh/2
            mid=(sx+tx)/2
            pts=[(sx,sy),(mid,sy),(mid,ty),(tx,ty)]
            lx,ly=mid-35,min(sy,ty)-25
            ex,ey,ix,iy=(1 if right else 0),.5,(0 if right else 1),.5
        dr.line(pts,fill='#405574',width=2)
        # Explicit cardinality labels on both ends, no ambiguous arrows.
        dr.text((sx+5 if ex==1 else sx-20,sy-22),'1',font=small,fill='#18314b')
        dr.text((tx-55 if ix==0 else tx+5,ty-22),card,font=small,fill='#18314b')
        c=ET.SubElement(rt,'mxCell',id=f'rel{n}',edge='1',parent='1',source=pa,target=ch,value=f'1 : {card}',style=f'endArrow=none;startArrow=none;edgeStyle=none;exitX={ex};exitY={ey};entryX={ix};entryY={iy};exitPerimeter=0;entryPerimeter=0;fontSize=16;labelBackgroundColor=#ffffff;')
        g=ET.SubElement(c,'mxGeometry',relative='1',attrib={'as':'geometry'});arr=ET.SubElement(g,'Array',attrib={'as':'points'})
        for x,y in pts[1:-1]:ET.SubElement(arr,'mxPoint',x=str(x),y=str(y))
        n+=1
    notes=['Все поля NOT NULL, кроме помеченных NULL. Время UTC; суммы — целые рубли. Жёлтые таблицы — технические.',
           'CHECK, индексы и правила транзакций: 06-database-design.md и 07-data-dictionary.md. EXT не является межбазовым FK.']
    if db=='IdentityDb':notes+=['Физически Users → Profile: 1 : 0..1. Регистрация создаёт пользователя и профиль вместе (бизнес-правило 1 : 1).']
    if db=='StoreDb':notes+=['Физически Order → Items: 1 : 0..*. Успешный заказ содержит хотя бы одну позицию — правило транзакции.']
    if db=='StatisticsDb':notes+=['Факты приходят независимо и не связаны FK с RegisteredUsers: порядок событий разных сервисов не гарантирован.']
    for i,line in enumerate(notes):
        dr.text((50,1230+i*33),line,font=small,fill='#405574')
        cell(f'note{i}',line,50,1228+i*33,1740,30,'text;align=left;fontSize=17;')
    if not model_only: im.save(PNG/f'databases-{db}.png')
# Redis is a cache, with a key/value model rather than SQL tables.
redis_page=ET.SubElement(mx,'diagram',id='Redis',name='Redis cache')
redis_model=ET.SubElement(redis_page,'mxGraphModel',page='1',pageWidth='1600',pageHeight='1000',grid='1')
rr=ET.SubElement(redis_model,'root');ET.SubElement(rr,'mxCell',id='0');ET.SubElement(rr,'mxCell',id='1',parent='0')
rim=Image.new('RGB',(1600,1000),'white');rd=ImageDraw.Draw(rim)
rf=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',22)
rh=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',28)
def rbox(id,title,lines,x,y,w,h,fill):
    rd.rectangle((x,y,x+w,y+h),fill=fill,outline='#405574',width=2)
    rd.text((x+20,y+16),title,font=rh,fill='#172b44')
    for i,line in enumerate(lines):rd.text((x+20,y+65+i*32),line,font=rf,fill='#172b44')
    c=ET.SubElement(rr,'mxCell',id=id,vertex='1',parent='1',value=title+'\n\n'+'\n'.join(lines),style=f'whiteSpace=wrap;align=left;verticalAlign=top;spacing=20;fontSize=22;fillColor={fill};strokeColor=#405574;')
    ET.SubElement(c,'mxGeometry',x=str(x),y=str(y),width=str(w),height=str(h),attrib={'as':'geometry'})
rbox('title','Redis · кэш каталога StoreService',['Проектная структура ключа и значения · не отдельная бизнес-БД'],40,25,1520,115,'#ffffff')
rbox('key','Ключ и жизненный цикл',[
    'Ключ: store:catalog:base:v1',
    'Тип Redis: String; содержимое: JSON-массив',
    'Владелец: только StoreService',
    'TTL: 30 секунд',
    'Наполнение: чтение основных данных из StoreDb',
    'Сброс: после изменения каталога или заказа',
    'Нет ключа / сбой Redis: чтение из StoreDb',
    'Цены и остатки покупки проверяются в SQL'],40,190,710,400,'#fff0d9')
rbox('value','Один элемент JSON · BookBaseResponse',[
    'Id: integer · Title: string · Author: string',
    'Price: integer (целые рубли) · Stock: integer',
    'Description: string · ImageUrl: string',
    'CreatedAt: string (дата и время UTC)',
    'IsHidden: boolean · IsDeleted: boolean',
    'RowVersion: string (Base64 для byte[])',
    'Значение ключа: [элемент, элемент, ...]',
    'PK, FK и SQL-таблиц в этом кэше нет'],850,190,710,400,'#e7f1ff')
rd.line([(750,370),(850,370)],fill='#405574',width=3);rd.line([(835,360),(850,370),(835,380)],fill='#405574',width=3)
rc=ET.SubElement(rr,'mxCell',id='value-link',edge='1',parent='1',source='key',target='value',style='endArrow=open;endFill=0;exitX=1;exitY=0.45;entryX=0;entryY=0.45;')
ET.SubElement(rc,'mxGeometry',relative='1',attrib={'as':'geometry'})
rbox('limits','Границы кэширования',[
    'Сохраняются основные данные доступных книг; оценки и отзывы приходят отдельно из Community.',
    'Заказы, адреса доставки, пароли и токены в этот ключ не записываются.',
    'SoldCount и социальные показатели не входят в BookBaseResponse и не хранятся в этом ключе.',
    'При гонке обновления карточка может кратко устареть; покупка всегда проверяет текущие данные SQL.',
    'Redis уже есть в исходном проекте. Дополнительное решение на оценку 5 — полная наблюдаемость.'],40,650,1520,265,'#f1f5f9')
if not model_only: rim.save(PNG/'databases-Redis.png')
if not model_only: ET.indent(mx); ET.ElementTree(mx).write(DRAW/'databases.drawio',encoding='utf-8',xml_declaration=True)

# Structural consistency: every local FK exists, uses the same type and is drawn.
for db,tables in DBS.items():
    byname={t['name']:t for t in tables}
    for t in tables:
        assert any('PK' in c['flags'] for c in t['cols'])
        for c in t['cols']:
            if 'FK' in c['flags']:
                rs=[r for r in RELS if r[0]==db and r[3]==t['name'] and r[4]==c['name']]
                assert len(rs)==1
                parent=next(pc for pc in byname[rs[0][1]]['cols'] if pc['name']==rs[0][2])
                assert parent['type']==c['type']
    # Shapes do not overlap and remain inside the page.
    boxes=[]
    for t in tables:
        x,y=layouts[db][t['name']];h=46+(len(t['cols'])+len(t['unique']))*27+12
        assert x+BW<W and y+h<1230
        for xx,yy,ww,hh in boxes:assert x+BW<=xx or xx+ww<=x or y+h<=yy or yy+hh<=y
        boxes.append((x,y,BW,h))
if not model_only: ET.parse(DRAW/'databases.drawio')
print(f'Validated {len(DBS)} databases, {sum(map(len,DBS.values()))} tables, {len(RELS)} local relationships. SQL not executed.')
