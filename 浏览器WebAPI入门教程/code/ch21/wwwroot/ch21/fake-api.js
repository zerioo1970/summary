// D:\webapi-study\WebApiStudy\wwwroot\ch21\fake-api.js
// 模拟一个要等 800 毫秒才返回结果的查询接口。第 24 章会换成真正的后端接口
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '探头 D', price: 6500 },
];

// 返回一个 Promise：800 毫秒后，要么成功给出结果，要么失败给出错误
export function queryProducts(keyword) {
  return new Promise((resolve, reject) => {
    setTimeout(() => {
      if (keyword === '出错') {
        reject(new Error('服务器开小差了，请稍后再试'));
      } else {
        resolve(products.filter((p) => p.name.includes(keyword)));
      }
    }, 800);
  });
}
