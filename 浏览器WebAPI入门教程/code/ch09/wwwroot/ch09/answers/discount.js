// D:\webapi-study\WebApiStudy\wwwroot\ch09\answers\discount.js
// 练习 1：计算用 data-price 里的原始数字，显示用 toLocaleString 加上千分位逗号
document.querySelector('#discount').addEventListener('click', () => {
  for (const cell of document.querySelectorAll('.price')) {
    const price = Math.round(Number(cell.dataset.price) * 0.9);
    // dataset 的值都是字符串，写进去的数字也会被转成字符串
    cell.dataset.price = price;
    cell.textContent = price.toLocaleString('zh-CN');
  }
});

// 练习 2：用 DOM 属性 disabled 锁定 / 解锁输入框
const remark = document.querySelector('#remark');
const lockBtn = document.querySelector('#lock');
lockBtn.addEventListener('click', () => {
  remark.disabled = !remark.disabled;
  lockBtn.textContent = remark.disabled ? '解锁' : '锁定';
});
