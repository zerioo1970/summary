// D:\webapi-study\WebApiStudy\wwwroot\ch12\answers\filter.js
const products = [
  { id: 1, name: '探头 A', category: '探头', price: 3800 },
  { id: 2, name: '主机 B', category: '主机', price: 52000 },
  { id: 3, name: '探头 D', category: '探头', price: 6500 },
];

// 筛选条件也是数据：'' 表示全部
let category = '';

const tbody = document.querySelector('#rows');

function createRow(product) {
  const tr = document.createElement('tr');
  for (const text of [product.name, product.category, product.price.toLocaleString('zh-CN')]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }

  // 练习 2：单行涨价，改的是这个产品对象本身
  const raiseBtn = document.createElement('button');
  raiseBtn.textContent = '涨价 10%';
  raiseBtn.addEventListener('click', () => {
    product.price = Math.round(product.price * 1.1);
    render();
  });
  const td = document.createElement('td');
  td.append(raiseBtn);
  tr.append(td);
  return tr;
}

function render() {
  // 练习 1：筛选只影响“显示哪些”，不删除数组里的数据
  const visible = category === '' ? products : products.filter((p) => p.category === category);
  tbody.replaceChildren(...visible.map((p) => createRow(p)));
  document.querySelector('#summary').textContent = '显示 ' + visible.length + ' / 共 ' + products.length + ' 种';
}

document.querySelector('#onlyProbe').addEventListener('click', () => {
  category = '探头';
  render();
});
document.querySelector('#showAll').addEventListener('click', () => {
  category = '';
  render();
});

render();
