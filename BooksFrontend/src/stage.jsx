import { createRoot } from 'react-dom/client'
import { useState, useEffect } from 'react'
import './stage.css'

const services = [
  ['Identity', 'Аккаунты', 'profile'],
  ['Store', 'Книги и заказы', 'books'],
  ['Community', 'Отзывы и избранное', 'favorites'],
  ['Statistics', 'Статистика', 'leaderboard'],
]

export default function Stand() {
  const [results, setResults] = useState({})
  const [attempt, setAttempt] = useState(1)
  const busy = results.attempt !== attempt
  useEffect(() => {
    let active = true
    Promise.all(services.map(async ([name, , route]) => {
      try {
        const response = await fetch('/api/v1/' + route, { signal: AbortSignal.timeout(6000) })
        const data = await response.json()
        const valid = name === 'Identity' || name === 'Community'
          ? response.status === 401 && data.code === 'UNAUTHORIZED'
          : response.ok && Array.isArray(name === 'Store' ? data : data.rows?.items)
        if (!valid) return [name, false]
        if (location.port === '7443') {
          const ready = await fetch('https://localhost:7444/' + name.toLowerCase() + '/health/ready',
            { signal: AbortSignal.timeout(9000), cache: 'no-store' })
          if (!ready.ok) return [name, false]
        }
        return [name, true]
      } catch {
        return [name, false]
      }
    })).then(pairs => {
      if (active) setResults({ ...Object.fromEntries(pairs), attempt })
    })
    return () => { active = false }
  }, [attempt])
  return <main>
    <header>BooksWebsite <small>Состояние сервисов</small></header>
    <h1>Проверка маршрутов</h1>
    <p>Проверяем API и соединения сервисов с хранилищами и брокером. <a href="/">Открыть магазин</a></p>
    <section>{services.map(([name, title]) =>
      <article key={name}>
        <div><strong>{name}</strong><div>{title}</div></div>
        <span data-ok={results[name]}>{busy ? 'Проверка…' : results[name] ? 'Проверка пройдена' : 'Ошибка'}</span>
        <a href={'https://localhost:7444/' + name.toLowerCase() + '/swagger/index.html'}>Swagger ↗</a>
      </article>)}</section>
    <footer><button disabled={busy} onClick={() => setAttempt(n => n + 1)}>Проверить ещё раз</button>
    <a href="http://localhost:3300/d/books-overview">Открыть Grafana ↗</a></footer>
  </main>
}
createRoot(document.getElementById('root')).render(<Stand />)
