// D:\webapi-study\WebApiStudy\wwwroot\ch27\app.js
const form = document.querySelector('#edit');
const tbody = document.querySelector('#rows');
const message = document.querySelector('#message');
let products = [];
let editingId = null;          // null 表示新增；有值表示正在修改这个 id 的产品

// ---------- 读取列表 ----------
async function load() {
  const response = await fetch('/api/products');
  products = await response.json();
  tbody.replaceChildren(...products.map((p) => {
    const tr = document.createElement('tr');
    tr.dataset.id = p.id;
    for (const text of [p.code, p.name, p.category, p.price]) {
      const td = document.createElement('td');
      td.textContent = text;
      tr.append(td);
    }
    const td = document.createElement('td');
    const editBtn = document.createElement('button');
    editBtn.textContent = '修改';
    editBtn.dataset.action = 'edit';
    const deleteBtn = document.createElement('button');
    deleteBtn.textContent = '删除';
    deleteBtn.dataset.action = 'delete';
    td.append(editBtn, ' ', deleteBtn);
    tr.append(td);
    return tr;
  }));
}

// ---------- 显示后端返回的校验错误 ----------
function showErrors(errors) {
  for (const span of form.querySelectorAll('.error')) {
    // errors 形如 { name: ['名称必填'], price: ['价格必须大于 0'] }；没有这个字段的就清空
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
}

function resetForm() {
  editingId = null;
  form.reset();
  showErrors({});
  document.querySelector('#formTitle').textContent = '新增产品';
}

// ---------- 新增 / 修改：把表单数据以 JSON 放进请求体 ----------
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(form));
  // 价格要发数字；没填时发 null，让后端返回“价格必须大于 0”
  const body = { ...data, price: data.price === '' ? null : Number(data.price) };

  const isEdit = editingId !== null;
  const response = await fetch(isEdit ? '/api/products/' + editingId : '/api/products', {
    method: isEdit ? 'PUT' : 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  });

  if (response.status === 400) {
    // 校验失败：响应体是 { title, status, errors: { 字段: [错误] } }
    const problem = await response.json();
    showErrors(problem.errors);
    message.textContent = '请按提示修改';
    return;
  }
  if (!response.ok) {
    message.textContent = '保存失败，状态码 ' + response.status;
    return;
  }

  const saved = await response.json();
  message.textContent = (isEdit ? '已修改：' : '已新增：') + saved.name + '（id ' + saved.id + '）';
  resetForm();
  await load();
});

document.querySelector('#cancel').addEventListener('click', resetForm);

// ---------- 修改、删除按钮：事件委托 ----------
tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);

  if (btn.dataset.action === 'edit') {
    // 把这一行的数据填进表单，进入修改状态
    editingId = id;
    for (const name of ['code', 'name', 'category', 'price']) {
      form.elements[name].value = product[name];
    }
    showErrors({});
    document.querySelector('#formTitle').textContent = '修改产品 ' + product.code;
    return;
  }

  if (!confirm('确定删除 ' + product.name + ' 吗？')) {
    return;
  }
  const response = await fetch('/api/products/' + id, { method: 'DELETE' });
  // 删除成功是 204，没有响应体，不要调用 response.json()
  if (response.status === 204) {
    message.textContent = '已删除：' + product.name;
    await load();
  } else {
    message.textContent = '删除失败，状态码 ' + response.status;
  }
});

load();
