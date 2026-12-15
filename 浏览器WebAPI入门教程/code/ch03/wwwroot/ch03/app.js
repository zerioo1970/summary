// D:\webapi-study\WebApiStudy\wwwroot\ch03\app.js
// 这个文件由 index.html 用 <script type="module"> 加载，运行时 DOM 已经建好
let price = 3800;

const priceText = document.querySelector('#price');
const btn = document.querySelector('#btn');

btn.addEventListener('click', function () {
  price = Math.round(price * 1.1);
  priceText.textContent = '探头 A：' + price + ' 元';
});

console.log('app.js 运行了，按钮是：', btn);
