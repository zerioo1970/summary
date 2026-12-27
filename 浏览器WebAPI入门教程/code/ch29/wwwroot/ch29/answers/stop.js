// D:\webapi-study\WebApiStudy\wwwroot\ch29\answers\stop.js
const startBtn = document.querySelector('#start');
const stopBtn = document.querySelector('#stop');
const status = document.querySelector('#status');
let controller = null;

startBtn.addEventListener('click', async () => {
  controller = new AbortController();
  startBtn.disabled = true;
  stopBtn.disabled = false;
  status.textContent = '导出中……';
  try {
    const response = await fetch('/api/search?delay=4000', { signal: controller.signal });
    const rows = await response.json();
    status.textContent = '导出完成，共 ' + rows.length + ' 条';
  } catch (error) {
    // 练习 1：用户点了停止
    status.textContent = error.name === 'AbortError' ? '已停止导出' : '导出失败：' + error.message;
  } finally {
    // 练习 2：不管完成、停止还是失败，按钮都恢复
    startBtn.disabled = false;
    stopBtn.disabled = true;
  }
});

stopBtn.addEventListener('click', () => {
  controller.abort();
});
