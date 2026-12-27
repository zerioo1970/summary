// D:\webapi-study\WebApiStudy\wwwroot\ch12\app.js

// 1. 数据：页面上显示的一切都来自这个数组。改页面 = 改数组 + 调用 render
const products = [
  { id: 1, code: 'P001', name: '探头 A', category: '探头', price: 3800 },
  { id: 2, code: 'H001', name: '主机 B', category: '主机', price: 52000 },
  { id: 3, code: 'C001', name: '耗材 C', category: '耗材', price: 120 },
];
let nextId = 4;

const tbody = document.querySelector('#rows');
const summary = document.querySelector('#summary');

// 2. 一个产品 → 一行 tr（和第 10 章的 createRow 一样，只是参数换成整个产品对象）
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;

  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }

  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  tr.append(priceCell);

  const deleteBtn = document.createElement('button');
  deleteBtn.textContent = '删除';
  deleteBtn.addEventListener('click', () => {
    // 删的是数据，不是直接删这一行；删完重新生成整个表格
    const index = products.findIndex((p) => p.id === product.id);
    products.splice(index, 1);
    render();
  });
  const actionCell = document.createElement('td');
  actionCell.append(deleteBtn);
  tr.append(actionCell);

  return tr;
}

// 3. render：按当前数据整块重新生成表格和汇总
function render() {
  const rows = products.map((product) => createRow(product));
  tbody.replaceChildren(...rows);

  let total = 0;
  for (const product of products) {
    total = total + product.price;
  }
  summary.textContent = '共 ' + products.length + ' 种，价格合计 ' + total.toLocaleString('zh-CN') + ' 元';
}

document.querySelector('#add').addEventListener('click', () => {
  products.push({
    id: nextId,
    code: 'N' + String(nextId).padStart(3, '0'),
    name: document.querySelector('#name').value,
    category: document.querySelector('#category').value,
    price: Number(document.querySelector('#price').value),
  });
  nextId = nextId + 1;
  render();
});

document.querySelector('#raise').addEventListener('click', () => {
  for (const product of products) {
    product.price = Math.round(product.price * 1.05);
  }
  render();
});

document.querySelector('#sort').addEventListener('click', () => {
  // sort 会直接改变数组的顺序；比较函数返回负数表示 a 排在 b 前面
  products.sort((a, b) => a.price - b.price);
  render();
});

render();
