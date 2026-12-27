// D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\bug-fixed.js
// 练习 1 答案：页面上库存段落用的是 class="stock"，不是 id，所以选择器要写 .stock
let stock = 12;

const stockText = document.querySelector('.stock');
const btn = document.querySelector('#btn');

btn.addEventListener('click', () => {
  stock = stock - 1;
  stockText.textContent = '库存：' + stock + ' 台';
});
