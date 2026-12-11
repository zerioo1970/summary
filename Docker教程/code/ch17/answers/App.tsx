// src/App.tsx：价格查询页（第 17 章：从后端接口 /api/products 读取数据）
import { useEffect, useState } from 'react'

type Product = {
  id: number
  code: string
  name: string
  price: number
}

type Health = {
  machine: string
  dotnet: string
}

// 页面的三种状态：加载中、成功、失败
type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; items: Product[] }
  | { kind: 'error'; message: string }

function ProductTable({ items }: { items: Product[] }) {
  return (
    <table>
      <thead>
        <tr>
          <th>编码</th>
          <th>名称</th>
          <th>单价（元）</th>
        </tr>
      </thead>
      <tbody>
        {items.map((p) => (
          <tr key={p.id}>
            <td>{p.code}</td>
            <td>{p.name}</td>
            <td className="num">{p.price.toLocaleString('zh-CN', { minimumFractionDigits: 2 })}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

export default function App() {
  const [state, setState] = useState<LoadState>({ kind: 'loading' })

  useEffect(() => {
    // 地址只写 /api/products，不写服务器和端口：请求发给“打开这个页面的同一个地址”，由 nginx 转给后端
    fetch('/api/products')
      .then((res) => {
        if (!res.ok) throw new Error(`接口返回 ${res.status}`)
        return res.json() as Promise<Product[]>
      })
      .then((items) => setState({ kind: 'ok', items }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [])

  const [health, setHealth] = useState<Health | null>(null)

  useEffect(() => {
    fetch('/api/health')
      .then((res) => res.json() as Promise<Health>)
      .then(setHealth)
      .catch(() => setHealth(null))
  }, [])

  return (
    <main>
      <h1>超声产品价格表</h1>
      {state.kind === 'loading' && <p>加载中……</p>}
      {state.kind === 'error' && <p className="error">读取失败：{state.message}</p>}
      {state.kind === 'ok' && <ProductTable items={state.items} />}
      {health && <p className="ver">后端：{health.machine}（.NET {health.dotnet}）</p>}
    </main>
  )
}
