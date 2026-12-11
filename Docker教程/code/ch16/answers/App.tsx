// src/App.tsx：价格查询页（第 16 章：数据写在前端，第 17 章改成从 /api 读取）
type Product = {
  id: number
  code: string
  name: string
  price: number
}

const products: Product[] = [
  { id: 1, code: 'P-001', name: '彩超主机 X5', price: 680000 },
  { id: 2, code: 'P-002', name: '凸阵探头 C5-1', price: 45000 },
  { id: 3, code: 'P-003', name: '耦合剂 250ml', price: 18.5 },
]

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

function About() {
  return <p>价格查询系统，前端用 React 19 构建，由 nginx 容器发布。</p>
}

function Contact() {
  return <p>联系电话：0571-8888 6666</p>
}

export default function App() {
  // 根据浏览器地址栏的路径决定显示哪一页
  const path = window.location.pathname

  return (
    <main>
      <h1>超声产品价格表</h1>
      <nav>
        <a href="/">价格表</a>
        <a href="/about">关于</a>
        <a href="/contact">联系我们</a>
      </nav>
      {path === '/about' ? <About /> : path === '/contact' ? <Contact /> : <ProductTable items={products} />}
    </main>
  )
}
