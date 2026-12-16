// D:\webapi-study\WebApiStudy\wwwroot\ch21\app.js
// import：从另一个模块文件里拿到它 export 出来的函数（第 31 章细讲）
import { queryProducts } from './fake-api.js';

const form = document.querySelector('#search');
const keyword = document.querySelector('#keyword');
const status = document.querySelector('#status');
const list = document.querySelector('#list');

// 1. 用 then / catch 拿结果：先登记“成功了做什么、失败了做什么”
const promise = queryProducts('主机');
console.log('刚调用完，拿到的是：', promise);
promise
  .then((rows) => console.log('then 拿到结果：', rows.length, '条'))
  .catch((error) => console.log('catch 拿到错误：', error.message));
console.log('这一行比 then 里的先运行');

// 2. 用 async / await：等结果的代码可以从上往下写
form.addEventListener('submit', async (event) => {
  event.preventDefault();
  status.textContent = '查询中……';
  list.replaceChildren();

  try {
    // await：在这里等 Promise 有结果，拿到成功的值；失败时跳到 catch
    const rows = await queryProducts(keyword.value);
    status.textContent = '找到 ' + rows.length + ' 条';
    for (const row of rows) {
      const li = document.createElement('li');
      li.textContent = row.name + '：' + row.price + ' 元';
      list.append(li);
    }
  } catch (error) {
    status.textContent = '查询失败：' + error.message;
  }
});
