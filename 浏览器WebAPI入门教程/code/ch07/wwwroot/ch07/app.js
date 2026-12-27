// D:\webapi-study\WebApiStudy\wwwroot\ch07\app.js
const note = document.querySelector('#note');
const input = document.querySelector('#input');
const output = document.querySelector('#output');

// 读：两种属性拿到的内容不一样
console.log('textContent：', note.textContent);
console.log('innerHTML：', note.innerHTML);

// 写：textContent 把内容当成纯文字，尖括号原样显示
document.querySelector('#byText').addEventListener('click', () => {
  output.textContent = input.value;
});

// 写：innerHTML 把内容当成 HTML 解析，尖括号会变成标签
document.querySelector('#byHtml').addEventListener('click', () => {
  output.innerHTML = input.value;
});
