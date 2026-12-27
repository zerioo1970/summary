// D:\webapi-study\WebApiStudy\wwwroot\ch05\app.js
// querySelectorAll 返回所有符合条件的元素，放在一个 NodeList 里
const priceCells = document.querySelectorAll('.price');
console.log('找到几个：', priceCells.length);
console.log('第一个：', priceCells[0].textContent);

// 用 forEach 逐个处理：函数会被调用 3 次，每次传入一个元素
priceCells.forEach(function (cell) {
  console.log('价格：', cell.textContent);
});

// 点按钮：所有价格打 9 折
const discountBtn = document.querySelector('#discount');
discountBtn.addEventListener('click', function () {
  // 每次点击都重新找，拿到的是页面当前的元素
  const cells = document.querySelectorAll('.price');
  for (const cell of cells) {
    // textContent 是字符串，要先用 Number 转成数字再计算
    const price = Number(cell.textContent);
    cell.textContent = Math.round(price * 0.9);
  }
  showSummary();
});

// NodeList 没有 map、filter，先用 Array.from 转成数组
function showSummary() {
  const names = Array.from(document.querySelectorAll('.name')).map((cell) => cell.textContent);
  document.querySelector('#summary').textContent = '共 ' + names.length + ' 种：' + names.join('、');
}

showSummary();
