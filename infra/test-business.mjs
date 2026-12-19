import fs from 'node:fs'
import https from 'node:https'
import assert from 'node:assert/strict'
import {randomUUID} from 'node:crypto'
import {fileURLToPath} from 'node:url'

process.chdir(fileURLToPath(new URL('.',import.meta.url)))
const ca=fs.readFileSync('.local/tls/site.pem')
const secret=fs.readFileSync('.env','utf8').match(/^BOOTSTRAP_ADMIN=(\w+)/m)[1]
const call=(method,path,status,token,body,contentType='application/json')=>new Promise((resolve,reject)=>{
  const raw=body?JSON.stringify(body):''
  const req=https.request('https://localhost:7543/api/v1/'+path,{ca,method,headers:{
    ...(token?{Authorization:'Bearer '+token}:{}),'Content-Type':contentType,'Content-Length':Buffer.byteLength(raw)
  }},res=>{
    let text=''
    res.setEncoding('utf8')
    res.on('data',chunk=>text+=chunk)
    res.on('end',()=>{
      try{
        const data=text?JSON.parse(text):null
        if(status===null) return resolve(res.statusCode)
        assert.equal(res.statusCode,status,method+' '+path+' expected '+status+' got '+res.statusCode+' '+(data?.code??''))
        if(status>=400) {
          assert.match(res.headers['content-type'],/^application\/json/)
          assert.ok(data.code && data.traceId && data.message)
        }
        resolve(data)
      }catch(e){reject(e)}
    })
  })
  req.setTimeout(18000,()=>req.destroy(new Error('Timeout')))
  req.on('error',reject)
  req.end(raw)
})
const get=(p,t,s=200)=>call('GET',p,s,t)
const post=(p,t,b,s=201)=>call('POST',p,s,t,b)
const login=async credentials=>(await post('auth/login',null,credentials,200)).token
if (process.argv.includes('--offline')) {
  const admin = await login({username:'admin',password:secret})
  const { book } = await post('admin/books',admin,{title:'Offline',author:'QA',price:1,stock:1,imageUrl:'',description:'',isHidden:false})
  const created = await post('orders',admin,{items:[{bookId:book.id,quantity:1}],deliveryAddress:'QA',idempotencyKey:randomUUID()})
  assert.equal((await get('books/'+book.id)).book.stock,0)
  assert.ok((await get('books')).some(row=>row.book.id===book.id))
  assert.equal((await get('statistics/events/'+created.statisticsEventId,admin)).processed,false)
  fs.writeFileSync('.local/qa-event',created.statisticsEventId)
  console.log('PASS order saved while broker and cache offline')
  process.exit(0)
}
if (process.argv.includes('--recovered')) {
  const admin = await login({username:'admin',password:secret})
  const id=fs.readFileSync('.local/qa-event','utf8')
  for(let i=0;i<60;i++) {
    if((await get('statistics/events/'+id,admin)).processed) {
      console.log('PASS delayed event persisted in Influx')
      process.exit(0)
    }
    await new Promise(resolve=>setTimeout(resolve,1000))
  }
  throw Error('Recovery timed out')
}
const credentials={username:'test-'+randomUUID(),password:randomUUID()}
const admin=await login({username:'admin',password:secret})
const {userId}=await post('auth/register',null,{...credentials,role:'Admin'})
await post('auth/register',null,credentials,409)
await post('auth/login',null,{...credentials,password:'wrong'},401)
const user=await login(credentials)
assert.equal((await get('profile',user)).role,'User')
await get('admin/users',user,403)
await get('admin/users',admin)
await get('unknown',null,404)
await get('books','invalid',401)
await get('leaderboard?sortBy=unknown',null,400)
await get('leaderboard?descending=false',null,400)
await get('admin/reviews?sortBy=unknown',admin,400)
await get('admin/orders?sortBy=unknown&search=qa',admin,400)
await call('POST','auth/login',415,null,{},'text/plain')
await call('POST','auth/login',413,null,{text:'x'.repeat(4194304)})
console.log('PASS JSON errors and sorting')
await call('DELETE','profile',409,admin)
const profile={avatarUrl:'',description:'проверка',email:'test@example.com',country:'',city:'',street:'',house:'',apartment:'',pickupPoint:'',showFavorites:true,showStats:true,showOrderHistory:true}
await get('users/'+userId+'/orders',null,403)
await call('PUT','profile',400,user,{...profile,email:'bad'})
await call('PUT','profile',200,user,profile)
assert.ok(!('email' in await get('users/'+userId+'/profile')))
console.log('PASS registration, roles, profile, privacy')
const input={title:'Книга '+randomUUID(),author:'Автор',price:120,stock:4,imageUrl:'',description:'',isHidden:false}
await post('admin/books',user,input,403)
await post('admin/books',admin,{...input,price:-1},400)
let {book}=await post('admin/books',admin,input)
const id=book.id
const path='admin/books/'+id
const version=b=>encodeURIComponent(b.rowVersion)
const edited=await call('PUT',path,200,admin,{...input,rowVersion:book.rowVersion,price:150})
await call('PUT',path,409,admin,{...input,rowVersion:book.rowVersion})
await get('books')
await call('PATCH',path+'/visibility?hidden=true&version='+version(edited.book),204,admin)
await get('books/'+id,null,404)
assert.ok(!(await get('books')).some(x=>x.book.id===id))
const order={items:[{bookId:id,quantity:1},{bookId:id,quantity:2}],deliveryAddress:'Учебный адрес',idempotencyKey:randomUUID()}
await post('orders',user,order,409)
const hidden=(await get('admin/books?search='+encodeURIComponent(input.title),admin)).items[0].book
await call('PATCH',path+'/visibility?hidden=false&version='+version(hidden),204,admin)
const first=await post('orders',user,order)
assert.equal(first.totalPrice,450)
assert.equal((await post('orders',user,order,200)).id,first.id)
await post('orders',user,{...order,deliveryAddress:'Другой'},409)
await post('orders',user,{...order,idempotencyKey:randomUUID()},409)
assert.equal((await get('orders/mine',user))[0].deliveryAddress,order.deliveryAddress)
assert.ok(!('deliveryAddress' in (await get('users/'+userId+'/orders'))[0]))
assert.equal((await get('users/'+userId+'/orders',admin))[0].deliveryAddress,order.deliveryAddress)
assert.equal((await get('admin/orders?search='+credentials.username,admin)).items[0].username,credentials.username)
console.log('PASS catalog, concurrency token, order replay, prices, address visibility')
const last=()=>post('orders',user,{...order,items:[{bookId:id,quantity:1}],idempotencyKey:randomUUID()},null)
assert.deepEqual((await Promise.all([last(),last()])).sort(),[201,409])
const sold=await get('books/'+id)
assert.equal(sold.book.stock,0)
assert.equal(sold.soldCount,4)
assert.equal(sold.socialAvailable,true)
await call('DELETE',path+'?version='+version(sold.book),409,admin)
async function processed(id) {
  for(let i=0;i<50;i++){
    if((await get('statistics/events/'+id,admin)).processed) return
    await new Promise(resolve=>setTimeout(resolve,300))
  }
  throw Error('Event timeout: '+id)
}
await processed(first.statisticsEventId)
const stats=await get('statistics/mine',user)
assert.ok(stats.booksBought>=3)
assert.ok((await get('leaderboard',user)).currentUserRanks.booksBoughtRank)
const spare=(await post('admin/books',admin,input)).book
const fav='favorites/'+spare.id
await call('PUT',fav,204,user)
await call('PUT',fav,204,user)
assert.equal((await get('favorites',user)).length,1)
assert.equal((await get('users/'+userId+'/favorites')).length,1)
const inputReview={bookId:spare.id,rating:0,text:'Отзыв'}
const created=await post('reviews',user,inputReview)
await post('reviews',user,inputReview,409)
const review='reviews/'+created.review.id
await post(review+'/vote',user,{value:1},409)
assert.equal((await post(review+'/vote',admin,{value:-1},200)).score,-1)
assert.equal((await post(review+'/vote',admin,{value:-1},200)).score,0)
await post(review+'/report',admin,null,200)
assert.equal((await post(review+'/report',admin,null,200)).reportsCount,1)
assert.ok((await get('admin/reviews?onlyReported=true',admin)).items.some(x=>x.review.id===created.review.id))
await processed(created.statisticsEventId)
assert.equal((await get('statistics/mine',user)).commentsLeft,1)
assert.equal((await get('books/'+spare.id)).social.averageRating,0)
await call('DELETE','admin/books/'+spare.id+'?version='+version(spare),200,admin)
await get('books/'+spare.id,null,404)
for(let i=0;i<35 && (await get('statistics/mine',user)).commentsLeft;i++) await new Promise(resolve=>setTimeout(resolve,400))
assert.equal((await get('statistics/mine',user)).commentsLeft,0)
assert.equal((await get('favorites',user)).length,0)
const kept=await post('reviews',user,{...inputReview,bookId:id,rating:8})
await processed(kept.statisticsEventId)
const before=await get('admin/statistics',admin)
console.log('PASS broker, statistics, voting, reports, favorites, book cleanup')
await call('DELETE','admin/users/'+userId,204,admin)
await call('DELETE','admin/users/'+userId,204,admin)
await get('profile',user,401)
await get('orders/mine',user,401)
await get('users/'+userId+'/orders',admin,404)
await post('auth/login',null,credentials,401)
const retained=(await get('admin/orders',admin)).items.find(x=>x.id===first.id)
assert.equal(retained.deliveryAddress,order.deliveryAddress)
assert.equal(retained.profileAvailable,false)
const reviews=await get('books/'+id+'/reviews')
assert.equal(reviews[0].profileAvailable,false)
assert.equal(reviews[0].rating,8)
assert.equal((await get('admin/statistics',admin)).revenue,before.revenue)
assert.ok(!(await get('leaderboard?search='+credentials.username)).rows.items.length)
const other={...credentials,username:randomUUID()}
await post('auth/register',null,other)
await call('DELETE','profile',204,await login(other))
console.log('PASS last copy race, book deletion, both account deletions, token revocation, retained orders')
