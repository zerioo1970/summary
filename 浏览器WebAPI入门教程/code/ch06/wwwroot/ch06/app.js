// D:\webapi-study\WebApiStudy\wwwroot\ch06\app.js

// 必须存在的元素：找不到就立刻报一个说清楚的错，不要等到后面才莫名其妙地出错
function mustFind(selector) {
  const element = document.querySelector(selector);
  if (element === null) {
    throw new Error('页面上找不到元素：' + selector);
  }
  return element;
}

const priceText = mustFind('#price');
const btn = mustFind('#btn');

// 可有可无的元素：用 ?. 访问，元素不存在时整个表达式得到 undefined，不报错
const tip = document.querySelector('#tip');
console.log('提示栏的文字：', tip?.textContent);

// ?? 在左边是 null 或 undefined 时，改用右边的默认值
console.log('提示栏的文字（带默认值）：', tip?.textContent ?? '（没有提示栏）');

let price = 3800;
btn.addEventListener('click', () => {
  price = Math.round(price * 1.1);
  priceText.textContent = '探头 A：' + price + ' 元';

  // 赋值不能用 ?.，要先判断元素是否存在
  if (tip !== null) {
    tip.textContent = '已涨价';
  }
});
