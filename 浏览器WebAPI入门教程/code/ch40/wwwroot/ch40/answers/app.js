// D:\webapi-study\WebApiStudy\wwwroot\ch40\answers\app.js
// 练习答案：在 ch40/app.js 的基础上，最后加了两段，都用“练习”注释标出
import { api } from '/js/api.js';
import { saveJson, loadJson } from '/js/storage.js';

const searchForm = document.querySelector('#search');
const editForm = document.querySelector('#edit');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const message = document.querySelector('#message');
const errorBox = document.querySelector('#error');
const pageSizeSelect = document.querySelector('#pageSize');
const names = ['keyword', 'category', 'minPrice'];

// 个人设置存在 localStorage，不放进网址（第 33、37 章）
const SETTINGS_KEY = 'ch40.settings';
const settings = loadJson(SETTINGS_KEY, { pageSize: 3, lastQuery: '' });

let products = [];
let editingId = null;
let pages = 1;

// ---------- 网址 ↔ 表单。网址里除了查询条件，还有页码 page ----------
function currentPage() {
  const page = Number(new URLSearchParams(location.search).get('page'));
  return Number.isInteger(page) && page >= 1 ? page : 1;
}

function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    searchForm.elements[name].value = params.get(name) ?? '';
  }
}

// 条件变了要回到第 1 页，所以默认不带页码；翻页时才传 page
function buildUrl(page) {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = searchForm.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  if (page > 1) {
    params.set('page', page);
  }
  const query = params.toString();
  return location.pathname + (query === '' ? '' : '?' + query);
}

function go(url, mode) {
  if (url === location.pathname + location.search) {
    return;
  }
  history[mode === 'push' ? 'pushState' : 'replaceState'](null, '', url);
  load();
}

// ---------- 渲染 ----------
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
  actions.append(button('修改', 'edit'), ' ', button('删除', 'delete'));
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

function renderPager(page, total) {
  pages = Math.max(Math.ceil(total / settings.pageSize), 1);
  document.querySelector('#page').textContent = page;
  document.querySelector('#pages').textContent = pages;
  document.querySelector('#total').textContent = total;
  document.querySelector('#prev').disabled = page <= 1;
  document.querySelector('#next').disabled = page >= pages;
}

// ---------- 加载：调用分页接口 ----------
let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';

  // 记住这次的查询条件（不含页码），下次打开页面时恢复
  const params = new URLSearchParams(location.search);
  params.delete('page');
  settings.lastQuery = params.toString();
  saveJson(SETTINGS_KEY, settings);

  const page = currentPage();
  params.set('page', page);
  params.set('pageSize', settings.pageSize);
  try {
    const result = await api('/api/products/paged?' + params, { signal: controller.signal });
    // 删除了最后一页的最后一条等情况：这一页已经没有数据了，退回到最后一页
    if (result.items.length === 0 && page > 1) {
      const last = Math.max(Math.ceil(result.total / settings.pageSize), 1);
      go(buildUrl(last), 'replace');
      return;
    }
    products = result.items;
    renderRows();
    renderPager(page, result.total);
    status.textContent = '';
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

// ---------- 新增 / 修改 / 删除（和第 39 章相同） ----------
function showErrors(errors, formError = '') {
  for (const span of editForm.querySelectorAll('.error[data-for]')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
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
  editForm.elements.code.focus();
}

function closeEditor() {
  editForm.hidden = true;
  editingId = null;
}

editForm.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(editForm));
  const body = { ...data, price: Number(data.price) };
  const saveBtn = document.querySelector('#save');
  saveBtn.disabled = true;
  try {
    const saved = editingId === null
      ? await api('/api/products', { method: 'POST', body: body })
      : await api('/api/products/' + editingId, { method: 'PUT', body: body });
    closeEditor();
    message.textContent = '已保存：' + saved.code + ' ' + saved.name;
    await load();
  } catch (error) {
    const hasFieldErrors = Object.keys(error.errors).length > 0;
    showErrors(error.errors, hasFieldErrors ? '' : error.message);
    message.textContent = '';
  } finally {
    saveBtn.disabled = false;
  }
});

document.querySelector('#add').addEventListener('click', () => openEditor(null));
document.querySelector('#cancel').addEventListener('click', closeEditor);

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
  if (!confirm('确定删除「' + product.name + '」吗？删除后不能恢复。')) {
    return;
  }
  btn.disabled = true;
  try {
    await api('/api/products/' + id, { method: 'DELETE' });
    message.textContent = '已删除：' + product.name;
  } catch (error) {
    message.textContent = error.status === 404 ? '「' + product.name + '」已被删除' : '删除失败：' + error.message;
  }
  if (editingId === id) {
    closeEditor();
  }
  await load();
});

// ---------- 查询、翻页、每页条数 ----------
searchForm.addEventListener('submit', (event) => {
  event.preventDefault();
  go(buildUrl(1), 'push');
});
searchForm.elements.category.addEventListener('change', () => go(buildUrl(1), 'push'));
let timer = null;
searchForm.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => go(buildUrl(1), 'replace'), 300);
});
document.querySelector('#clear').addEventListener('click', () => {
  searchForm.reset();
  go(buildUrl(1), 'push');
});
document.querySelector('#retry').addEventListener('click', load);

// 翻页：条件不变，只改页码
document.querySelector('#prev').addEventListener('click', () => go(buildUrl(currentPage() - 1), 'push'));
document.querySelector('#next').addEventListener('click', () => go(buildUrl(currentPage() + 1), 'push'));

// 每页条数：存进设置，回到第 1 页重新查
pageSizeSelect.value = settings.pageSize;
pageSizeSelect.addEventListener('change', () => {
  settings.pageSize = Number(pageSizeSelect.value);
  saveJson(SETTINGS_KEY, settings);
  const url = buildUrl(1);
  if (url === location.pathname + location.search) {
    load();                                  // 本来就在第 1 页，网址不变，直接重新查
  } else {
    go(url, 'replace');
  }
});

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

// 练习 1：跳到指定页。超出范围时限制在 1～总页数之间
document.querySelector('#go').addEventListener('click', () => {
  const target = Number(document.querySelector('#jump').value);
  if (!Number.isInteger(target)) {
    return;
  }
  go(buildUrl(Math.min(Math.max(target, 1), pages)), 'push');
});

// 练习 2：恢复默认设置。删掉 localStorage 里的设置，回到没有条件的第 1 页再重新加载页面
document.querySelector('#resetSettings').addEventListener('click', () => {
  localStorage.removeItem(SETTINGS_KEY);
  location.replace(location.pathname);
});

// ---------- 打开页面 ----------
// 网址里没有任何条件、上次有保存的条件时，恢复上次的条件（用 replace，不多一条历史记录）
if (location.search === '' && settings.lastQuery !== '') {
  history.replaceState(null, '', location.pathname + '?' + settings.lastQuery);
}
fillFormFromUrl();
load();
