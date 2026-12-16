// D:\webapi-study\WebApiStudy\wwwroot\ch25\app.js
const message = document.querySelector('#message');

// 请求一个返回 JSON 的接口。两类错误都变成一个带中文说明的 Error 抛出去
async function getJson(url) {
  let response;
  try {
    // 第一类：网络错误。根本没拿到响应（网站没开、地址错、断网），fetch 的 Promise 失败
    response = await fetch(url);
  } catch (error) {
    console.error('网络错误原文：', error.name, error.message);
    throw new Error('网络连接失败，请检查网络或稍后再试');
  }

  // 第二类：HTTP 错误。拿到了响应，但状态码不是 2xx。fetch 不会自动报错，要自己判断
  if (!response.ok) {
    throw new Error('请求失败，状态码 ' + response.status);
  }

  return response.json();
}

document.querySelector('p').addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-url]');
  if (btn === null) {
    return;
  }
  message.className = '';
  message.textContent = '请求中……';
  try {
    const product = await getJson(btn.dataset.url);
    message.className = 'ok';
    message.textContent = '成功：' + product.name + '，' + product.price + ' 元';
  } catch (error) {
    message.className = 'error';
    message.textContent = error.message;
  }
});
