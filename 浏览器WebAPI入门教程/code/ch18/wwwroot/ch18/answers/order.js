// D:\webapi-study\WebApiStudy\wwwroot\ch18\answers\order.js
const form = document.querySelector('#order');
const message = document.querySelector('#message');

form.addEventListener('submit', (event) => {
  event.preventDefault();

  // 练习 1：只有浏览器校验全部通过时，submit 事件才会触发，所以这里拿到的都是合格的值
  const data = Object.fromEntries(new FormData(form));
  const qty = Number(data.qty);

  // 练习 2：浏览器管不到的业务规则，自己判断：交货日期不能早于今天
  // 用本地日期拼出 yyyy-mm-dd，和日期输入框的 value 格式相同，可以直接按字符串比较
  const now = new Date();
  const today = now.getFullYear() + '-' + String(now.getMonth() + 1).padStart(2, '0') + '-' + String(now.getDate()).padStart(2, '0');
  const dateInput = form.elements.date;
  if (data.date < today) {
    dateInput.setCustomValidity('交货日期不能早于今天');
    dateInput.reportValidity();
    return;
  }

  message.textContent = data.hospital + ' 订 ' + qty + ' 台，' + data.date + ' 交货';
});

// 用户改了日期，就清掉上次的自定义错误，否则这个输入框会一直处于“无效”状态
form.elements.date.addEventListener('input', () => {
  form.elements.date.setCustomValidity('');
});
