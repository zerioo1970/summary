// src/components/RaceDemo.tsx（7C.4 版本：临时演示「先发的请求后回来」，本章收尾时删掉）
import { useEffect, useState } from 'react'
import type { Product } from '../types.ts'

export function RaceDemo() {
  // 选中的是哪个产品。一开始是 2
  const [id, setId] = useState(2)
  const [name, setName] = useState('')

  // 依赖是 [id]：每次换产品，都重新执行一次 effect，发一次新请求
  useEffect(() => {
    let ignore = false
    console.log(`effect 执行：开始加载产品 ${id}`)

    async function load() {
      const response = await fetch('/products.json')
      const data: Product[] = await response.json()
      // 模拟网速不一样：产品 1 的请求要 2 秒才回来，其他的 0.3 秒
      await new Promise((resolve) => setTimeout(resolve, id === 1 ? 2000 : 300))
      const found = data.find((p) => p.id === id)
      if (ignore) {
        console.log(`产品 ${id} 的结果回来了，但已经作废，丢弃`)
        return
      }
      console.log(`产品 ${id} 的结果写进 state`)
      setName(found ? found.name : '找不到')
    }

    load()
    // 清理函数：下次执行这个 effect 之前（id 变了），或组件被移除时，React 调用它
    return () => {
      console.log(`清理函数：作废产品 ${id} 的请求`)
      ignore = true
    }
  }, [id])

  return (
    <section>
      <h2>先发后回（临时演示）</h2>
      <button type="button" onClick={() => setId(1)}>看产品 1（慢）</button>{' '}
      <button type="button" onClick={() => setId(2)}>看产品 2（快）</button>
      <p>
        当前选中：产品 {id}，显示的名称：{name}
      </p>
    </section>
  )
}
