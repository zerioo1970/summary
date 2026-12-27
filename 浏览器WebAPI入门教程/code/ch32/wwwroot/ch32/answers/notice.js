// D:\webapi-study\WebApiStudy\wwwroot\ch32\answers\notice.js
// 练习 1：公告点过“不再显示”后，以后打开都不显示
const notice = document.querySelector('#notice');
notice.hidden = localStorage.getItem('noticeClosed') === '1';
document.querySelector('#close').addEventListener('click', () => {
  localStorage.setItem('noticeClosed', '1');
  notice.hidden = true;
});

// 练习 2：申请原因边写边存到 sessionStorage，刷新页面不丢；提交后清除
const reason = document.querySelector('#reason');
reason.value = sessionStorage.getItem('draftReason') ?? '';
reason.addEventListener('input', () => {
  sessionStorage.setItem('draftReason', reason.value);
});
document.querySelector('#submit').addEventListener('click', () => {
  sessionStorage.removeItem('draftReason');
  reason.value = '';
  document.querySelector('#message').textContent = '已提交';
});
