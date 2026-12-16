// D:\webapi-study\WebApiStudy\wwwroot\ch19\answers\app-fixed.js
// 练习 2 答案：运费从输入框读出来是字符串，要先转成数字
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
  const shipping = Number(document.querySelector('#shipping').value);
  const pay = goods + shipping;
  document.querySelector('#result').textContent = '货款 ' + goods + ' 元，应付 ' + pay + ' 元';
});
