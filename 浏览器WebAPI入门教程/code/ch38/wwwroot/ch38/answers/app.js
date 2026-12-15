// D:\webapi-study\WebApiStudy\wwwroot\ch38\answers\app.js
// 练习答案：在 ch38/app.js 的基础上改了 3 处，都用“练习”注释标出
import { api } from '/js/api.js';
import { highlight, summarize } from './highlight.js';    // 练习：导入两个函数

const form = document.querySelector('#search');
const table = document.querySelector('table');
const tbody = document.querySelector('#rows');
const status = document.querySelector('#status');
const errorBox = document.querySelector('#error');
const names = ['keyword', 'category', 'minPrice'];

// ---------- 网址 ↔ 表单（第 37 章） ----------
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    form.elements[name].value = params.get(name) ?? '';
  }
}

function urlFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = form.elements[name].value.trim();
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

// ---------- 渲染（第 10、12 章） ----------
function createRow(product) {
  const tr = document.createElement('tr');
  tr.dataset.id = product.id;
  for (const text of [product.code, product.name, product.category]) {
    const td = document.createElement('td');
    td.textContent = text;            // 后端数据一律用 textContent（第 7 章）
    tr.append(td);
  }
  // 练习 1：名称列换成带高亮的版本
  const keyword = new URLSearchParams(location.search).get('keyword') ?? '';
  tr.children[1].replaceChildren(highlight(product.name, keyword));
  const price = document.createElement('td');
  price.className = 'num';
  price.textContent = product.price.toLocaleString('zh-CN');
  tr.append(price);
  return tr;
}

function renderRows(products) {
  if (products.length === 0) {
    const tr = document.createElement('tr');
    const td = document.createElement('td');
    td.colSpan = 4;
    td.className = 'empty';
    td.textContent = '没有符合条件的产品';
    tr.append(td);
    tbody.replaceChildren(tr);
    return;
  }
  tbody.replaceChildren(...products.map(createRow));
}

// ---------- 加载（第 24、25、29、31 章） ----------
let controller = null;
async function load() {
  controller?.abort();                       // 新的查询开始，旧的不要了
  controller = new AbortController();
  table.classList.add('loading');
  errorBox.hidden = true;
  status.textContent = '加载中……';
  try {
    const products = await api('/api/products' + location.search, { signal: controller.signal });
    renderRows(products);
    status.textContent = summarize(products);              // 练习 2
  } catch (error) {
    if (error.name === 'AbortError') {
      return;                                // 被新查询取代了，什么都不做
    }
    status.textContent = '';
    document.querySelector('#errorText').textContent = '加载失败：' + error.message;
    errorBox.hidden = false;
  } finally {
    // 被取消时新的查询还在进行，不要去掉 loading
    if (!controller.signal.aborted) {
      table.classList.remove('loading');
    }
  }
}

// ---------- 事件（第 14、17、22、36 章） ----------
form.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});
form.elements.category.addEventListener('change', () => updateUrl('push'));

let timer = null;
form.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});

document.querySelector('#clear').addEventListener('click', () => {
  form.reset();
  updateUrl('push');
});
document.querySelector('#retry').addEventListener('click', load);

window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
