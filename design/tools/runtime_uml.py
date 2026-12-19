"""Read the actual C# declarations via Roslyn and lay out the four editable UML sheets."""
import json
from pathlib import Path
import subprocess
import textwrap
import xml.etree.ElementTree as ET

TOOLS = Path(__file__).resolve().parent
OUT = TOOLS.parent / "diagrams/new draw io/microservices.drawio"
COLORS = {
    'dto': ('#e7f1ff','#3975ae'), 'entry': ('#fcebea','#b14b44'),
    'logic': ('#eaf5e8','#4d8138'), 'infra': ('#e2f5f3','#217b74'),
    'data': ('#fff0d9','#aa732b'), 'domain': ('#f0eafa','#795395')
}
# Each column is ordered top to bottom. Omit unused design DTOs and library internals.
SHEETS = {
'Identity': (
    'Регистрация и вход проходят через Accounts. Удаление заполняет DeletedAt и сохраняет событие в той же базе.',
    ['RegisterRequest LoginRequest AuthResponse RegistrationResponse UpdateProfileRequest ListQuery',
     'UsersController Api ApiError Failure',
     'Accounts Publisher<T> ServiceHost Telemetry',
     'IdentityDb BusinessDb OutboxMessage EventEnvelope<T>',
     'Account ProfileAccessResponse UserRegistered UserDeleted'],
    '''UsersController ListQuery
UsersController ProfileAccessResponse
UsersController Accounts
UsersController IdentityDb
UsersController RegisterRequest
UsersController LoginRequest
UsersController UpdateProfileRequest
Accounts IdentityDb
Accounts RegistrationResponse
Accounts AuthResponse
Accounts UserRegistered
Accounts UserDeleted
Account UpdateProfileRequest assoc
IdentityDb Account assoc'''),
'Store': (
    'Catalog загружает каталог и дополняет его оценками. Orders сохраняет покупку, позиции, остатки и событие одной транзакцией.',
    ['BookUpsertRequest BookResponse BookBaseResponse BookSocialSummary ListQuery',
     'StoreController CreateOrderRequest OrderLineRequest OrderResponse OrderLineResponse MutationReceipt',
     'Catalog Orders Publisher<T> Api ApiError',
     'Dependencies DirectoryUser ProfileAccessResponse StoreDb BusinessDb OutboxMessage ServiceHost',
     'Book OrderItem Order OrderCreated BookDeleted EventEnvelope<T> Telemetry'],
    '''StoreController ListQuery
StoreController MutationReceipt
StoreController Catalog
StoreController Orders
StoreController BookUpsertRequest
StoreController BookResponse
StoreController CreateOrderRequest
StoreController OrderResponse
BookResponse BookBaseResponse assoc
BookResponse BookSocialSummary assoc
CreateOrderRequest OrderLineRequest assoc
OrderResponse OrderLineResponse assoc
Catalog Dependencies
Catalog StoreDb
Catalog BookDeleted
Orders Catalog
Orders Dependencies
Orders StoreDb
Orders OrderCreated
Orders Telemetry
Dependencies DirectoryUser
Dependencies ProfileAccessResponse
StoreDb Book assoc
StoreDb OrderItem assoc
StoreDb Order assoc
Order OrderItem assoc
OrderItem Book assoc'''),
'Community': (
    'Community обрабатывает отзывы и избранное. Deletions получает удаление книги, очищает связи и сохраняет события ReviewChanged.',
    ['CreateReviewRequest VoteRequest ReviewResponse ReviewMutationResponse AdminReviewResponse FavoriteResponse BookLookupResponse BookSocialSummary',
     'SocialController ListQuery MutationReceipt DirectoryClient Person ProfileAccessResponse Receiver IHandler',
     'Community Deletions Publisher<T> Api ApiError',
     'SocialDb BusinessDb OutboxMessage EventEnvelope<T> ReviewChanged ServiceHost Telemetry',
     'Review Vote Report BookState Favorite Processed'],
    '''SocialController ListQuery
SocialController Community
SocialController CreateReviewRequest
SocialController VoteRequest
SocialController ReviewResponse
SocialController DirectoryClient
SocialController MutationReceipt
SocialController FavoriteResponse
ReviewMutationResponse ReviewResponse assoc
AdminReviewResponse ReviewResponse assoc
FavoriteResponse BookLookupResponse assoc
FavoriteResponse BookSocialSummary assoc
Community SocialDb
Community DirectoryClient
DirectoryClient Person
DirectoryClient ProfileAccessResponse
Deletions SocialDb
SocialDb ReviewChanged
SocialDb Review assoc
SocialDb BookState assoc
SocialDb Processed assoc
SocialDb Favorite assoc
Review Vote assoc
Review Report assoc
Receiver IHandler
Deletions IHandler impl
IHandler EventEnvelope<T>'''),
'Statistics': (
    'Receiver передаёт события классу Facts. Facts пишет точки и читает их через Flux. Totals рассчитывает показатели и рейтинг.',
    ['LeaderboardResponse LeaderboardRow UserRanks UserStatisticsResponse DashboardResponse EventStatusResponse ListQuery',
     'StatisticsController Api ApiError Receiver IHandler',
     'Totals DirectoryClient Person ProfileAccessResponse Facts',
     'Fact ServiceHost Telemetry EventEnvelope<T>',
     'OrderCreated ReviewChanged'],
    '''StatisticsController Facts
StatisticsController DirectoryClient
StatisticsController Totals
StatisticsController EventStatusResponse
StatisticsController ListQuery
Totals Fact assoc
Totals DirectoryClient
Totals UserStatisticsResponse
Totals LeaderboardResponse
Totals DashboardResponse
LeaderboardResponse LeaderboardRow assoc
LeaderboardResponse UserRanks assoc
DirectoryClient Person
DirectoryClient ProfileAccessResponse
Receiver IHandler
IHandler EventEnvelope<T>
Facts IHandler impl
Facts Fact
Facts OrderCreated
Facts ReviewChanged''')
}
SQL = """BusinessDb OutboxMessage assoc
BusinessDb EventEnvelope<T>
Publisher<T> BusinessDb
Publisher<T> OutboxMessage
Publisher<T> Telemetry
Api Publisher<T>"""
KINDS = {
    'entry':'UsersController SocialController StoreController StatisticsController Publisher<T> Receiver',
    'logic':'Accounts Community Catalog Orders Deletions Totals',
    'infra':'ServiceHost Telemetry Api Failure IHandler DirectoryClient Dependencies',
    'data':'IdentityDb StoreDb SocialDb BusinessDb Facts',
    'domain':'Account Book Order OrderItem Review Vote Report BookState Favorite Processed Fact OutboxMessage'
}
LAYER = {key:layer for layer,keys in KINDS.items() for key in keys.split()}
def model():
    data = subprocess.check_output(['pwsh','-NoProfile','-File',str(TOOLS/'read_classes.ps1')])
    return json.loads(data.decode('utf-8-sig'))

def vertex(root, key, label, x, y, w, h, style, parent='1'):
    cell=ET.SubElement(root,'mxCell',id=key,value=label,vertex='1',parent=parent,
        style='html=0;whiteSpace=wrap;fontColor=#20334b;'+style)
    ET.SubElement(cell,'mxGeometry',{'as':'geometry'},x=str(x),y=str(y),width=str(w),height=str(h))

def lines(rows,limit):
    return '\n'.join(part for row in rows for part in textwrap.wrap(row,limit,subsequent_indent='    ',break_long_words=False))

def build(data):
    doc=ET.Element('mxfile',host='app.diagrams.net',type='device')
    for num,(app,(description,columns,relations)) in enumerate(SHEETS.items(),1):
        pool={n['name']:n for n in data if n['area'] in (app,'Business','Shared')}
        names=[key for col in columns for key in col.split()]
        assert len(set(names))==len(names)
        for obj in pool.values():
            if obj['area']==app and obj['file']!='Contracts.cs':
                assert obj['name'] in names,obj['name']
        if app!='Statistics':
            db={'Identity':'IdentityDb','Store':'StoreDb','Community':'SocialDb'}[app]
            relations+='\n'+SQL+'\n'+db+' BusinessDb extends'
        relations+='\nApi ApiError\nServiceHost Telemetry'
        if app=='Identity': relations+='\nApi Failure\nAccounts Failure'
        if app in ('Community','Statistics'):
            relations+='\nApi DirectoryClient\nReceiver Telemetry'
        edges=[line.split() for line in relations.splitlines()]
        assert len(set(tuple(e[:2]) for e in edges))==len(edges)
        connected={names[0]}
        for _ in names:
            for a,b,*rest in edges:
                if {a,b} & connected: connected.update([a,b])
        assert connected==set(names),set(names)-connected
        sheet=ET.SubElement(doc,'diagram',name=f'{num:02} {app}Service',id='classes-'+app)
        graph=ET.SubElement(sheet,'mxGraphModel',grid='1',gridSize='10',page='1',pageScale='1')
        root=ET.SubElement(graph,'root')
        ET.SubElement(root,'mxCell',id='0')
        ET.SubElement(root,'mxCell',id='1',parent='0')
        pos={}
        widths=[440,650,680,550,450]
        x=45
        for col,group in enumerate(columns):
            y=205
            w=widths[col]
            for key in group.split():
                item=pool[key]
                attrs=item['attrs']
                methods=item['methods']
                if app=='Statistics' and key=='Api':
                    methods=[r for r in methods if 'Configure<T>' not in r]
                if 'abstract' in item['modifiers']:
                    methods=[r.replace('+ BusinessDb(', '# BusinessDb(') for r in methods]
                limit=(w-32)//10
                body=[lines(rows,limit) for rows in (attrs,methods)]
                sizes=[18+21*len(txt.splitlines()) for txt in body]
                h=54+sum(sizes)
                assert all(len(line)*9.65 < w-20 for txt in body for line in txt.splitlines()),key
                pos[key]=(col,x,y,w,h)
                fill,stroke=COLORS[LAYER.get(key,'dto')]
                kind=('static ' if 'static' in item['modifiers'] else 'abstract ' if 'abstract' in item['modifiers'] else '')+item['kind']
                if item['bases'] and item['bases'][0] not in names:
                    kind+='  ·  '+item['bases'][0]
                vertex(root,key,'',x,y,w,h,'group;container=1;collapsible=0;fillColor=none;strokeColor=none;')
                style=f'strokeColor={stroke};align=left;spacingLeft=10;movable=0;resizable=0;'
                vertex(root,key+'.header',f'«{kind}»\n{key}',0,0,w,54,style+f'fillColor={fill};fontSize=17;fontStyle=1;',key)
                for i,txt in enumerate(body):
                    vertex(root,key+('.methods' if i else '.attrs'),txt,0,54+sum(sizes[:i]),w,sizes[i],
                           style+'fillColor=#ffffff;fontFamily=Consolas;fontSize=16;verticalAlign=top;spacingTop=6;',key)
                y+=h+48
            x+=w+145
        width=x-55
        bottom=max(y+h for _,_,y,_,h in pos.values())
        text='text;align=left;fillColor=none;strokeColor=none;'
        vertex(root,'title',f'{num:02}   {app}Service   /   UML-классы   /   C# и ASP.NET Core',45,15,width-90,45,text+'fontSize=30;fontStyle=1;')
        vertex(root,'purpose',description,45,65,width-90,35,text+'fontSize=20;')
        for i,(layer,label) in enumerate(zip(COLORS,['Контракты','Контроллеры и фоновые задачи','Бизнес-логика','Инфраструктура','Доступ к данным','Модели данных'])):
            fill,stroke=COLORS[layer]
            vertex(root,layer,label,45+i*448,115,425,42,f'rounded=1;fillColor={fill};strokeColor={stroke};fontSize=17;fontStyle=1;')
        # Separate vertical lanes and distinct connection ports keep connectors out of the class bodies.
        used={}
        trunks={}
        tracks=[]
        def port(k,side):
            v=used.get((k,side),0)
            used[k,side]=v+1
            return 10+9*v
        for index,e in enumerate(edges):
            a,b=e[:2]
            kind=e[2] if len(e)>2 else 'uses'
            if kind in ('extends','impl'): assert b in pool[a]['bases']
            else: assert b.split('<')[0] in pool[a]['identifiers'],(a,b)
            c,x,y,w,h=pos[a]
            d,u,v,r,s=pos[b]
            right=d>=c
            ex,ix=int(right),int(d<=c)
            sy=port(a,ex)
            ty=port(b,ix)
            assert sy<h and ty<s
            def lane(idx):
                n=trunks.get(idx,0)
                trunks[idx]=n+1
                assert n<19,(app,idx,n)
                return 12+7*n
            start=x+w*ex
            end=u+r*ix
            sx=start+lane(c if right else c-1)*(1 if right else -1)
            pts=[(sx,y+sy)]
            if abs(d-c)>1:
                tx=end+lane(d-1 if right else d)*(-1 if right else 1)
                intermediate=[p for p in pos.values() if min(c,d)<p[0]<max(c,d)]
                possible=[z for z in range(175,bottom+350,7) if all(not (p[2]-10<z<p[2]+p[4]+10) for p in intermediate) and z not in tracks]
                mid=min(possible,key=lambda z:abs(y+sy-z)+abs(v+ty-z))
                tracks.append(mid)
                pts.extend([(sx,mid),(tx,mid)])
                sx=tx
            pts.append((sx,v+ty))
            arrow={'uses':'open','impl':'block','extends':'block','assoc':'none'}[kind]
            style=(f'edgeStyle=none;rounded=0;exitX={ex};entryX={ix};exitY={sy/h};entryY={ty/s};'
                   f'exitPerimeter=0;entryPerimeter=0;dashed={int(kind in ("uses","impl"))};endArrow={arrow};'
                   f'endFill=0;endSize=13;strokeWidth=1.5;strokeColor={COLORS[LAYER.get(a,"dto")][1]};')
            edge=ET.SubElement(root,'mxCell',id='edge'+str(index),source=a,target=b,parent='1',edge='1',style=style)
            geom=ET.SubElement(edge,'mxGeometry',{'as':'geometry'},relative='1')
            arr=ET.SubElement(geom,'Array',{'as':'points'})
            for px,py in pts: ET.SubElement(arr,'mxPoint',x=str(px),y=str(py))
            path=[(start,y+sy),*pts,(end,v+ty)]
            for (p,q),(j,k) in zip(path,path[1:]):
                assert all(not (min(p,j)<l+cw and max(p,j)>l and min(q,k)<t+ch and max(q,k)>t) for _,l,t,cw,ch in pos.values()),(a,b,p,q,j,k)
        footer=max([bottom]+tracks)+32
        vertex(root,'legend','+ public     − private     # protected     ~ internal       Сплошная линия — ассоциация. Пунктир со стрелкой — зависимость. Пустой треугольник — наследование, с пунктиром — реализация интерфейса.',45,footer,width-90,44,text+'fontSize=18;')
        graph.set('pageWidth',str(width))
        graph.set('pageHeight',str(footer+100))
        print(app,len(names),'types',len(edges),'links')
    ET.indent(doc)
    return ET.tostring(doc,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    import sys
    xml=build(model())
    if '--check' in sys.argv:
        if OUT.read_bytes().replace(b'\r\n',b'\n')!=xml: raise SystemExit('UML out of date')
    else:
        OUT.write_bytes(xml)
