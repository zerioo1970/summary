// D:\webapi-study\WebApiStudy\wwwroot\ch04\app.js
// 每一行用一种选择器找元素，打印出找到的元素的文字

// 按 id 找：# 后面写 id
console.log('#title →', document.querySelector('#title').textContent);

// 按 class 找：. 后面写 class；有多个时只返回第一个
console.log('.price →', document.querySelector('.price').textContent);

// 按标签名找：直接写标签名
console.log('th →', document.querySelector('th').textContent);

// 按属性找：[属性名="值"]
console.log('[data-code="C001"] →', document.querySelector('[data-code="C001"]').textContent);

// 同时满足两个条件：中间不加空格
console.log('tr.discontinued →', document.querySelector('tr.discontinued').textContent);

// 在某个元素里面找：中间加空格（后代选择器）
console.log('.discontinued .price →', document.querySelector('.discontinued .price').textContent);

// 只找下一层：>（子选择器）
console.log('.toolbar > button →', document.querySelector('.toolbar > button').textContent);

// 先找到表格，再在表格里面找
const table = document.querySelector('#products');
console.log('table 里的第一个 td →', table.querySelector('td').textContent);

// 只按 id 找时，也可以用 getElementById，注意参数不带 #
console.log('getElementById →', document.getElementById('title').textContent);
