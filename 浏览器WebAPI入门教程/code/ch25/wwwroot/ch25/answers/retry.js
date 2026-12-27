// D:\webapi-study\WebApiStudy\wwwroot\ch25\answers\retry.js
const message = document.querySelector('#message');
const retryBtn = document.querySelector('#retry');

// 练习 1：按状态码给出不同的提示
function describe(status) {
  if (status === 404) {
    return '找不到这个产品，可能已被删除';
  }
  if (status >= 500) {
    return '服务器出错了，请稍后重试';
  }
  return '请求失败，状态码 ' + status;
}

async function show() {
  retryBtn.hidden = true;
  message.textContent = '请求中……';
  const id = document.querySelector('#id').value;
  let response;
  try {
    response = await fetch('/api/products/' + id);
  } catch {
    // 练习 2：网络错误时显示“重试”按钮
    message.textContent = '网络连接失败';
    retryBtn.hidden = false;
    return;
  }
  if (!response.ok) {
    message.textContent = describe(response.status);
    // 服务器出错也可能是暂时的，同样允许重试
    retryBtn.hidden = response.status < 500;
    return;
  }
  const product = await response.json();
  message.textContent = product.name + '：' + product.price + ' 元';
}

document.querySelector('#show').addEventListener('click', show);
retryBtn.addEventListener('click', show);
