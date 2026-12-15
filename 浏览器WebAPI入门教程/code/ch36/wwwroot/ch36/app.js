// D:\webapi-study\WebApiStudy\wwwroot\ch36\app.js
import { api } from '/js/api.js';

const view = document.querySelector('#view');

function show(...nodes) {
  view.replaceChildren(...nodes);
}
function text(tag, content) {
  const el = document.createElement(tag);
  el.textContent = content;
  return el;
}

// 根据当前地址决定显示什么。这就是“路由”：地址 → 页面内容
async function render() {
  const path = location.pathname;
  document.querySelector('#log').textContent = '当前地址：' + path + '，history.length = ' + history.length;

  if (path === '/ch36/' || path === '/ch36') {
    show(text('h1', '首页'), text('p', '欢迎使用产品价格系统'));
    return;
  }
  if (path === '/ch36/about') {
    show(text('h1', '关于'), text('p', '第 36 章示例'));
    return;
  }
  if (path === '/ch36/products') {
    const products = await api('/api/products');
    const ul = document.createElement('ul');
    for (const p of products) {
      const li = document.createElement('li');
      const a = text('a', p.name);
      a.href = '/ch36/products/' + p.id;
      a.dataset.link = '';
      li.append(a);
      ul.append(li);
    }
    show(text('h1', '产品列表'), ul);
    return;
  }
  // /ch36/products/2：从地址里取出 id
  const match = path.match(/^\/ch36\/products\/(\d+)$/);
  if (match !== null) {
    try {
      const product = await api('/api/products/' + match[1]);
      show(text('h1', product.name), text('p', '价格：' + product.price + ' 元'));
    } catch (error) {
      show(text('h1', '出错了'), text('p', error.message));
    }
    return;
  }
  show(text('h1', '找不到页面'), text('p', path));
}

// 1. 点站内链接：不让浏览器真的跳转，只改地址栏再重新渲染
document.addEventListener('click', (event) => {
  const link = event.target.closest('a[data-link]');
  if (link === null) {
    return;
  }
  event.preventDefault();
  history.pushState(null, '', link.href);     // 新增一条历史记录，地址栏变了，页面不重新加载
  render();
});

// 2. 用户按后退 / 前进：地址已经被浏览器改回去了，我们只需要按新地址重新渲染
window.addEventListener('popstate', () => {
  render();
});

render();
