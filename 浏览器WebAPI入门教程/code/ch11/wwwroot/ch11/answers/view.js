// D:\webapi-study\WebApiStudy\wwwroot\ch11\answers\view.js
const tbody = document.querySelector('#rows');
const info = document.querySelector('#info');

// 练习 1：查看。先用 closest 找到行，再在行里面找名称和价格
for (const btn of document.querySelectorAll('.view')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    const name = row.querySelector('.name').textContent;
    const price = row.querySelector('.price').textContent;
    info.textContent = '你选择了：' + name + '，价格 ' + price + ' 元';
  });
}

// 练习 2：删除。行删完后显示“暂无数据”
for (const btn of document.querySelectorAll('.delete')) {
  btn.addEventListener('click', () => {
    btn.closest('tr').remove();
    if (tbody.children.length === 0) {
      const tr = document.createElement('tr');
      const td = document.createElement('td');
      td.textContent = '暂无数据';
      tr.append(td);
      tbody.append(tr);
    }
  });
}
