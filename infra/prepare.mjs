import fs from 'node:fs'
import { randomBytes, generateKeyPairSync } from 'node:crypto'
import { fileURLToPath } from 'node:url'
process.chdir(fileURLToPath(new URL('.', import.meta.url)))
const routes = JSON.parse(fs.readFileSync('../design/api/routes.json'))
const rules = routes.filter(r => r.access !== 'Service').map(r => {
  if (!r.path.startsWith('/api/v1/')) throw Error(r.path)
  const pattern = r.path.replace(/\{eventId\}/g, '[a-fA-F0-9-]+').replace(/\{\w+\}/g, '[0-9]+')
  return `~^${r.verb}:${pattern}$ ${r.service.replace('Service', '').toLowerCase()};`
})
if (rules.length !== 36 || new Set(rules).size !== 36) throw Error('Review public route list')
fs.mkdirSync('.local', {recursive:true})
const env = fs.readFileSync('.env','utf8')
for (const name of ['BOOTSTRAP_ADMIN','STORE_KEY','COMMUNITY_KEY','STATISTICS_KEY']) {
  if (!env.split(/\r?\n/).some(line => line.startsWith(name+'='))) {
    fs.appendFileSync('.env', '\n'+name+'='+randomBytes(32).toString('hex')+'\n')
  }
}
if (!fs.existsSync('.local/sign.pem')) {
  const pair = generateKeyPairSync('rsa', {modulusLength:3072})
  fs.writeFileSync('.local/sign.pem',pair.privateKey.export({format:'pem',type:'pkcs8'}),{mode:0o600})
  fs.writeFileSync('.local/verify.pem',pair.publicKey.export({format:'pem',type:'spki'}))
}
fs.writeFileSync('.local/routes.map', rules.join('\n') + '\n')

// Preserve the design snapshot. Publish the runtime contract with the live gateway address.
fs.mkdirSync('.local/contracts', {recursive:true})
for (const service of new Set(routes.map(route => route.service))) {
  const spec = JSON.parse(fs.readFileSync('../design/api/openapi/'+service+'.json'))
  spec.info.title = service
  spec.info.description = 'Внешний API через Nginx. Служебные методы доступны только внутри сети Docker.'
  spec.servers = [{url:'https://localhost:7443'}]
  for (const [path, methods] of Object.entries(spec.paths)) {
    for (const op of Object.values(methods)) {
      delete op.responses['501']
      op.description = op.description.split('\n\n').slice(1).join('\n\n')
      if (path === '/api/v1/admin/orders') op.description += ' Дополнительно поддерживается сортировка itemsCount.'
    }
  }
  const schemas = spec.components.schemas
  for (const type of ['UserSummary','OrderResponse','ReviewResponse']) {
    if (schemas[type]) schemas[type].properties.profileAvailable = {type:'boolean',nullable:true}
  }
  if (schemas.OrderResponse) schemas.OrderResponse.properties.username = {type:'string',nullable:true}
  fs.writeFileSync('.local/contracts/'+service+'.json',JSON.stringify(spec,null,2))
}
