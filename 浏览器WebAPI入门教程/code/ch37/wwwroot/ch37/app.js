// D:\webapi-study\WebApiStudy\wwwroot\ch37\app.js
import { api } from '/js/api.js';

const form = document.querySelector('#search');
const status = document.querySelector('#status');
const list = document.querySelector('#list');
const names = ['keyword', 'category', 'minPrice'];

// 网址 → 表单：打开页面、后退前进时用
function fillFormFromUrl() {
  const params = new URLSearchParams(location.search);
  for (const name of names) {
    form.elements[name].value = params.get(name) ?? '';
  }
}

// 表单 → 查询字符串：空的条件不放进去
function paramsFromForm() {
  const params = new URLSearchParams();
  for (const name of names) {
    const value = form.elements[name].value.trim();
    if (value !== '') {
      params.set(name, value);
    }
  }
  return params;
}

// 按网址里的条件查询。查询条件只从网址读，网址是唯一的“数据来源”
let controller = null;
async function load() {
  controller?.abort();
  controller = new AbortController();
  status.textContent = '查询中……';
  try {
    const products = await api('/api/products' + location.search, { signal: controller.signal });
    list.replaceChildren(...products.map((p) => {
      const li = document.createElement('li');
      li.textContent = p.name + '：' + p.price + ' 元';
      return li;
    }));
    status.textContent = '共 ' + products.length + ' 条';
  } catch (error) {
    if (error.name !== 'AbortError') {
      status.textContent = error.message;
    }
  }
}

// 改网址：点“查询”时 push（可以后退回上一次查询），边输入边查时 replace（不产生一大串历史记录）
function updateUrl(mode) {
  const query = paramsFromForm().toString();
  const url = location.pathname + (query === '' ? '' : '?' + query);
  if (url === location.pathname + location.search) {
    return;                                          // 条件没变，不重复记录
  }
  if (mode === 'push') {
    history.pushState(null, '', url);
  } else {
    history.replaceState(null, '', url);
  }
  load();
}

form.addEventListener('submit', (event) => {
  event.preventDefault();
  updateUrl('push');
});

// 名称框边输入边查询：防抖 300 毫秒（第 22 章）
let timer = null;
form.elements.keyword.addEventListener('input', () => {
  clearTimeout(timer);
  timer = setTimeout(() => updateUrl('replace'), 300);
});

// 后退 / 前进：网址变回去了，表单和结果跟着变回去
window.addEventListener('popstate', () => {
  fillFormFromUrl();
  load();
});

fillFormFromUrl();
load();
