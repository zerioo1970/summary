// D:\webapi-study\WebApiStudy\wwwroot\ch30\app.js
// 接口固定写 5080 端口的完整地址；页面用 5080 打开是同源，用 5081 打开就是跨域
const API = 'http://localhost:5080';
const message = document.querySelector('#message');
document.querySelector('#origin').textContent = location.origin;

document.querySelector('#get').addEventListener('click', async () => {
  try {
    const response = await fetch(API + '/api/products');
    const products = await response.json();
    message.textContent = 'GET 成功：' + products.length + ' 条';
  } catch (error) {
    message.textContent = 'GET 失败：' + error.name + '：' + error.message;
  }
});

document.querySelector('#post').addEventListener('click', async () => {
  try {
    const response = await fetch(API + '/api/products', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ code: 'X001', name: '跨域新增', category: '测试', price: 1 }),
    });
    message.textContent = 'POST 成功：状态码 ' + response.status;
  } catch (error) {
    message.textContent = 'POST 失败：' + error.name + '：' + error.message;
  }
});
