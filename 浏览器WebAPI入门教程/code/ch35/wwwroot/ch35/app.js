// D:\webapi-study\WebApiStudy\wwwroot\ch35\app.js
// 1. 读：location 的各个属性
const names = ['href', 'origin', 'protocol', 'host', 'hostname', 'port', 'pathname', 'search', 'hash'];
document.querySelector('#parts').replaceChildren(...names.map((name) => {
  const tr = document.createElement('tr');
  const th = document.createElement('th');
  th.textContent = 'location.' + name;
  const td = document.createElement('td');
  td.textContent = location[name];
  tr.append(th, td);
  return tr;
}));

// 查询字符串里的参数，用第 26 章的 URLSearchParams 读
const params = new URLSearchParams(location.search);
document.querySelector('#log').textContent =
  'keyword 参数：' + params.get('keyword') + '；历史记录条数 history.length = ' + history.length;

// 2. 跳转：assign 在历史记录里新增一条，后退能回来；replace 替换当前这一条，后退回不来
document.querySelector('#assign').addEventListener('click', () => {
  location.assign('detail.html?id=2');
});
document.querySelector('#replace').addEventListener('click', () => {
  location.replace('detail.html?id=2');
});

// 3. 只改 hash 不会重新加载页面，会触发 hashchange 事件
document.querySelector('#hash').addEventListener('click', () => {
  location.hash = 'price';
});
window.addEventListener('hashchange', () => {
  document.querySelector('#log').textContent = 'hash 变成了 ' + location.hash + '，页面没有重新加载';
});

document.querySelector('#reload').addEventListener('click', () => {
  location.reload();
});
