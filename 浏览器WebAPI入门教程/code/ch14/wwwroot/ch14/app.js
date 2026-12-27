// D:\webapi-study\WebApiStudy\wwwroot\ch14\app.js
const keyword = document.querySelector('#keyword');
const category = document.querySelector('#category');
const onSale = document.querySelector('#onSale');
const price = document.querySelector('#price');
const priceError = document.querySelector('#priceError');
const log = document.querySelector('#log');

// 把发生的事件记到页面上，方便观察顺序
function record(text) {
  const li = document.createElement('li');
  li.textContent = text;
  log.append(li);
}

// 1. input：内容每变一次就触发；change：改完才触发
keyword.addEventListener('input', () => record('名称 input：' + keyword.value));
keyword.addEventListener('change', () => record('名称 change：' + keyword.value));
category.addEventListener('change', () => record('分类 change：' + (category.value || '全部')));
onSale.addEventListener('change', () => record('只看在售 change：' + onSale.checked));

// 2. keydown：按下键盘时触发，event.key 是按下的键
keyword.addEventListener('keydown', (event) => {
  // 中文输入法正在选字时按回车，是确认输入的文字，不是要查询
  if (event.isComposing) {
    return;
  }
  if (event.key === 'Enter') {
    record('按了回车，查询：' + keyword.value);
  } else if (event.key === 'Escape') {
    keyword.value = '';
    record('按了 Esc，已清空');
  }
});

// 3. focus / blur：获得焦点 / 失去焦点
price.addEventListener('focus', () => {
  price.classList.add('editing');
  priceError.textContent = '';
});
price.addEventListener('blur', () => {
  price.classList.remove('editing');
  // 离开输入框时检查：空着不提示，填了就必须大于 0
  if (price.value !== '' && Number(price.value) <= 0) {
    priceError.textContent = '报价必须大于 0';
  }
});
