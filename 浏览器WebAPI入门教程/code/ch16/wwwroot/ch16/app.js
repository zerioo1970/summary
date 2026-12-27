// D:\webapi-study\WebApiStudy\wwwroot\ch16\app.js
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '耗材 C', price: 120 },
];
let nextId = 4;

const tbody = document.querySelector('#rows');
const message = document.querySelector('#message');

// 建按钮：data-action 写明这个按钮要做什么，监听函数里靠它区分
function createButton(text, action) {
  const btn = document.createElement('button');
  btn.textContent = text;
  btn.dataset.action = action;
  return btn;
}

// 建行时只放数据和按钮，不再给按钮登记监听
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;

  const nameCell = document.createElement('td');
  nameCell.textContent = product.name;
  const priceCell = document.createElement('td');
  priceCell.className = 'num';
  priceCell.textContent = product.price.toLocaleString('zh-CN');
  const actionCell = document.createElement('td');
  actionCell.append(createButton('涨价 10%', 'raise'), ' ', createButton('删除', 'delete'));

  tr.append(nameCell, priceCell, actionCell);
  return tr;
}

function render() {
  tbody.replaceChildren(...products.map((p) => createRow(p)));
}

// 整个表格只登记这一个监听：点击从按钮冒泡到 tbody，在这里统一处理
tbody.addEventListener('click', (event) => {
  // 1. 从实际点到的元素往上找带 data-action 的按钮；点在空白处时找不到，直接返回
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }

  // 2. 从按钮找到所在的行，再用行上的 data-id 找到数据。dataset 是字符串，要转成数字
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);

  // 3. 按 data-action 分别处理
  if (btn.dataset.action === 'raise') {
    product.price = Math.round(product.price * 1.1);
    message.textContent = product.name + ' 涨价到 ' + product.price;
  } else if (btn.dataset.action === 'delete') {
    products.splice(products.indexOf(product), 1);
    message.textContent = '已删除 ' + product.name;
  }
  render();
});

document.querySelector('#add').addEventListener('click', () => {
  products.push({
    id: nextId,
    name: document.querySelector('#name').value,
    price: Number(document.querySelector('#price').value),
  });
  nextId = nextId + 1;
  render();
});

render();
