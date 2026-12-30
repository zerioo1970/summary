import { open } from './lib.mjs';
const M = 'http://localhost:5090';
const auth = ru => `${M}/connect/oauth2/authorize?appid=wwmock0000000001&redirect_uri=${encodeURIComponent(ru)}&response_type=code&scope=snsapi_base&state=me&agentid=1000002#wechat_redirect`;
const { browser, ctx } = await open();
const page = await ctx.newPage();
let last;
page.on('response', r => { if (r.url().includes('/api/me')) last = r.status(); });
const who = (process.env.WHO || '张三（zhangsan）,王五（wangwu）,孙七（sunqi）,公司外部人员（不是企业成员）').split(',');
for (const w of who) {
  await page.goto(auth(process.env.RU || 'http://localhost:5080/api/me'));
  await page.click(`text=${w}`); await page.waitForTimeout(700);
  console.log(`== 点选 ${w}\n地址：${page.url()}\n${last} ${await page.innerText('body')}`);
  if (w.startsWith('张三') && !process.env.NORELOAD) {
    await page.reload(); await page.waitForTimeout(500);
    console.log(`== 刷新\n${last} ${await page.innerText('body')}`);
  }
}
await browser.close();
