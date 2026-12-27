// D:\webapi-study\WebApiStudy\wwwroot\ch10\app.js
const nameInput = document.querySelector('#name');
const priceInput = document.querySelector('#price');
const tbody = document.querySelector('#rows');

// 建一行：<tr><td>名称</td><td>单价</td><td><button>删除</button></td></tr>
function createRow(name, price) {
  const tr = document.createElement('tr');

  const nameCell = document.createElement('td');
  nameCell.textContent = name;          // 用户输入用 textContent 填，不会有 XSS

  const priceCell = document.createElement('td');
  priceCell.textContent = price;

  const deleteBtn = document.createElement('button');
  deleteBtn.textContent = '删除';
  deleteBtn.addEventListener('click', () => {
    tr.remove();                        // 把整行从页面上去掉
  });

  const actionCell = document.createElement('td');
  actionCell.append(deleteBtn);

  tr.append(nameCell, priceCell, actionCell);   // append 可以一次放多个
  return tr;                                    // 此时这一行还不在页面上
}

document.querySelector('#add').addEventListener('click', () => {
  const tr = createRow(nameInput.value, priceInput.value);
  tbody.append(tr);                     // 放进 tbody 的最后，页面上才出现
});

document.querySelector('#clear').addEventListener('click', () => {
  tbody.replaceChildren();              // 不传参数：清空 tbody 里的全部内容
});
