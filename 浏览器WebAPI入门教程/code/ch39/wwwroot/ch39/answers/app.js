// D:\webapi-study\WebApiStudy\wwwroot\ch39\answers\app.js
// 练习答案：在 ch39/app.js 的基础上改了 3 处，都用“练习”注释标出
import { api } from '/js/api.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

let products = [];          // 当前列表的数据，修改时从这里取出原值
let editingId = null;       // null：新增；数字：正在修改这个 id

// ---------- 查询（第 38 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function updateUrl(mode) {
  const url = urlFromForm();
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

function button(text, action) {
  const btn = document.createElement('button');
  btn.type = 'button';
  btn.textContent = text;
  btn.dataset.action = action;
  return btn;
}

function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;
    tr.append(td);
  }
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  const actions = document.createElement('td');
  actions.append(button('修改', 'edit'), ' ', button('复制', 'copy'), ' ', button('删除', 'delete'));   // 练习 1：多一个复制按钮
  tr.append(price, actions);
  return tr;
}

function renderRows() {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 5;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows();
    status.textContent = '共 ' + products.length + ' 种产品';
  } catch (error) {
    if (error.name === 'AbortError') {
      return;
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 新增 / 修改（第 18、27 章） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
  // 不属于某个字段的错误（网络错误、数据已被删除等）显示在保存按钮上方
  document.querySelector('#formError').textContent = formError;
}

function openEditor(product) {
  editingId = product?.id ?? null;
  editForm.reset();
  showErrors({});
  document.querySelector('#editTitle').textContent = product ? '修改产品 ' + product.code : '新增产品';
  if (product) {
    for (const name of ['code', 'name', 'category', 'price']) {
      editForm.elements[name].value = product[name];
    }
  }
  editForm.hidden = false;
  editForm.elements.code.focus();          // 打开后光标直接放在第一个输入框
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  // 浏览器校验（required、min）通过了才会走到这里（第 18 章）
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;                 // 防止连点提交两次
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    // 后端校验失败时逐项显示在字段旁边；其他错误显示在表单的错误提示里
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

// ---------- 修改 / 删除按钮：事件委托（第 16 章） ----------
tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button[data-action]');
  if (btn === null) {
    return;
  }
  const id = Number(btn.closest('tr').dataset.id);
  const product = products.find((p) => p.id === id);

  if (btn.dataset.action === 'edit') {
    openEditor(product);
    return;
  }

  // 练习 1：复制。用这个产品的数据填表单，但按“新增”保存，编码清空让用户重新填
  if (btn.dataset.action === 'copy') {
    openEditor(product);
    editingId = null;
    document.querySelector('#editTitle').textContent = '新增产品（复制自 ' + product.code + '）';
    editForm.elements.code.value = '';
    return;
  }

  if (!confirm('确定删除「' + product.name + '」吗？删除后不能恢复。')) {
    return;
  }
  btn.disabled = true;
  try {
    await api('/api/products/' + id, { method: 'DELETE' });
    message.textContent = '已删除：' + product.name;
  } catch (error) {
    // 404：别人已经删掉了，同样刷新列表
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();                         // 正在修改的产品被删了，关掉表单
  }
  await load();
});

// ---------- 查询相关的事件（第 38 章） ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
searchForm.elements.category.addEventListener('change', () => updateUrl('push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);
window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

// 练习 2：按 Esc 关闭编辑表单
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape' && !editForm.hidden) {
    closeEditor();
  }
});

fillFormFromUrl();
load();
