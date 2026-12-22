// D:\webapi-study\WebApiStudy\wwwroot\ch35\detail.js
import { api } from '/js/api.js';

// 从地址里取出 id，再按 id 查询
const id = new URLSearchParams(location.search).get('id');
try {
  const product = await api('/api/products/' + id);
  document.querySelector('#info').textContent = product.name + '：' + product.price + ' 元';
} catch (error) {
  document.querySelector('#info').textContent = error.message;
}
