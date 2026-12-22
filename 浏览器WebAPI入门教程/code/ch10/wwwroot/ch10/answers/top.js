// D:\webapi-study\WebApiStudy\wwwroot\ch10\answers\top.js
// 练习 1：置顶。prepend 一个已经在页面上的元素，会把它从原位置“搬”到最前面
const todos = document.querySelector('#todos');
for (const btn of document.querySelectorAll('.top')) {
  btn.addEventListener('click', () => {
    const li = btn.parentElement;       // 按钮的上一级就是这一条 li（第 11 章细讲）
    todos.prepend(li);
  });
}

// 练习 2：审批意见只追加新的一行，不再重建整个列表
const comment = document.querySelector('#comment');
const list = document.querySelector('#list');
document.querySelector('#addComment').addEventListener('click', () => {
  const p = document.createElement('p');
  p.append('意见：', comment.value);    // append 传字符串，会作为文字放进去，不解析 HTML
  list.append(p);
  comment.value = '';
});
