import { open } from './lib.mjs';
const { browser, ctx } = await open({ viewport: { width: 390, height: 420 } });
const page = await ctx.newPage();
await page.goto('https://open.weixin.qq.com/connect/oauth2/authorize?appid=ww0000000000000000&redirect_uri=https%3A%2F%2Fhr.abc.com%2F&response_type=code&scope=snsapi_base&state=wecom&agentid=1000002#wechat_redirect', { waitUntil: 'networkidle' }).catch(e => console.log(e.message));
console.log(await page.innerText('body'));
await page.screenshot({ path: '/projects/sandbox/.tools/shots/ch10-01-电脑浏览器打开授权链接.png' });
await browser.close();
