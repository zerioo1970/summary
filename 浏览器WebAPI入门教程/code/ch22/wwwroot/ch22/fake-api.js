// D:\webapi-study\WebApiStudy\wwwroot\ch22\fake-api.js
// 模拟查询接口：等 300 毫秒返回，并记录一共被调用了几次
const products = [
  { id: 1, name: '探头 A', price: 3800 },
  { id: 2, name: '主机 B', price: 52000 },
  { id: 3, name: '探头 D', price: 6500 },
  { id: 4, name: '耗材 C', price: 120 },
];

export let callCount = 0;

export function queryProducts(keyword) {
  callCount = callCount + 1;
  return new Promise((resolve) => {
    setTimeout(() => {
      resolve(products.filter((p) => p.name.includes(keyword)));
    }, 300);
  });
}
