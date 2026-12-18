"""Rebuild editable diagrams.net XML and matching readable PNG previews."""
from pathlib import Path
import xml.etree.ElementTree as E
from html import escape
from PIL import Image, ImageDraw, ImageFont
import math

OUT = Path(__file__).resolve().parent.parent/'diagrams'
PNG = OUT / 'png'
DRAW = OUT / 'draw io'
PNG.mkdir(exist_ok=True)
DRAW.mkdir(exist_ok=True)
W, H = 1600, 1100
FONT = 'C:/Windows/Fonts/arial.ttf'
pages = []

def page(name, title, subtitle):
    p = dict(name=name, title=title, subtitle=subtitle, boxes=[], edges=[], notes=[])
    pages.append(p)
    return p

def box(p, id, x, y, w, h, lines, color='#eaf2ff', kind='component'):
    p['boxes'].append(dict(id=id,x=x,y=y,w=w,h=h,lines=lines,color=color,kind=kind))

def edge(p, src, dst, points, label, lx, ly, color='#405574', dashed=False):
    p['edges'].append(dict(src=src,dst=dst,points=points,label=label,lx=lx,ly=ly,color=color,dashed=dashed))

def note(p,x,y,text): p['notes'].append((x,y,text))

p=page('01-System','BooksWebsite · Компоненты системы','Проектная архитектура · 4 приложения C# / ASP.NET Core · 28.10.2026')
box(p,'browser',530,100,540,90,['Браузер · React','Пользователь / Admin'], '#f1f5f9','client')
names=['IdentityService','StoreService','CommunityService','StatisticsService']
subs=['Аккаунты и приватность','Каталог, остатки, заказы','Отзывы и избранное','Рейтинги и сводка']
xs=[50,440,830,1220]
for i,(n,s,x) in enumerate(zip(names,subs,xs)):
    box(p,n,x,300,280,100,[n,s])
    db=n.replace('Service','Db')
    box(p,db,x,490,280,90,[db,'SQL Server'], '#fff4dc','database')
    bx=590+i*140
    edge(p,'browser',n,[(bx,190),(bx,225+i*15),(x+140,225+i*15),(x+140,300)],f'H{i+1} HTTPS / JSON',x+140,280)
    edge(p,n,db,[(x+140,400),(x+140,490)],'SQL / TCP',x+140,450)
box(p,'rabbit',600,790,450,100,['RabbitMQ · E1–E4','Передача событий'], '#fff1e5')
box(p,'redis',50,790,280,100,['Redis','Кэш основных данных книг'], '#fcecee','database')
edge(p,'StoreService','redis',[(440,375),(415,375),(415,735),(190,735),(190,790)],'RESP / TCP',300,720)
for i in range(3):
    x=xs[i]+305
    labels=['E1 publish · AMQP','E2, E4 publish · AMQP','E3 publish · AMQP']
    edge(p,names[i],'rabbit',[(xs[i]+280,350),(x,350),(x,650+i*40),(660+i*130,650+i*40),(660+i*130,790)],labels[i],(510 if i==0 else 855 if i==1 else 1020),635+i*40,'#b06516')
edge(p,'rabbit','StatisticsService',[(1050,840),(1540,840),(1540,350),(1500,350)],'E1–E3 consume · AMQP',1330,825,'#b06516')
edge(p,'rabbit','CommunityService',[(1050,870),(1180,870),(1180,375),(1110,375)],'E4 consume · AMQP',1310,910,'#b06516')
note(p,50,980,'Каждая БД доступна только своему сервису. Один экземпляр SQL Server, четыре логические БД.')
note(p,50,1015,'Синхронные связи сервисов — лист 02. Наблюдаемость всех четырёх приложений — лист 03.')
note(p,50,1050,'Стрелки: запрос к поставщику; для AMQP — направление сообщения. SQL, Redis и брокер не входят в число 4.')

p=page('02-Interfaces','BooksWebsite · Синхронные интерфейсы','Зависимость направлена от потребителя к поставщику · HTTP / JSON в изолированной сети стенда')
box(p,'IdentityService',590,125,420,120,['IdentityService','ProfileAccess / UserDirectory'])
box(p,'StoreService',90,410,420,120,['StoreService','BookLookup / Public Store API'])
box(p,'CommunityService',1090,410,420,120,['CommunityService','BookSocialSummary / Public Community API'])
box(p,'StatisticsService',590,730,420,120,['StatisticsService','Public Statistics API'])
edge(p,'StoreService','IdentityService',[(300,410),(300,185),(590,185)],'I1 · приватность / пользователи',310,285,dashed=True)
edge(p,'CommunityService','IdentityService',[(1300,410),(1300,185),(1010,185)],'I2 · приватность / пользователи',1290,285,dashed=True)
edge(p,'StatisticsService','IdentityService',[(800,730),(800,245)],'I3 · приватность / пользователи',800,660,dashed=True)
edge(p,'CommunityService','StoreService',[(1090,440),(510,440)],'I4 · BookLookup · основные данные книг',800,415,dashed=True)
edge(p,'StoreService','CommunityService',[(510,510),(1090,510)],'I5 · BookSocialSummary · оценки и счётчики',800,550,dashed=True)
note(p,60,925,'I4 читает только StoreDb. I5 читает только CommunityDb. Рекурсивной цепочки вызовов нет.')
note(p,60,960,'JWT проверяется локально по открытому ключу. Внутренние методы требуют служебной авторизации.')
note(p,60,995,'При сбое Community каталог и покупка работают; оценки недоступны. Ошибка не равна отсутствию отзывов.')
note(p,60,1030,'Проверка приватности недоступна → чужой закрываемый блок не выдаётся. Свой адрес доступен владельцу и Admin.')

p=page('03-Observability','BooksWebsite · Наблюдаемость','Технические логи, метрики и трассы · отдельная инфраструктура, не StatisticsService')
for n,x in zip(names,xs): box(p,n,x,140,280,90,[n,'OpenTelemetry SDK'])
box(p,'collector',550,370,500,100,['OpenTelemetry Collector','Приём / маршрутизация телеметрии'],'#eaf7f2')
for n,x in zip(names,xs):
    tx=600+names.index(n)*130
    lane=285+names.index(n)*18
    edge(p,n,'collector',[(x+140,230),(x+140,lane),(tx,lane),(tx,370)],'OTLP / HTTP',x+140,260,'#247365')
for n,x,sub in [('Loki',140,'Логи'),('Prometheus',620,'Метрики'),('Tempo',1100,'Трассы')]:
    box(p,n,x,610,360,100,[n,sub],'#eaf7f2','database')
    edge(p,'collector',n,[(x+180 if n=='Prometheus' else (600 if n=='Loki' else 1000),470),(x+180 if n=='Prometheus' else (600 if n=='Loki' else 1000),540),(x+180,540),(x+180,610)],'HTTP · экспорт',x+180,580,'#247365')
box(p,'grafana',600,855,400,100,['Grafana','Графики / логи / трассы'],'#fff1e5')
for n,x in [('Loki',140),('Prometheus',620),('Tempo',1100)]:
    start=650 if n=='Loki' else 800 if n=='Prometheus' else 950
    edge(p,'grafana',n,[(start,855),(start,785),(x+180,785),(x+180,710)],'HTTP · запрос',x+180,755,'#247365')
note(p,50,1000,'Логические компоненты локального стенда grafana/otel-lgtm. Точный состав фиксируется выбранным тегом образа.')
note(p,50,1035,'Grafana не читает бизнес-БД. Сбой телеметрии не отменяет заказ. Пароли, JWT и адреса не отправляются.')

mx=E.Element('mxfile',host='app.diagrams.net',type='device')
for index,p in enumerate(pages,1):
    d=E.SubElement(mx,'diagram',id=p['name'],name=p['name'])
    model=E.SubElement(d,'mxGraphModel',dx=str(W),dy=str(H),grid='1',gridSize='10',page='1',pageWidth=str(W),pageHeight=str(H))
    root=E.SubElement(model,'root'); E.SubElement(root,'mxCell',id='0'); E.SubElement(root,'mxCell',id='1',parent='0')
    im=Image.new('RGB',(W,H),'white'); draw=ImageDraw.Draw(im)
    svg=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}"><rect width="100%" height="100%" fill="white"/>']
    def text(x,y,value,size=18,anchor='start',color='#172b44'):
        f=ImageFont.truetype(FONT,size)
        draw.text((x,y),value,font=f,fill=color,anchor='mm' if anchor=='middle' else 'lm')
        svg.append(f'<text x="{x}" y="{y}" dominant-baseline="middle" text-anchor="{anchor}" font-family="Arial,sans-serif" font-size="{size}" fill="{color}">{escape(value)}</text>')
    def cell(id,value,x,y,w,h,style):
        c=E.SubElement(root,'mxCell',id=id,value=value,style=style,vertex='1',parent='1')
        E.SubElement(c,'mxGeometry',x=str(x),y=str(y),width=str(w),height=str(h),attrib={'as':'geometry'})
    text(45,38,p['title'],30); text(45,76,p['subtitle'],18)
    cell('title',p['title'],45,15,1510,42,'text;align=left;fontSize=30;fontStyle=1;')
    cell('subtitle',p['subtitle'],45,57,1510,30,'text;align=left;fontSize=18;')
    for j,e in enumerate(p['edges']):
        pts=e['points']; col=e['color']
        for a,b in zip(pts,pts[1:]):
            if e['dashed']:
                dist=math.dist(a,b)
                for t in range(0,int(dist),14):
                    end=min(t+8,dist)
                    draw.line([(a[0]+(b[0]-a[0])*t/dist,a[1]+(b[1]-a[1])*t/dist),(a[0]+(b[0]-a[0])*end/dist,a[1]+(b[1]-a[1])*end/dist)],fill=col,width=2)
            else: draw.line([a,b],fill=col,width=2)
        a,b=pts[-2:]; angle=math.atan2(b[1]-a[1],b[0]-a[0])
        wings=[(b[0]-12*math.cos(angle+s),b[1]-12*math.sin(angle+s)) for s in [-.5,.5]]
        draw.line([wings[0],b,wings[1]],fill=col,width=2)
        dash=' stroke-dasharray="8 6"' if e['dashed'] else ''
        svg.append(f'<polyline points="{" ".join(f"{x},{y}" for x,y in pts)}" fill="none" stroke="{col}" stroke-width="2"{dash}/>')
        svg.append(f'<polyline points="{wings[0][0]},{wings[0][1]} {b[0]},{b[1]} {wings[1][0]},{wings[1][1]}" fill="none" stroke="{col}" stroke-width="2"/>')
        src=next(b for b in p['boxes'] if b['id']==e['src'])
        dst=next(b for b in p['boxes'] if b['id']==e['dst'])
        ex=(pts[0][0]-src['x'])/src['w']; ey=(pts[0][1]-src['y'])/src['h']
        ix=(pts[-1][0]-dst['x'])/dst['w']; iy=(pts[-1][1]-dst['y'])/dst['h']
        c=E.SubElement(root,'mxCell',id=f'edge{j}',edge='1',parent='1',source=e['src'],target=e['dst'],style=f'endArrow=open;endFill=0;strokeColor={col};strokeWidth=2;dashed={int(e["dashed"])};edgeStyle=none;exitX={ex};exitY={ey};entryX={ix};entryY={iy};exitPerimeter=0;entryPerimeter=0;')
        g=E.SubElement(c,'mxGeometry',relative='1',attrib={'as':'geometry'})
        ar=E.SubElement(g,'Array',attrib={'as':'points'})
        for x,y in pts[1:-1]: E.SubElement(ar,'mxPoint',x=str(x),y=str(y))
    for b in p['boxes']:
        x,y,w,h=b['x'],b['y'],b['w'],b['h']
        draw.rectangle((x,y,x+w,y+h),fill=b['color'],outline='#405574',width=2)
        svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{b["color"]}" stroke="#405574" stroke-width="2"/>')
        label=[f'«{b["kind"]}»']+b['lines']
        for k,line in enumerate(label): text(x+w/2,y+h/2+(k-1)*25,line,16 if k==0 else 20 if k==1 else 17,'middle')
        cell(b['id'],'\n'.join(label),x,y,w,h,f'rounded=0;whiteSpace=wrap;html=0;fillColor={b["color"]};strokeColor=#405574;fontColor=#172b44;fontSize=18;')
    for j,e in enumerate(p['edges']):
        label=e['label']; f=ImageFont.truetype(FONT,16); length=draw.textlength(label,font=f)
        draw.rectangle((e['lx']-length/2-4,e['ly']-12,e['lx']+length/2+4,e['ly']+12),fill='white')
        svg.append(f'<rect x="{e["lx"]-length/2-4}" y="{e["ly"]-12}" width="{length+8}" height="24" fill="white"/>')
        text(e['lx'],e['ly'],label,16,'middle',e['color'])
        cell(f'label{j}',label,e['lx']-length/2-5,e['ly']-14,length+10,28,'text;align=center;fontSize=16;fillColor=#ffffff;')
    for j,(x,y,t) in enumerate(p['notes']):
        text(x,y,t,17); cell(f'note{j}',t,x,y-14,W-x-30,28,'text;align=left;fontSize=17;')
    svg.append('</svg>')
    stem=f'components-{index:02}'
    im.save(PNG/f'{stem}.png')
    single=E.Element('mxfile',host='app.diagrams.net',type='device')
    import copy
    single.append(copy.deepcopy(d))
    E.indent(single)
    E.ElementTree(single).write(DRAW/f'{stem}.drawio',encoding='utf-8',xml_declaration=True)
E.indent(mx)
assert len(pages[0]['boxes'])==11
for p in pages:
    ids={b['id'] for b in p['boxes']}
    assert all(e['src'] in ids and e['dst'] in ids for e in p['edges'])
for index in range(1,4): E.parse(DRAW/f'components-{index:02}.drawio')
print('Validated: 3 diagrams; all edge endpoints exist; XML parsed; PNG previews generated.')
