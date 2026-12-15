// D:\webapi-study\WebApiStudy\wwwroot\ch22\answers\draft.js
// 练习 1：通用的防抖函数。传入要执行的函数和等待毫秒数，返回一个“防抖版本”的新函数
function debounce(fn, ms) {
  let timer = null;
  return () => {
    clearTimeout(timer);
    timer = setTimeout(fn, ms);
  };
}

const content = document.querySelector('#content');
const saved = document.querySelector('#saved');
let times = 0;

// 练习 2：模拟保存草稿（这里只记录时间和次数，第 27 章会真正发给后端）
function saveDraft() {
  times = times + 1;
  document.querySelector('#times').textContent = times;
  saved.textContent = '草稿已保存（' + content.value.length + ' 字，' + new Date().toLocaleTimeString('zh-CN') + '）';
}

content.addEventListener('input', debounce(saveDraft, 1000));
