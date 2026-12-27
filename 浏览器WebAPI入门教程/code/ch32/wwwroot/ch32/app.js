// D:\webapi-study\WebApiStudy\wwwroot\ch32\app.js
const pageSize = document.querySelector('#pageSize');
const dark = document.querySelector('#dark');

// 1. 读：没存过时 getItem 返回 null，用 ?? 给默认值
pageSize.value = localStorage.getItem('pageSize') ?? '10';
// 存进去的是字符串 'true' / 'false'，读出来要和字符串比较
dark.checked = localStorage.getItem('dark') === 'true';
document.body.classList.toggle('dark', dark.checked);

// 2. 写：用户一改就存
pageSize.addEventListener('change', () => {
  localStorage.setItem('pageSize', pageSize.value);
});
dark.addEventListener('change', () => {
  localStorage.setItem('dark', dark.checked);      // 布尔值会被转成字符串 'true' / 'false'
  document.body.classList.toggle('dark', dark.checked);
});

// 3. 删：removeItem 删一项；clear 会删掉这个网站存的全部内容
document.querySelector('#clear').addEventListener('click', () => {
  localStorage.removeItem('pageSize');
  localStorage.removeItem('dark');
  location.reload();                               // 重新加载页面（第 35 章）
});

// 4. 两种存储的区别：sessionStorage 只在这个标签页里有效
const total = Number(localStorage.getItem('visits') ?? '0') + 1;
localStorage.setItem('visits', total);
const thisTab = Number(sessionStorage.getItem('visits') ?? '0') + 1;
sessionStorage.setItem('visits', thisTab);
document.querySelector('#visits').textContent = '一共打开过 ' + total + ' 次，这个标签页里打开过 ' + thisTab + ' 次';
