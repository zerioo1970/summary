// D:\webapi-study\WebApiStudy\wwwroot\ch13\answers\confirm.js
const submitBtn = document.querySelector('#submit');
const lockBtn = document.querySelector('#lock');
const message = document.querySelector('#message');

// 练习 1：Shift + 点击是“加急提交”，普通点击是“普通提交”
function handleSubmit(event) {
  if (event.shiftKey) {
    message.textContent = '已加急提交';
  } else {
    message.textContent = '已普通提交';
  }
}
submitBtn.addEventListener('click', handleSubmit);

// 练习 2：锁定 / 解锁。用变量记住当前状态，锁定时取消监听，解锁时重新添加
let locked = false;
lockBtn.addEventListener('click', () => {
  if (locked) {
    submitBtn.addEventListener('click', handleSubmit);
    lockBtn.textContent = '锁定提交';
  } else {
    submitBtn.removeEventListener('click', handleSubmit);
    lockBtn.textContent = '解锁提交';
    message.textContent = '';
  }
  locked = !locked;
});
