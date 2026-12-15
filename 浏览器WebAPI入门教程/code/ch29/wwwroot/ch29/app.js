// D:\webapi-study\WebApiStudy\wwwroot\ch29\app.js
const status = document.querySelector('#status');
const list = document.querySelector('#list');

// 记住“当前这次查询”的控制器，发新查询前用它取消旧的
let controller = null;

async function search(keyword, delay) {
  // 1. 取消上一次还没完成的查询
  controller?.abort();
  controller = new AbortController();

  // 2. 两个信号合在一起：用户取消，或者超过 3 秒，任何一个发生都会中止请求
  const signal = AbortSignal.any([controller.signal, AbortSignal.timeout(3000)]);

  status.textContent = '正在查「' + keyword + '」……';
  const params = new URLSearchParams({ keyword: keyword, delay: delay });
  try {
    const response = await fetch('/api/search?' + params, { signal: signal });
    const rows = await response.json();
    list.replaceChildren(...rows.map((row) => {
      const li = document.createElement('li');
      li.textContent = row.name;
      return li;
    }));
    status.textContent = '「' + keyword + '」的结果：' + rows.length + ' 条';
  } catch (error) {
    // 3. 按错误的名字区分：被取消的不用提示；超时要告诉用户
    if (error.name === 'AbortError') {
      console.log('已取消「' + keyword + '」：', error.message);
    } else if (error.name === 'TimeoutError') {
      status.textContent = '「' + keyword + '」查询超时，请稍后重试';
    } else {
      status.textContent = '查询失败：' + error.message;
    }
  }
}

document.querySelector('p').addEventListener('click', (event) => {
  const btn = event.target.closest('button[data-keyword]');
  if (btn !== null) {
    search(btn.dataset.keyword, btn.dataset.delay);
  }
});

document.querySelector('#cancel').addEventListener('click', () => {
  controller?.abort();
  status.textContent = '已取消';
});
