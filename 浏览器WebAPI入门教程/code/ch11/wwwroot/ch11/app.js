// D:\webapi-study\WebApiStudy\wwwroot\ch11\app.js
const tbody = document.querySelector('#rows');

// 显示当前顺序：tbody.children 是 tbody 下一层的所有元素（3 个 tr）
function showOrder() {
  const names = Array.from(tbody.children).map((row) => row.querySelector('.name').textContent);
  document.querySelector('#order').textContent = '当前顺序：' + names.join(' → ');
}

for (const btn of document.querySelectorAll('.up')) {
  btn.addEventListener('click', () => {
    // 从按钮往上找到它所在的行，不管中间隔了几层
    const row = btn.closest('tr');
    // 同一层里，排在这一行前面的那个元素；已经是第一行时是 null
    const prev = row.previousElementSibling;
    if (prev !== null) {
      prev.before(row);
    }
    showOrder();
  });
}

for (const btn of document.querySelectorAll('.down')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    const next = row.nextElementSibling;
    if (next !== null) {
      next.after(row);
    }
    showOrder();
  });
}

showOrder();
