// D:\webapi-study\WebApiStudy\wwwroot\ch20\app.js
const log = document.querySelector('#log');
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 1. setInterval：每 1000 毫秒运行一次，更新时钟
const clock = document.querySelector('#clock');
function showTime() {
  clock.textContent = new Date().toLocaleTimeString('zh-CN');
}
showTime();
setInterval(showTime, 1000);

// 2. setTimeout：3 秒后自动隐藏提示。再次点击时先取消上一次的定时器
const toast = document.querySelector('#toast');
let toastTimer = null;
document.querySelector('#save').addEventListener('click', () => {
  toast.hidden = false;
  clearTimeout(toastTimer);                 // 没有定时器时传 null 也不会报错
  toastTimer = setTimeout(() => {
    toast.hidden = true;
  }, 3000);
});

// 3. 倒计时：按钮先禁用，避免倒计时期间被再次点击、启动第二个 setInterval
const codeBtn = document.querySelector('#code');
codeBtn.addEventListener('click', () => {
  let seconds = 5;
  codeBtn.disabled = true;
  codeBtn.textContent = seconds + ' 秒后可重新获取';
  const timer = setInterval(() => {
    seconds = seconds - 1;
    if (seconds === 0) {
      clearInterval(timer);                 // 倒计时结束，停掉定时器
      codeBtn.disabled = false;
      codeBtn.textContent = '获取验证码';
    } else {
      codeBtn.textContent = seconds + ' 秒后可重新获取';
    }
  }, 1000);
});

// 4. 运行顺序：setTimeout 0 也要等当前代码全部运行完
document.querySelector('#order').addEventListener('click', () => {
  log.replaceChildren();
  record('A：点击处理开始');
  setTimeout(() => record('C：setTimeout 0 的回调'), 0);
  record('B：点击处理结束');
});

// 5. 一直在运行的代码会让页面卡住：时钟停走，点击也没有反应
document.querySelector('#busy').addEventListener('click', () => {
  const start = Date.now();
  while (Date.now() - start < 2000) {
    // 什么都不做，只是占着不放
  }
  record('忙完了，用时 ' + (Date.now() - start) + ' 毫秒');
});
