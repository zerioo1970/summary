// D:\webapi-study\WebApiStudy\wwwroot\ch07\answers\comments.js
// 练习 2 答案：固定的结构用 innerHTML 写，用户输入的部分用 textContent 填进去
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');

document.querySelector('#add').addEventListener('click', () => {
  // 1. 先加一个空的段落，结构是固定的，不含用户输入
  list.innerHTML = list.innerHTML + '<p>意见：<span></span></p>';
  // 2. 找到刚加的最后一个 span，用 textContent 填入用户输入
  const spans = list.querySelectorAll('span');
  spans[spans.length - 1].textContent = comment.value;
  comment.value = '';
});
