// D:\webapi-study\WebApiStudy\wwwroot\ch20\answers\undo.js
// 练习 1：点删除先隐藏这一条，3 秒内可以撤销；3 秒后才真正删掉
const undoBar = document.querySelector('#undoBar');
let pending = null;        // 等待删除的那一条 li
let deleteTimer = null;

document.querySelector('#todos').addEventListener('click', (event) => {
  const btn = event.target.closest('.delete');
  if (btn === null) {
    return;
  }
  // 上一条还在等待中：立即删掉它，再处理这一条
  if (pending !== null) {
    clearTimeout(deleteTimer);
    pending.remove();
  }
  pending = btn.closest('li');
  pending.hidden = true;
  undoBar.hidden = false;
  deleteTimer = setTimeout(() => {
    pending.remove();
    pending = null;
    undoBar.hidden = true;
  }, 3000);
});

document.querySelector('#undo').addEventListener('click', () => {
  clearTimeout(deleteTimer);
  pending.hidden = false;
  pending = null;
  undoBar.hidden = true;
});

// 练习 2：勾选时开始每 2 秒刷新一次，取消勾选时停止
const auto = document.querySelector('#auto');
const times = document.querySelector('#times');
let count = 0;
let refreshTimer = null;
auto.addEventListener('change', () => {
  if (auto.checked) {
    refreshTimer = setInterval(() => {
      count = count + 1;
      times.textContent = count;
    }, 2000);
  } else {
    clearInterval(refreshTimer);
  }
});
