// D:\webapi-study\WebApiStudy\wwwroot\ch31\app.js
// import：从共用模块里拿到 api 函数。路径以 / 开头，任何页面都能用同一个写法
import { api } from '/js/api.js';

const form = document.querySelector('#edit');
const tbody = document.querySelector('#rows');
const message = document.querySelector('#message');

function showErrors(errors) {
  for (const span of form.querySelectorAll('.error')) {
    span.textContent = (errors[span.dataset.for] ?? []).join('；');
  }
}

async function load() {
  try {
    const products = await api('/api/products');
    tbody.replaceChildren(...products.map((p) => {
      const tr = document.createElement('tr');
      tr.dataset.id = p.id;
      for (const text of [p.code, p.name, p.category, p.price]) {
        const td = document.createElement('td');
        td.textContent = text;
        tr.append(td);
      }
      const td = document.createElement('td');
      const btn = document.createElement('button');
      btn.textContent = '删除';
      td.append(btn);
      tr.append(td);
      return tr;
    }));
  } catch (error) {
    message.textContent = '加载失败：' + error.message;
  }
}

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(form));
  try {
    const saved = await api('/api/products', {
      method: 'POST',
      body: { ...data, price: data.price === '' ? null : Number(data.price) },
    });
    showErrors({});
    form.reset();
    message.textContent = '已新增：' + saved.name;
    await load();
  } catch (error) {
    // 校验错误、网络错误、服务器错误都在这里，error.errors 没有字段错误时是 {}
    showErrors(error.errors);
    message.textContent = error.message;
  }
});

tbody.addEventListener('click', async (event) => {
  const btn = event.target.closest('button');
  if (btn === null) {
    return;
  }
  const id = btn.closest('tr').dataset.id;
  try {
    await api('/api/products/' + id, { method: 'DELETE' });
    message.textContent = '已删除 id ' + id;
    await load();
  } catch (error) {
    message.textContent = '删除失败：' + error.message;
  }
});

load();
