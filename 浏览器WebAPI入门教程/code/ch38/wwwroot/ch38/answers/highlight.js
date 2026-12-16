// D:\webapi-study\WebApiStudy\wwwroot\ch38\answers\highlight.js
// 练习 1：把名称里和关键字相同的部分包进 <mark>，不用 innerHTML（第 7 章）
export function highlight(text, keyword) {
  const span = document.createElement('span');
  const index = keyword === '' ? -1 : text.indexOf(keyword);
  if (index < 0) {
    span.textContent = text;
    return span;
  }
  const mark = document.createElement('mark');
  mark.textContent = text.slice(index, index + keyword.length);
  span.append(text.slice(0, index), mark, text.slice(index + keyword.length));
  return span;
}

// 练习 2：价格合计和平均价，用于显示在状态栏
export function summarize(products) {
  let total = 0;
  for (const p of products) {
    total = total + p.price;
  }
  const average = products.length === 0 ? 0 : Math.round(total / products.length);
  return '共 ' + products.length + ' 种，平均价 ' + average.toLocaleString('zh-CN') + ' 元';
}
