// D:\webapi-study\WebApiStudy\wwwroot\ch34\answers\welcome.js
import { api } from '/js/api.js';

// 练习 1：打开页面就问后端“我是谁”，401 表示没登录
try {
  const me = await api('/api/me');
  document.querySelector('#welcome').textContent = '欢迎你，' + me.user;
} catch (error) {
  document.querySelector('#welcome').textContent = error.status === 401 ? '你还没有登录' : error.message;
}

// 练习 2：从 document.cookie 这个字符串里取出某一个 cookie 的值
function getCookie(name) {
  for (const part of document.cookie.split('; ')) {
    const [key, value] = part.split('=');
    if (key === name) {
      return value;
    }
  }
  return null;
}
document.querySelector('#theme').textContent = 'theme = ' + getCookie('theme') + '，session = ' + getCookie('session');
