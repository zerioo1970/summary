// web/src/App.tsx：价格查询页，输入关键字查询（数据来自 /api/products）
import { useEffect, useState } from 'react'

type Product = {
  id: number
  code: string
  name: string
  price: number
}

type Health = {
  machine: string
  db: string
}

type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; items: Product[] }
  | { kind: 'error'; message: string }

async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url)
  if (!res.ok) throw new Error(`接口返回 ${res.status}`)
  return (await res.json()) as T
}

export default function App() {
  const [keyword, setKeyword] = useState('')
  const [query, setQuery] = useState('')
  const [byPrice, setByPrice] = useState(false)
  const [sortQuery, setSortQuery] = useState(false)
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  const [health, setHealth] = useState<Health | null>(null)

  // query 变化时重新查询（第一次打开页面时 query 是空字符串，查全部）
  useEffect(() => {
    const params = new URLSearchParams()
    if (query) params.set('keyword', query)
    if (sortQuery) params.set('sort', 'price')
    const qs = params.toString()
    getJson<Product[]>(qs ? `/api/products?${qs}` : '/api/products')
      .then((items) => setState({ kind: 'ok', items }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [query, sortQuery])

  useEffect(() => {
    getJson<Health>('/api/health')
      .then(setHealth)
      .catch(() => setHealth(null))
  }, [])

  return (
    <main>
      <h1>超声产品价格查询</h1>
      <form
        onSubmit={(e) => {
          e.preventDefault()
          setState({ kind: 'loading' })
          setQuery(keyword.trim())
          setSortQuery(byPrice)
        }}
      >
        <input value={keyword} onChange={(e) => setKeyword(e.target.value)} placeholder="编码或名称，如：探头" />
        <label>
          <input type="checkbox" checked={byPrice} onChange={(e) => setByPrice(e.target.checked)} /> 按价格排序
        </label>
        <button type="submit">查询</button>
      </form>

      {state.kind === 'loading' && <p>加载中……</p>}
      {state.kind === 'error' && <p className="error">读取失败：{state.message}</p>}
      {state.kind === 'ok' && state.items.length === 0 && <p>没有找到“{query}”相关的产品。</p>}
      {state.kind === 'ok' && state.items.length > 0 && (
        <table>
          <thead>
            <tr>
              <th>编码</th>
              <th>名称</th>
              <th>单价（元）</th>
            </tr>
          </thead>
          <tbody>
            {state.items.map((p) => (
              <tr key={p.id}>
                <td>{p.code}</td>
                <td>{p.name}</td>
                <td className="num">{p.price.toLocaleString('zh-CN', { minimumFractionDigits: 2 })}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {health && <p className="ver">后端 {health.machine} · 数据库 {health.db}</p>}
    </main>
  )
}
