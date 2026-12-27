// D:\webapi-study\WebApiStudy\wwwroot\ch08\app.js
const budgetInput = document.querySelector('#budget');
const tip = document.querySelector('#tip');

// 1. classList：给超预算的行加上 over-budget，没超的去掉
document.querySelector('#mark').addEventListener('click', () => {
  const budget = Number(budgetInput.value);
  for (const row of document.querySelectorAll('tbody tr')) {
    const price = Number(row.querySelector('.price').textContent);
    // toggle 的第二个参数为 true 时加上，为 false 时去掉
    row.classList.toggle('over-budget', price > budget);
  }
});

// 2. hidden：隐藏 / 显示停产的行和提示文字
document.querySelector('#toggleOld').addEventListener('click', () => {
  for (const row of document.querySelectorAll('tr.discontinued')) {
    row.hidden = !row.hidden;
  }
  tip.hidden = !tip.hidden;
});

// 3. style：直接改行内样式，属性名用驼峰写法，数值要带单位
let size = 16;
document.querySelector('#bigger').addEventListener('click', () => {
  size = size + 2;
  document.body.style.fontSize = size + 'px';
});
