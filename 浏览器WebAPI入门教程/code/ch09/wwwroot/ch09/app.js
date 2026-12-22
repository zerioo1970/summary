// D:\webapi-study\WebApiStudy\wwwroot\ch09\app.js
const link = document.querySelector('#detail');
const priceInput = document.querySelector('#price');
const onSale = document.querySelector('#onSale');
const saveBtn = document.querySelector('#save');

document.querySelector('#read').addEventListener('click', () => {
  // 1. 同一个 href：HTML 属性是原样的文字，DOM 属性是算好的完整地址
  console.log('HTML 属性 href：', link.getAttribute('href'));
  console.log('DOM 属性 href：', link.href);

  // 2. value：HTML 属性是页面打开时的初始值，DOM 属性是输入框现在的值
  console.log('HTML 属性 value：', priceInput.getAttribute('value'));
  console.log('DOM 属性 value：', priceInput.value);

  // checked 也一样
  console.log('HTML 属性 checked：', onSale.getAttribute('checked'));
  console.log('DOM 属性 checked：', onSale.checked);

  // 3. dataset：读 data- 开头的自定义属性，名字去掉 data-，横线后面的字母变大写
  console.log('dataset.code：', saveBtn.dataset.code);
  console.log('dataset.productId：', saveBtn.dataset.productId, typeof saveBtn.dataset.productId);
});
