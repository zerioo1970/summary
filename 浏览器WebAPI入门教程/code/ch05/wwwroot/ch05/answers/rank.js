// D:\webapi-study\WebApiStudy\wwwroot\ch05\answers\rank.js
// 练习 1：每行编码前面加序号。forEach 的第二个参数是下标，从 0 开始
const codeCells = document.querySelectorAll('tbody td:first-child');
codeCells.forEach((cell, index) => {
  cell.textContent = (index + 1) + '. ' + cell.textContent;
});

// 练习 2：找出价格超过 1000 元的产品。先转成数组，才能用 filter 和 map
const rows = Array.from(document.querySelectorAll('tbody tr'));
const names = rows
  .filter((row) => Number(row.querySelector('.price').textContent) > 1000)
  .map((row) => row.querySelector('.name').textContent);
document.querySelector('#expensive').textContent = '价格超过 1000 元的产品：' + names.join('、');
