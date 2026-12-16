// D:\webapi-study\WebApiStudy\wwwroot\ch19\app.js
// 这个文件故意留了一个错误：应付金额算出来不对。本章用断点找到它
function sumGoods() {
  let total = 0;
  for (const row of document.querySelectorAll('#rows tr')) {
    const price = Number(row.dataset.price);
    const qty = Number(row.querySelector('.qty').value);
    total = total + price * qty;
  }
  return total;
}

document.querySelector('#calc').addEventListener('click', () => {
  const goods = sumGoods();
  const shipping = document.querySelector('#shipping').value;
  const pay = goods + shipping;
  document.querySelector('#result').textContent = '货款 ' + goods + ' 元，应付 ' + pay + ' 元';
});
