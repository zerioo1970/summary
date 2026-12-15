// D:\webapi-study\WebApiStudy\wwwroot\ch13\app.js
const submitBtn = document.querySelector('#submit');
const countText = document.querySelector('#count');
const message = document.querySelector('#message');

// 1. 同一个按钮可以挂多个监听函数，点击时按添加顺序依次运行
submitBtn.addEventListener('click', (event) => {
  // 浏览器调用监听函数时，会传进来一个事件对象，里面是这次事件的信息
  console.log('事件类型：', event.type);
  console.log('点的是：', event.target.textContent);
  console.log('按住了 Ctrl：', event.ctrlKey);
});

// 2. 要取消的监听函数必须有名字，取消时传同一个函数
let count = 0;
function countClick() {
  count = count + 1;
  countText.textContent = '已点击 ' + count + ' 次';
}
submitBtn.addEventListener('click', countClick);

document.querySelector('#stop').addEventListener('click', () => {
  submitBtn.removeEventListener('click', countClick);
  message.textContent = '已停止计数';
});

// 3. once: true —— 运行一次后自动取消
document.querySelector('#coupon').addEventListener('click', () => {
  message.textContent = '领取成功：满 10000 减 500';
  console.log('优惠券已领取');
}, { once: true });
