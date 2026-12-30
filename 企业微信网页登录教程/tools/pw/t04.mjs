import { open } from './lib.mjs';
const IMG = '/projects/sandbox/.tools/shots';
const M = 'http://localhost:5090';
const j = async u => { const r = await fetch(M + u); return `${r.status} ${await r.text()}`; };
const authUrl = (ru, state = 'test') => `${M}/connect/oauth2/authorize?appid=wwmock0000000001&redirect_uri=${encodeURIComponent(ru)}&response_type=code&scope=snsapi_base&state=${state}&agentid=1000002#wechat_redirect`;
const { browser, ctx } = await open({ viewport: { width: 390, height: 520 } });
const page = await ctx.newPage();
const hops = [];
page.on('response', r => hops.push(`${r.request().method()} ${r.url()} → ${r.status()}${r.headers()['location'] ? '  Location: ' + r.headers()['location'] : ''}`));
console.log('授权链接：' + authUrl('http://localhost:5080/'));
await page.goto(authUrl('http://localhost:5080/'));
await page.screenshot({ path: `${IMG}/ch04-01-模拟授权页.png` });
console.log('--- 授权页文字\n' + (await page.innerText('body')));
await page.click('text=张三（zhangsan）');
await page.waitForTimeout(1000);
await page.screenshot({ path: `${IMG}/ch04-02-跳回带code.png` });
const final = page.url();
console.log('--- 点张三后的请求\n' + hops.join('\n'));
console.log('最终地址：' + final);
const code = new URL(final).searchParams.get('code');
console.log('--- 接口');
const tok = JSON.parse((await j('/cgi-bin/gettoken?corpid=wwmock0000000001&corpsecret=mock-secret-1000002')).slice(4)).access_token;
for (const u of [
  '/cgi-bin/gettoken?corpid=wwmock0000000001&corpsecret=mock-secret-1000002',
  '/cgi-bin/gettoken?corpid=wwmock0000000001&corpsecret=wrong',
  '/cgi-bin/gettoken?corpid=wwabc&corpsecret=x',
  `/cgi-bin/auth/getuserinfo?access_token=${tok}&code=${code}`,
  `/cgi-bin/auth/getuserinfo?access_token=${tok}&code=${code}`,
  `/cgi-bin/auth/getuserinfo?access_token=FAKE&code=${code}`,
  `/cgi-bin/user/get?access_token=${tok}&userid=zhangsan`,
  `/cgi-bin/user/get?access_token=${tok}&userid=lisi`,
  `/cgi-bin/user/get?access_token=${tok}&userid=nobody`,
  `/cgi-bin/department/get?access_token=${tok}&id=3`,
  `/cgi-bin/department/get?access_token=${tok}&id=99`,
]) console.log(`GET ${u.replace(tok, 'TOKEN')}\n  ${(await j(u)).replace(tok, 'TOKEN')}`);
// 外部人员、域名不对、appid 不对
for (const [t, ru, who] of [['外部人员', 'http://localhost:5080/', '公司外部人员（不是企业成员）'], ['域名不对', 'http://127.0.0.1:5080/', '张三（zhangsan）']]) {
  await page.goto(authUrl(ru)); await page.click(`text=${who}`); await page.waitForTimeout(800);
  const c = new URL(page.url()).searchParams.get('code');
  console.log(`${t}：跳回 ${page.url().split('?')[0]}  getuserinfo → ${await j(`/cgi-bin/auth/getuserinfo?access_token=${tok}&code=${c}`)}`);
}
await page.goto(`${M}/connect/oauth2/authorize?appid=wrong&redirect_uri=x`);
console.log('appid 不对：' + (await page.innerText('body')));
await browser.close();
