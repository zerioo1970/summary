// src/App.tsx：产品列表改为从接口读取（第 13 章）
import { useEffect, useState } from 'react'
import { Link, Route, Routes, useParams } from 'react-router'
import { fetchProducts, type Product } from './products.ts'

// 读取的三种状态：读取中、成功、失败
type LoadState =
  | { kind: 'loading' }
  | { kind: 'ok'; products: Product[] }
  | { kind: 'error'; message: string }

function useProducts(): LoadState {
  const [state, setState] = useState<LoadState>({ kind: 'loading' })
  useEffect(() => {
    fetchProducts()
      .then((products) => setState({ kind: 'ok', products }))
      .catch((e: unknown) => setState({ kind: 'error', message: e instanceof Error ? e.message : String(e) }))
  }, [])
  return state
}

function ProductList() {
  const state = useProducts()
  if (state.kind === 'loading') return <p>读取中……</p>
  if (state.kind === 'error') return <p>读取失败：{state.message}</p>
  return (
    <table>
      <thead>
        <tr><th>型号</th><th>名称</th><th>单价</th></tr>
      </thead>
      <tbody>
        {state.products.map((p) => (
          <tr key={p.id}>
            <td><Link to={`/products/${p.id}`}>{p.code}</Link></td>
            <td>{p.name}</td>
            <td>{p.price}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function ProductDetail() {
  const { id } = useParams()
  const state = useProducts()
  if (state.kind !== 'ok') return <p>读取中……</p>
  const product = state.products.find((p) => String(p.id) === id)
  if (!product) return <p>没有这个产品</p>
  return <p>{product.code}：{product.name}，单价 {product.price} 元</p>
}

export default function App() {
  return (
    <>
      <h1>产品价格</h1>
      <nav>
        <Link to="/">产品列表</Link>
        <Link to="/about">关于</Link>
      </nav>
      <Routes>
        <Route path="/" element={<ProductList />} />
        <Route path="/products/:id" element={<ProductDetail />} />
        <Route path="/about" element={<p>产品数据来自 /api/products。</p>} />
      </Routes>
    </>
  )
}
