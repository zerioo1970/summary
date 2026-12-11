// src/products.ts：产品类型和读取接口的函数（第 13 章：数据改为从 .NET 接口读取）
export type Product = {
  id: number
  code: string
  name: string
  price: number
}

// 接口地址的前缀。默认是空字符串，也就是"和页面同一个域名"：请求 /api/products。
// 打包时可以用环境变量 VITE_API_BASE 改成别的域名（13.1 节用来演示跨域）。
const apiBase: string = import.meta.env.VITE_API_BASE ?? ''

export async function fetchProducts(): Promise<Product[]> {
  const response = await fetch(`${apiBase}/api/products`)
  if (!response.ok) throw new Error(`接口返回 ${response.status}`)
  return (await response.json()) as Product[]
}
