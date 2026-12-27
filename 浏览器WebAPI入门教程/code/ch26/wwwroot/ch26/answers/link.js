// D:\webapi-study\WebApiStudy\wwwroot\ch26\answers\link.js
// 练习 1：每个分类一个按钮，点击时用 URLSearchParams 拼出 category 条件查询
const categories = ['探头', '主机', '附件'];
const list = document.querySelector('#list');

async function load(category) {
  const params = new URLSearchParams({ category: category });
  const response = await fetch('/api/products?' + params);
  const products = await response.json();
  list.replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));

  // 练习 2：同样的条件再加上 format=xlsx，显示成一个完整地址
  const url = new URL('/api/export', location.origin);
  url.searchParams.set('category', category);
  url.searchParams.set('format', 'xlsx');
  document.querySelector('#export').textContent = url.href;
}

const box = document.querySelector('#categories');
for (const name of categories) {
  const btn = document.createElement('button');
  btn.textContent = name;
  btn.addEventListener('click', () => load(name));
  box.append(btn, ' ');
}
