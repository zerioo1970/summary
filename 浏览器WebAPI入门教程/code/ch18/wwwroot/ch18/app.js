// D:\webapi-study\WebApiStudy\wwwroot\ch18\app.js
const form = document.querySelector('#apply');
const output = document.querySelector('#output');

form.addEventListener('submit', (event) => {
  event.preventDefault();

  // 1. form.elements：按 name 取到某一个控件
  console.log('申请价输入框：', form.elements.price.value);

  // 2. FormData：一次读出整个表单，键是 name，值都是字符串
  const data = new FormData(form);
  console.log('product =', data.get('product'));
  console.log('urgent =', data.get('urgent'));          // 没勾选时是 null
  console.log('docs =', data.getAll('docs'));           // 同名的多个值用 getAll

  // 转成普通对象，方便查看和后面发给后端；同名多值只会留下最后一个
  const values = Object.fromEntries(data);
  output.textContent = JSON.stringify(values, null, 2);
});
