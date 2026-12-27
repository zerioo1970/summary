// D:\webapi-study\WebApiStudy\wwwroot\ch07\answers\comments-unsafe.js
// 练习 2 的题目：这段代码有 XSS 漏洞
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');

document.querySelector('#add').addEventListener('click', () => {
  list.innerHTML = list.innerHTML + '<p>意见：' + comment.value + '</p>';
  comment.value = '';
});
