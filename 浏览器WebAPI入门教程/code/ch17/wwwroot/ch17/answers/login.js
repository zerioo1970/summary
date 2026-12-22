// D:\webapi-study\WebApiStudy\wwwroot\ch17\answers\login.js
const form = document.querySelector('#login');
const user = document.querySelector('#user');
const password = document.querySelector('#password');
const message = document.querySelector('#message');

// 练习 1：点按钮和按回车都走 submit，在这里统一处理，并阻止页面跳转
form.addEventListener('submit', (event) => {
  event.preventDefault();
  if (user.value.trim() === '' || password.value === '') {
    message.textContent = '请填写工号和密码';
    return;
  }
  message.textContent = '正在登录：' + user.value.trim();
});

// “显示密码”是 type="button"，不会提交表单
document.querySelector('#show').addEventListener('click', () => {
  password.type = password.type === 'password' ? 'text' : 'password';
});

// 练习 2：忘记密码不跳转，显示联系方式
document.querySelector('#forgot').addEventListener('click', (event) => {
  event.preventDefault();
  message.textContent = '请联系信息部：分机 8001';
});
