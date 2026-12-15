// D:\webapi-study\WebApiStudy\wwwroot\ch31\answers\detail.js
import { api } from '/js/api.js';

const message = document.querySelector('#message');

// 练习 1：第 25 章的详情页，用 api() 改写后只剩“成功显示、失败提示”两件事
document.querySelector('#show').addEventListener('click', async () => {
  const id = document.querySelector('#id').value;
  try {
    const product = await api('/api/products/' + id);
    message.textContent = product.name + '：' + product.price + ' 元';
  } catch (error) {
    message.textContent = error.message + '（状态码 ' + error.status + '）';
  }
});

// 练习 2：用 timeout 选项把超时改成 1 秒，请求一个要 3 秒的接口
document.querySelector('#slow').addEventListener('click', async () => {
  message.textContent = '查询中……';
  try {
    await api('/api/search?delay=3000', { timeout: 1000 });
    message.textContent = '完成';
  } catch (error) {
    message.textContent = error.message + '（状态码 ' + error.status + '）';
  }
});
