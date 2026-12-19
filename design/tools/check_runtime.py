"""Offline checks for the hand-in. Read the prepared Swagger files without rebuilding the site."""
import json
from pathlib import Path
import xml.etree.ElementTree as ET
import runtime_uml as uml

root = Path(__file__).resolve().parents[1]
types = uml.model()
xml = uml.build(types)
assert uml.OUT.read_bytes().replace(b'\r\n',b'\n') == xml, 'Regenerate runtime_uml.py'
sheets = 0
for f in uml.OUT.parent.glob('*.drawio'):
    for sheet in ET.parse(f).findall('diagram'):
        cells = sheet.findall('.//mxCell')
        ids = {c.get('id') for c in cells}
        assert len(ids)==len(cells), sheet.get('name')
        for c in cells:
            assert all(c.get(key) in ids|{None} for key in ('parent','source','target')), c.get('id')
        sheets += 1
assert sheets == 13
print('PASS: 13 sheets, all XML references and class layouts')

registry = json.loads((root/'api/routes.json').read_text(encoding='utf-8'))
rows = []
for app in uml.SHEETS:
    service=app+'Service'
    spec=json.loads((root.parent/'infra/.local/contracts'/f'{service}.json').read_text(encoding='utf-8'))
    declared={(r['verb'],r['path']):r for r in registry if r['service']==service}
    actual={(r['verb'],r['path']):(t,r) for t in types if t['area']==app for r in t['routes']}
    published={(method.upper(),path):op for path,ops in spec['paths'].items() for method,op in ops.items()}
    assert declared.keys()==actual.keys()==published.keys(), app
    assert len(actual)==sum(len(t['routes']) for t in types if t['area']==app)
    for key,rule in declared.items():
        t,r=actual[key]
        op=published[key]
        access=rule['access']
        assert r['access']==('Anonymous' if access in ('Public','Optional') else access), key
        sec=op.get('security',[])
        if access=='Public':
            assert not sec,key
        else:
            assert any(('ServiceKey' if access=='Service' else 'Bearer') in s for s in sec),key
            assert ({} in sec)==(access=='Optional'),key
        statuses=set(op['responses'])
        assert op['summary'] and '501' not in statuses
        assert {str(i) for i in [rule['success'],*rule['errors']]}<=statuses,key
        if key==('POST','/api/v1/orders'): assert '200' in statuses
        path='../services/'+app+'/'+t['file']
        rows.append(f"| {app} | `{key[0]} {key[1]}` | [{t['name']}.{r['action']}]({path}) | {access} | {', '.join(sorted(statuses))} |")
assert len(rows)==41
print('PASS: 41 controller routes, access, documented statuses')
target=root/'16-runtime-routes.md'
index="""# Маршруты работающего API

Обработчики извлечены из C# через Roslyn. Указаны коды из рабочих спецификаций, а не результаты отправки запросов. Полный внешний адрес начинается с `https://localhost:7443`. Внутренние методы доступны только в сети Docker по HTTP на порту 8080 соответствующего сервиса.

Public допускает гостя, Optional учитывает личность при наличии JWT. User требует действующую учётную запись, Admin требует администратора. Service обозначает внутренний ключ. Для запросов с JWT дополнительно проверяется активность аккаунта. Ограничения на доступ к чужим разделам описаны в контрактах.

| Сервис | Метод и путь | Обработчик C# | Доступ | Описанные ответы |
|---|---|---|---|---|
"""+"\n".join(rows)+"\n"
if __name__=='__main__':
    import sys
    if '--write' in sys.argv:
        target.write_text(index,encoding='utf-8')
    else:
        assert target.read_text(encoding='utf-8')==index,'Regenerate with --write'
