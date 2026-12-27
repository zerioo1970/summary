// D:\webapi-study\WebApiStudy\wwwroot\ch31\once\counter.js
// 被 a.js 和 b.js 同时 import。看这一行打印几次，就知道这个文件运行了几次
console.log('counter.js 运行了');

export let count = 0;
export function add() {
  count = count + 1;
}
