import fs from 'node:fs'
import assert from 'node:assert/strict'
import {fileURLToPath} from 'node:url'

process.chdir(fileURLToPath(new URL('.',import.meta.url)))
const registry=JSON.parse(fs.readFileSync('../design/api/routes.json'))
for(const app of ['Identity','Store','Community','Statistics']){
  const service=app+'Service'
  const dir='../services/'+app
  const routes=registry.filter(r=>r.service===service)
  const spec=JSON.parse(fs.readFileSync('.local/contracts/'+service+'.json'))
  assert.doesNotMatch(JSON.stringify(spec.components.securitySchemes), /не проверя|проектный/i)
  const code=[]
  for(const file of fs.readdirSync(dir).filter(f=>f.endsWith('Controller.cs'))){
    const source=fs.readFileSync(dir+'/'+file,'utf8')
    const prefix=source.match(/Route\("([^"]+)"\)/)[1]
    for(const [,verb,path] of source.matchAll(/Http(Get|Post|Put|Patch|Delete)\("([^"]+)"\)/g)){
      code.push(verb.toUpperCase()+' '+(path.startsWith('/')?path:'/'+prefix+'/'+path))
    }
  }
  const docs=Object.entries(spec.paths).flatMap(([path,ops])=>Object.keys(ops).map(m=>m.toUpperCase()+' '+path))
  const expected=routes.map(r=>r.verb+' '+r.path).sort()
  assert.deepEqual(code.sort(),expected,service+' controller routes')
  assert.deepEqual(docs.sort(),expected,service+' OpenAPI routes')
  for(const r of routes){
    const op=spec.paths[r.path][r.verb.toLowerCase()]
    for(const status of [r.success,...r.errors].flat()){
      assert.ok(op.responses[status],service+' '+r.path+' '+status)
    }
    assert.ok(!op.responses['501'])
    if (r.access!=='Service') {
      for (const code of [401,502,503,504,...(op.requestBody?[413,415]:[])])
        assert.ok(op.responses[code]?.content?.['application/json'], r.path+' '+code)
    }
  }
  for(const [,key] of JSON.stringify(spec).matchAll(/"\$ref":"#\/components\/schemas\/([^"]+)"/g))
    assert.ok(spec.components.schemas[key],key)
  console.log('PASS '+service+' '+expected.length+' routes, documented status codes and references')
}
