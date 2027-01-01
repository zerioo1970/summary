// src/components/ControlsDemo.tsx（6A.4 版本：临时演示其他表单控件，本章收尾时删掉）
import { useState } from 'react'

// 下拉框的选项：value 是存进 state、交给后端的值，label 是给人看的文字
const CATEGORIES = [
  { value: 'probe', label: '探头' },
  { value: 'host', label: '主机' },
  { value: 'consumable', label: '耗材' },
]

export function ControlsDemo() {
  // 下拉框：state 存的是选中那一项的 value。'' 对应下面的「请选择」
  const [categoryValue, setCategoryValue] = useState('')
  // 复选框：state 是 true / false，不是字符串
  const [enabled, setEnabled] = useState(true)
  // 多行文本框：和单行输入框一样，值是字符串
  const [remark, setRemark] = useState('')

  return (
    <section>
      <h2>其他表单控件（临时演示）</h2>
      <label>
        分类{' '}
        <select value={categoryValue} onChange={(e) => setCategoryValue(e.target.value)}>
          <option value="">请选择</option>
          {/* 用 map 生成选项，和生成表格行一样要写 key */}
          {CATEGORIES.map((c) => (
            <option key={c.value} value={c.value}>
              {c.label}
            </option>
          ))}
        </select>
      </label>
      <label>
        {/* 复选框受控用 checked，读用户的选择用 e.target.checked */}
        <input type="checkbox" checked={enabled} onChange={(e) => setEnabled(e.target.checked)} /> 启用
      </label>
      <label>
        备注 <textarea value={remark} onChange={(e) => setRemark(e.target.value)} />
      </label>
      <p>
        state：categoryValue = '{categoryValue}'，enabled = {String(enabled)}，remark = '{remark}'
      </p>
    </section>
  )
}
