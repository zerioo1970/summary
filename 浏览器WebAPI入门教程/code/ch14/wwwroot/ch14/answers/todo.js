// D:\webapi-study\WebApiStudy\wwwroot\ch14\answers\todo.js
// 练习 1：每输入一个字就更新剩余字数，用 input 事件
const remark = document.querySelector('#remark');
const remain = document.querySelector('#remain');
remark.addEventListener('input', () => {
  remain.textContent = '还能输入 ' + (50 - remark.value.length) + ' 字';
});

// 练习 2：按回车添加待办；空内容不添加；中文输入法选字时的回车不算
const todo = document.querySelector('#todo');
const todos = document.querySelector('#todos');
todo.addEventListener('keydown', (event) => {
  if (event.isComposing || event.key !== 'Enter') {
    return;
  }
  const text = todo.value.trim();     // trim 去掉首尾空格，只输入空格也算空
  if (text === '') {
    return;
  }
  const li = document.createElement('li');
  li.textContent = text;
  todos.append(li);
  todo.value = '';
});
