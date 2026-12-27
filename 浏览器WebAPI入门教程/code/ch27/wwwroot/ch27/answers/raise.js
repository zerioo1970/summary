// D:\webapi-study\WebApiStudy\wwwroot\ch27\answers\raise.js
const list = document.querySelector('#list');
const message = document.querySelector('#message');
let products = [];

async function load() {
  const response = await fetch('/api/products');
  products = await response.json();
  list.replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.dataset.id = p.id;
    const btn = document.createElement('button');
    btn.textContent = '涨价 5%';
    li.append(p.name + '：' + p.price + ' 元 ', btn);
    return li;
  }));
}

// 练习 1：PUT 要发完整的产品数据，只改价格，其余字段原样带上
list.addEventListener('click', async (event) => {
  const btn = event.target.closest('button');
  if (btn === null) {
    return;
  }
  const product = products.find((p) => p.id === Number(btn.closest('li').dataset.id));
  // 练习 2：请求期间禁用按钮并提示，防止连点发出多次涨价
  btn.disabled = true;
  btn.textContent = '涨价中……';
  const response = await fetch('/api/products/' + product.id, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ ...product, price: Math.round(product.price * 1.05) }),
  });
  if (!response.ok) {
    message.textContent = '涨价失败，状态码 ' + response.status;
    btn.disabled = false;
    btn.textContent = '涨价 5%';
    return;
  }
  const saved = await response.json();
  message.textContent = saved.name + ' 已涨价到 ' + saved.price + ' 元';
  await load();
});

load();
