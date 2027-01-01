// src/App.tsx：三个页面：/ 产品列表、/products/:id 产品详情、/about 关于
import { Link, Route, Routes, useParams } from 'react-router'
import { sampleProducts } from './products.ts'

function ProductList() {
  return (
    <table>
      <thead>
        <tr><th>型号</th><th>名称</th><th>单价</th></tr>
      </thead>
      <tbody>
        {sampleProducts.map((p) => (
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
  const product = sampleProducts.find((p) => String(p.id) === id)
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
        <Route path="/about" element={<p>这是第 9 章部署到 nginx 的 React 页面。</p>} />
      </Routes>
    </>
  )
}
