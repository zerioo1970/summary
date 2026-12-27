// D:\webapi-study\WebApiStudy\wwwroot\ch33\app.js
import { api } from '/js/api.js';
import { saveJson, loadJson } from '/js/storage.js';

const KEY = 'ch33.query';            // 键名带上页面前缀，避免和别的页面撞名
const defaults = { keyword: '', category: '', minPrice: '', onlyCheap: false };
const form = document.querySelector('#search');

// 对象 → 表单
function fillForm(query) {
  form.elements.keyword.value = query.keyword;
  form.elements.category.value = query.category;
  form.elements.minPrice.value = query.minPrice;
  form.elements.onlyCheap.checked = query.onlyCheap;
}

// 表单 → 对象
function readForm() {
  return {
    keyword: form.elements.keyword.value.trim(),
    category: form.elements.category.value,
    minPrice: form.elements.minPrice.value,
    onlyCheap: form.elements.onlyCheap.checked,
  };
}

async function search(query) {
  const params = new URLSearchParams();
  for (const name of ['keyword', 'category', 'minPrice']) {
    if (query[name] !== '') {
      params.set(name, query[name]);
    }
  }
  const products = await api('/api/products?' + params);
  const rows = query.onlyCheap ? products.filter((p) => p.price < 10000) : products;
  document.querySelector('#list').replaceChildren(...rows.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));
}

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const query = readForm();
  saveJson(KEY, query);
  document.querySelector('#saved').textContent = localStorage.getItem(KEY);
  await search(query);
});

// 页面打开：读出上次的条件，填回表单并查询
const last = loadJson(KEY, defaults);
fillForm(last);
document.querySelector('#saved').textContent = localStorage.getItem(KEY) ?? '（没有）';
search(last);
