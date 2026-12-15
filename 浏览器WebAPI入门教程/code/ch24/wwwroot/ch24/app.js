// D:\webapi-study\WebApiStudy\wwwroot\ch24\app.js
const status = document.querySelector('#status');
const tbody = document.querySelector('#rows');

function createRow(product) {
  const tr = document.createElement('tr');
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }
  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  tr.append(priceCell);
  return tr;
}

async function loadProducts() {
  status.textContent = '加载中……';

  // 第 1 次 await：等响应头回来，拿到 Response 对象（这时响应体可能还没下载完）
  const response = await fetch('/api/products');
  console.log('状态码：', response.status, response.ok);
  console.log('Content-Type：', response.headers.get('Content-Type'));

  // 第 2 次 await：等响应体下载完，并按 JSON 解析成 JS 的数组
  const products = await response.json();
  console.log('拿到的数据：', products);

  tbody.replaceChildren(...products.map((p) => createRow(p)));
  status.textContent = '共 ' + products.length + ' 种产品';
}

loadProducts();
