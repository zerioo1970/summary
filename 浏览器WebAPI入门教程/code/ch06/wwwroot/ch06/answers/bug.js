// D:\webapi-study\WebApiStudy\wwwroot\ch06\answers\bug.js
// 练习 1：这个文件故意留了一个错误，点按钮时会报错
let stock = 12;

const stockText = document.querySelector('#stock');
const btn = document.querySelector('#btn');

btn.addEventListener('click', () => {
  stock = stock - 1;
  stockText.textContent = '库存：' + stock + ' 台';
});
