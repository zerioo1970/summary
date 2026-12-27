// D:\webapi-study\WebApiStudy\wwwroot\ch37\answers\paging.js
import { api } from '/js/api.js';

const pageSize = 2;
const products = await api('/api/products');      // 数据量小，一次全取回来在前端分页
const pages = Math.ceil(products.length / pageSize);

// 练习 1：页码从网址读；不合法（不是数字、超出范围）时当成第 1 页
function currentPage() {
  const page = Number(new URLSearchParams(location.search).get('page'));
  return Number.isInteger(page) && page >= 1 && page <= pages ? page : 1;
}

function render() {
  const page = currentPage();
  const rows = products.slice((page - 1) * pageSize, page * pageSize);
  document.querySelector('#list').replaceChildren(...rows.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name;
    return li;
  }));
  document.querySelector('#page').textContent = page;
  document.querySelector('#pages').textContent = pages;
  document.querySelector('#prev').disabled = page === 1;
  document.querySelector('#next').disabled = page === pages;
}

function go(page) {
  history.pushState(null, '', '?page=' + page);
  render();
}

document.querySelector('#prev').addEventListener('click', () => go(currentPage() - 1));
document.querySelector('#next').addEventListener('click', () => go(currentPage() + 1));
// 练习 2：后退前进时重新渲染
window.addEventListener('popstate', render);
render();
