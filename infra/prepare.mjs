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
  spec.components.securitySchemes.Bearer.description = 'Войдите через POST /api/v1/auth/login. В Authorize вставьте только значение token. Подпись, срок действия и активность учётной записи проверяются сервером.'
  if (spec.components.securitySchemes.ServiceKey)
    spec.components.securitySchemes.ServiceKey.description = 'Только для разрешённых сервисов в сети Docker. Ключ проверяется получателем. Вызов через публичный шлюз закрыт.'
  spec.servers = [{url:'https://localhost:7443'}]
  for (const [path, methods] of Object.entries(spec.paths)) {
    const internal = path.startsWith('/internal/')
    for (const [method, op] of Object.entries(methods)) {
      delete op.responses['501']
      op.description = op.description.split('\n\n').slice(1).join('\n\n')
      const error = (code, description) => {
        op.responses[code] ??= {description, content:{'application/json':{schema:{$ref:'#/components/schemas/ApiError'}}}}
      }
      error(503,'Временно недоступна зависимость сервиса')
      if (internal) {
        op.description += ' Доступ только из Docker по адресу http://' + service.replace('Service','').toLowerCase() + ':8080' + path + '.'
      } else {
        error(401,'Требуется вход либо передан недействительный JWT')
        error(502,'Шлюз не получил ответ от сервиса')
        error(504,'Превышено время ожидания ответа сервиса')
        if (op.requestBody) {
          error(413,'Тело запроса превышает 4 МиБ')
          error(415,'Требуется JSON')
        }
      }
      if (path === '/api/v1/admin/orders') {
        op.description += ' Дополнительно поддерживается сортировка itemsCount. Поиск по имени до 64 символов.'
        const sort = op.parameters.find(p=>p.name==='sortBy').schema
        if (!sort.enum.includes('itemsCount')) sort.enum.push('itemsCount')
        op.parameters.find(p=>p.name==='search').schema.maxLength = 64
      }
      if (path === '/api/v1/orders' && method === 'post') {
        op.description += ' После объединения позиций допускается до 100000 экземпляров каждой книги.'
        op.responses[200].description = 'Повтор с тем же ключом и составом. Возвращается прежний заказ.'
      }
      if (path === '/api/v1/statistics/events/{eventId}')
        op.description = 'Статус обработки UserRegistered, UserDeleted, OrderCreated или ReviewChanged для инициатора или администратора. Для неизвестных, чужих и ещё не обработанных событий processed=false. BookDeleted обрабатывает Community.'
      for (const entry of [op.requestBody,...Object.values(op.responses)]) {
        const json = entry?.content?.['application/json']
        if (json) entry.content = {'application/json':json}
      }
    }
  }
  const schemas = spec.components.schemas
  for (const type of ['UserSummary','OrderResponse','ReviewResponse']) {
    if (schemas[type]) schemas[type].properties.profileAvailable = {type:'boolean',nullable:true}
  }
  if (schemas.ReviewResponse) {
    schemas.ReviewResponse.properties.profileAvailable = {type:'boolean'}
    schemas.ReviewResponse.required.push('profileAvailable')
  }
  if (schemas.VoteRequest) schemas.VoteRequest.properties.value.enum = [-1,1]
  if (schemas.OrderResponse) schemas.OrderResponse.properties.username = {type:'string',nullable:true}
  fs.writeFileSync('.local/contracts/'+service+'.json',JSON.stringify(spec,null,2))
}
