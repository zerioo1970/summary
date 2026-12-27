// D:\webapi-study\WebApiStudy\wwwroot\ch04\answers\discontinued.js
// 停产行的 class 是 discontinued，名称单元格的 class 是 name，两个条件之间加空格表示“里面的”
const nameCell = document.querySelector('.discontinued .name');
nameCell.textContent = nameCell.textContent + '（停产）';
