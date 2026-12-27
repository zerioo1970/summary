// D:\webapi-study\WebApiStudy\wwwroot\ch34\app.js
import { api } from '/js/api.js';

const message = document.querySelector('#message');
function showCookie() {
  // document.cookie 读出的是一个字符串：所有 JS 能看到的 cookie，用“; ”隔开
  document.querySelector('#cookie').textContent = document.cookie === '' ? '（空）' : document.cookie;
}

// 1. JS 写 cookie：每次赋值只写一个；max-age 是保存的秒数，path=/ 表示整个网站都能用
document.querySelector('#setTheme').addEventListener('click', () => {
  document.cookie = 'theme=dark; max-age=' + 7 * 24 * 3600 + '; path=/';
  showCookie();
});
// 删除：写一个 max-age=0 的同名 cookie
document.querySelector('#delTheme').addEventListener('click', () => {
  document.cookie = 'theme=; max-age=0; path=/';
  showCookie();
});

// 2. 登录：后端在响应里写 HttpOnly 的 session cookie
document.querySelector('#login').addEventListener('submit', async (event) => {
  event.preventDefault();
  try {
    const result = await api('/api/login', { method: 'POST', body: Object.fromEntries(new FormData(event.target)) });
    message.textContent = '登录成功：' + result.user;
  } catch (error) {
    message.textContent = '登录失败：' + (error.errors.password ?? [error.message]).join('');
  }
  showCookie();
});

// 3. 之后的请求，浏览器自动带上 cookie，前端什么都不用做
document.querySelector('#me').addEventListener('click', async () => {
  try {
    const me = await api('/api/me');
    message.textContent = '当前用户：' + me.user + '；后端收到的 Cookie 请求头：' + me.cookieHeader;
  } catch (error) {
    message.textContent = '未登录（状态码 ' + error.status + '）';
  }
});

document.querySelector('#logout').addEventListener('click', async () => {
  try {
    await api('/api/logout', { method: 'POST' });
    message.textContent = '已退出';
  } catch {
    message.textContent = '本来就没有登录';
  }
  showCookie();
});

showCookie();
