// D:\webapi-study\WebApiStudy\wwwroot\ch35\answers\goto.js
import { api } from '/js/api.js';

// 练习 2：没登录就换到登录页，并把当前地址带过去，登录后可以跳回来
try {
  await api('/api/me');
} catch (error) {
  if (error.status === 401) {
    const params = new URLSearchParams({ returnUrl: location.pathname + location.search });
    // 用 replace：用户在登录页按后退，不会又回到这个会被踢走的页面
    location.replace('/ch34/?' + params);
  }
}

// 练习 1：点产品名称跳到详情页，地址带上 id
const products = await api('/api/products');
const list = document.querySelector('#list');
list.replaceChildren(...products.map((p) => {
  const li = document.createElement('li');
  const btn = document.createElement('button');
  btn.textContent = p.name;
  btn.addEventListener('click', () => {
    location.assign('/ch35/detail.html?id=' + p.id);
  });
  li.append(btn);
  return li;
}));
