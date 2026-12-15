// D:\webapi-study\WebApiStudy\wwwroot\ch17\app.js
const form = document.querySelector('#search');
const keyword = document.querySelector('#keyword');
const category = document.querySelector('#category');
const result = document.querySelector('#result');

// 1. 表单提交：点“查询”按钮、在输入框里按回车，都会触发 form 的 submit 事件
form.addEventListener('submit', (event) => {
  // 阻止浏览器的默认做法（带着条件跳转到新地址），改由我们自己处理
  event.preventDefault();
  result.textContent = '查询：名称=' + keyword.value + '，分类=' + (category.value || '全部');
});

// type="button" 的按钮不会提交表单
document.querySelector('#clear').addEventListener('click', () => {
  keyword.value = '';
  category.value = '';
});

// 2. 链接：阻止跳转，在当前页显示说明
document.querySelector('#help').addEventListener('click', (event) => {
  event.preventDefault();
  result.textContent = '查询说明：名称支持模糊匹配，分类不选表示全部';
});

// 3. 点行看详情；点行里的删除按钮只删除，不看详情
const detail = document.querySelector('#detail');
for (const row of document.querySelectorAll('#rows tr')) {
  row.addEventListener('click', (event) => {
    // 点在按钮上的点击也会冒泡到行，这里自己排除掉，而不是在按钮上阻止冒泡
    if (event.target.closest('button') !== null) {
      return;
    }
    detail.textContent = '详情：' + row.dataset.name;
  });
}
for (const btn of document.querySelectorAll('.delete')) {
  btn.addEventListener('click', () => {
    const row = btn.closest('tr');
    detail.textContent = '已删除 ' + row.dataset.name;
    row.remove();
  });
}

// 4. “更多操作”菜单：点按钮打开，点页面上其他任何地方关闭
const menu = document.querySelector('#menu');
document.querySelector('#more').addEventListener('click', () => {
  menu.hidden = !menu.hidden;
});
document.addEventListener('click', (event) => {
  if (event.target.closest('#more, #menu') !== null) {
    return;
  }
  menu.hidden = true;
});
