// src/products.ts：产品类型和第 9 章用的固定数据（第 13 章改为从 /api/products 读取）
export type Product = {
  id: number
  code: string
  name: string
  price: number
}

export const sampleProducts: Product[] = [
  { id: 1, code: 'US-100', name: '便携超声主机', price: 12800 },
  { id: 2, code: 'US-200', name: '台式超声主机', price: 25600 },
  { id: 3, code: 'PR-01', name: '线阵探头', price: 3200 },
]
