// D:\webapi-study\WebApiStudy\wwwroot\ch24\answers\detail.js
// 练习 1：按 id 请求一个产品。地址里的 id 用字符串拼接
document.querySelector('#show').addEventListener('click', async () => {
  const id = document.querySelector('#id').value;
  const response = await fetch('/api/products/' + id);
  const product = await response.json();
  document.querySelector('#detail').textContent =
    product.code + ' ' + product.name + '（' + product.category + '）：' + product.price + ' 元';
});

// 练习 2：刷新列表。请求期间禁用按钮，完成后显示刷新时间
const refreshBtn = document.querySelector('#refresh');
async function refresh() {
  refreshBtn.disabled = true;
  const response = await fetch('/api/products');
  const products = await response.json();
  document.querySelector('#list').replaceChildren(...products.map((p) => {
    const li = document.createElement('li');
    li.textContent = p.name + '：' + p.price + ' 元';
    return li;
  }));
  document.querySelector('#time').textContent = '刷新于 ' + new Date().toLocaleTimeString('zh-CN');
  refreshBtn.disabled = false;
}
refreshBtn.addEventListener('click', refresh);
refresh();
