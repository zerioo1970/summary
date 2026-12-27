// D:\webapi-study\WebApiStudy\wwwroot\ch15\answers\highlight.js
const info = document.querySelector('#info');

for (const row of document.querySelectorAll('tbody tr')) {
  row.addEventListener('click', (event) => {
    // currentTarget 永远是登记监听的这一行；target 是实际点到的元素（td、span 或 button）
    for (const r of document.querySelectorAll('tbody tr')) {
      r.classList.remove('selected');
    }
    event.currentTarget.classList.add('selected');
    info.textContent = '点到的是 ' + event.target.tagName + '，选中的行是 ' + event.currentTarget.cells[0].textContent;
  });
}
