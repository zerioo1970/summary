// D:\webapi-study\WebApiStudy\wwwroot\ch08\answers\stock.js
// 练习 1：库存 0 加 empty，1～4 加 low，5 及以上两个都不加
document.querySelector('#check').addEventListener('click', () => {
  for (const row of document.querySelectorAll('tbody tr')) {
    const stock = Number(row.querySelector('.stock').textContent);
    row.classList.toggle('empty', stock === 0);
    row.classList.toggle('low', stock > 0 && stock < 5);
  }
});

// 练习 2：只看库存不足。没有 low 也没有 empty 的行隐藏；再点一次全部显示
let onlyLow = false;
document.querySelector('#onlyLow').addEventListener('click', () => {
  onlyLow = !onlyLow;
  for (const row of document.querySelectorAll('tbody tr')) {
    const isLow = row.classList.contains('low') || row.classList.contains('empty');
    row.hidden = onlyLow && !isLow;
  }
});
