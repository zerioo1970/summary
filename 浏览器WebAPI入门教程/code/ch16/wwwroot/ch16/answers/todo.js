// D:\webapi-study\WebApiStudy\wwwroot\ch16\answers\todo.js
const todos = [
  { id: 1, text: '核对探头 A 报价', done: false },
  { id: 2, text: '联系市第一医院', done: true },
];
let nextId = 3;
const list = document.querySelector('#todos');

function render() {
  const items = todos.map((todo) => {
    const li = document.createElement('li');
    li.dataset.id = todo.id;
    li.classList.toggle('done', todo.done);

    const text = document.createElement('span');
    text.className = 'text';
    text.textContent = todo.text;

    const del = document.createElement('button');
    del.textContent = '×';
    del.dataset.action = 'delete';

    li.append(text, ' ', del);
    return li;
  });
  list.replaceChildren(...items);
}

// 一个监听处理两件事：点 × 删除，点这一条的其他地方切换完成状态
list.addEventListener('click', (event) => {
  const li = event.target.closest('li');
  if (li === null) {
    return;
  }
  const todo = todos.find((t) => t.id === Number(li.dataset.id));

  if (event.target.closest('[data-action="delete"]') !== null) {
    todos.splice(todos.indexOf(todo), 1);
  } else {
    todo.done = !todo.done;
  }
  render();
});

document.querySelector('#add').addEventListener('click', () => {
  const input = document.querySelector('#text');
  if (input.value.trim() === '') {
    return;
  }
  todos.push({ id: nextId, text: input.value.trim(), done: false });
  nextId = nextId + 1;
  input.value = '';
  render();
});

render();
