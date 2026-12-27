// D:\webapi-study\WebApiStudy\wwwroot\ch22\app.js
import { queryProducts, callCount } from './fake-api.js';

const keyword = document.querySelector('#keyword');
const status = document.querySelector('#status');
const list = document.querySelector('#list');

async function search() {
  status.textContent = '查询中……';
  const rows = await queryProducts(keyword.value.trim());
  list.replaceChildren(...rows.map((row) => {
    const li = document.createElement('li');
    li.textContent = row.name + '：' + row.price + ' 元';
    return li;
  }));
  status.textContent = '找到 ' + rows.length + ' 条';
  // callCount 是从模块里 import 进来的，模块里的值变了，这里读到的也跟着变
  document.querySelector('#count').textContent = callCount;
}

// 防抖：每次输入都“重新开始倒计时”，停止输入 300 毫秒后才真正查询
let timer = null;
keyword.addEventListener('input', () => {
  clearTimeout(timer);
  status.textContent = '输入中……';
  timer = setTimeout(search, 300);
});

search();
