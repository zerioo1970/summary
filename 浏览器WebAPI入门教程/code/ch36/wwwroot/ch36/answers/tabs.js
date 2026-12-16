// D:\webapi-study\WebApiStudy\wwwroot\ch36\answers\tabs.js
const contents = { info: '探头 A，分类：探头', price: '3800 元', stock: '库存 12 台' };

// 当前选项卡记在查询字符串 ?tab=price 里；没有时默认 info
function currentTab() {
  return new URLSearchParams(location.search).get('tab') ?? 'info';
}

function render() {
  const tab = currentTab();
  document.querySelector('#panel').textContent = contents[tab] ?? '没有这个选项卡';
  for (const btn of document.querySelectorAll('[data-tab]')) {
    btn.disabled = btn.dataset.tab === tab;        // 当前选项卡的按钮禁用，表示“已选中”
  }
}

// 练习 1：切换选项卡时用 pushState 改地址，按后退能回到上一个选项卡
document.querySelector('p').addEventListener('click', (event) => {
  const btn = event.target.closest('[data-tab]');
  if (btn === null) {
    return;
  }
  const url = new URL(location.href);
  url.searchParams.set('tab', btn.dataset.tab);
  history.pushState(null, '', url);
  render();
});

// 练习 2：后退、前进时重新渲染
window.addEventListener('popstate', render);

render();
