from pathlib import Path
import json,re,urllib.request,urllib.error
root=Path(__file__).resolve().parent.parent/'api'
routes=json.loads((root/'routes.json').read_text(encoding='utf-8'))
docs={}
def get(url):
    with urllib.request.urlopen(url,timeout=5) as response:return response.read()
def walk(obj,doc):
    if isinstance(obj,dict):
        if '$ref' in obj:
            target=doc
            for key in obj['$ref'].removeprefix('#/').split('/'):target=target[key.replace('~1','/').replace('~0','~')]
        for val in obj.values():walk(val,doc)
    if isinstance(obj,list):
        for val in obj:walk(val,doc)
services=['IdentityService','StoreService','CommunityService','StatisticsService']
for i,service in enumerate(services,5181):
    doc=json.loads((root/'openapi'/f'{service}.json').read_text(encoding='utf-8'));docs[service]=doc
    assert doc['openapi'].startswith('3.0.')
    walk(doc,doc)
    actual={(path,verb.upper()) for path,methods in doc['paths'].items() for verb in methods}
    expected={(r['path'],r['verb']) for r in routes if r['service']==service}
    assert actual==expected,(service,actual^expected)
    ids=[op['operationId'] for methods in doc['paths'].values() for op in methods.values()];assert len(ids)==len(set(ids))
    assert json.loads(get(f'http://127.0.0.1:{i}/swagger/v1/swagger.json'))==doc
    assert b'swagger-ui' in get(f'http://127.0.0.1:{i}/swagger/index.html')
    assert len(get(f'http://127.0.0.1:{i}/swagger/swagger-ui-bundle.js'))>1000
    for r in [r for r in routes if r['service']==service]:
        op=doc['paths'][r['path']][r['verb'].lower()]
        assert all(str(status) in op['responses'] for status in [r['success'],*r['errors'],501])
        sec=op.get('security',[])
        if r['access']=='Public':assert not sec
        elif r['access']=='Optional':assert {} in sec and any('Bearer' in s for s in sec)
        else:assert any(('ServiceKey' if r['access']=='Service' else 'Bearer') in s for s in sec) and {} not in sec
        for p in op.get('parameters',[]):
            if p['name'] in ['sortBy','pageSize','pageNumber','descending'] and p['in']=='query':assert not p.get('required',False) and 'default' in p['schema']
        path=re.sub(r'\{eventId\}','c6a8798d-02e4-4f47-b8db-88a22d68b101',r['path'])
        path=re.sub(r'\{\w+\}','1',path)
        req=urllib.request.Request(f'http://127.0.0.1:{i}'+path,data=b'{}' if r['verb'] in ['POST','PUT','PATCH'] else None,method=r['verb'],headers={'Content-Type':'application/json'})
        try:urllib.request.urlopen(req,timeout=5);raise AssertionError('Stub executed instead of 501')
        except urllib.error.HTTPError as e:
            assert e.code==501,(r,e.code)
            assert json.loads(e.read())['code']=='DESIGN_ONLY'
    print(service,len(expected),'routes; Swagger and 501 verified')
store=docs['StoreService']['components']['schemas'];community=docs['CommunityService']['components']['schemas']
assert 'deliveryAddress' not in store['OrderResponse']['required']
assert store['OrderResponse']['properties']['deliveryAddress']['nullable']
assert store['BookResponse']['properties']['social']['nullable']
assert community['VoteRequest']['properties']['value']['enum']==[-1,1]
assert community['CreateReviewRequest']['properties']['rating']['maximum']==10
assert docs['IdentityService']['components']['schemas']['RegisterRequest']['properties']['password']['minLength']==8
for event,owners in [('UserDeleted',['IdentityService','StatisticsService'])] + [('UserRegistered',['IdentityService','StatisticsService']),('OrderCreated',['StoreService','StatisticsService']),('ReviewChanged',['CommunityService','StatisticsService']),('BookDeleted',['StoreService','CommunityService'])]:
    for schema in [event,event+'EventEnvelope']:
        assert docs[owners[0]]['components']['schemas'][schema]==docs[owners[1]]['components']['schemas'][schema],schema
assert docs['IdentityService']['components']['schemas']['ProfileAccessResponse']==community['ProfileAccessResponse']
assert store['BookSocialSummary']==community['BookSocialSummary']
print('PASS: 41 routes, references, access, defaults, nullable/privacy, event compatibility. No business implementation tested.')
