// D:\webapi-study\WebApiStudy\wwwroot\ch26\app.js
const form = document.querySelector('#search');
const tbody = document.querySelector('#rows');

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = new FormData(form);

  // 1. URLSearchParams：键值对 → 查询字符串，特殊字符自动编码
  const params = new URLSearchParams();
  for (const [name, value] of data) {
    // 空的条件不放进地址，后端拿到的就是 null，表示不筛选
    if (value.trim() !== '') {
      params.set(name, value.trim());
    }
  }

  // 2. URL：把地址和查询字符串组合起来
  const url = new URL('/api/products', location.origin);
  url.search = params.toString();
  document.querySelector('#url').textContent = url.pathname + url.search;

  const response = await fetch(url);
  const products = await response.json();
  tbody.replaceChildren(...products.map((p) => {
    const tr = document.createElement('tr');
    for (const text of [p.code, p.name, p.category, p.price]) {
      const td = document.createElement('td');
      td.textContent = text;
      tr.append(td);
    }
    return tr;
  }));
});

// 打开页面时先查一次全部
form.requestSubmit();
