import { open } from './lib.mjs';
const IMG = '/projects/sandbox/.tools/shots';
const S = 'http://localhost:5080';
const { browser, ctx } = await open({ viewport: { width: 390, height: 460 } });
const page = await ctx.newPage();
let hops = [];
const short = u => u.replace(/code=MOCKCODE[0-9a-f]+/, 'code=MOCKCODE…');
page.on('response', r => hops.push(`${r.request().method()} ${short(r.url())} → ${r.status()}${r.headers()['location'] ? '  Location: ' + short(r.headers()['location']) : ''}`));
const flush = t => { console.log(`--- ${t} 期间的请求\n` + hops.join('\n')); hops = []; };
const shot = n => process.env.NOSHOT ? 0 : page.screenshot({ path: `${IMG}/${n}` });
const pick = async who => { await page.click(`text=${who}`); await page.waitForTimeout(900); };
const cases = (process.env.CASES || 'flow').split(',');
if (cases.includes('flow')) {
  await page.goto(S + '/'); await page.waitForTimeout(800);
  console.log('== 打开 / 后的地址：' + short(page.url())); await shot('ch08-01-跳到授权页.png');
  flush('打开 /');
  await pick('李四（lisi）');
  console.log('== 点李四后的地址：' + page.url() + '\n' + await page.innerText('body')); await shot('ch08-02-李四成功.png');
  flush('点李四');
  await page.reload(); await page.waitForTimeout(800);
  console.log('== 刷新后的地址：' + short(page.url()));
  flush('刷新');
  await pick('孙七（sunqi）'); console.log('== 孙七\n' + await page.innerText('body')); await shot('ch08-03-孙七失败.png'); hops = [];
  await page.goto(S + '/'); await page.waitForTimeout(800); await pick('公司外部人员（不是企业成员）'); console.log('== 外部人员\n' + await page.innerText('body')); hops = [];
  await page.goto(S + '/?code=bad'); await page.waitForTimeout(800); console.log('== /?code=bad 地址：' + page.url() + '\n' + await page.innerText('body'));
  await page.click('#retry a'); await page.waitForTimeout(2500); console.log('== 点重新打开后：' + short(page.url())); hops = [];
}
if (cases.includes('reload')) {
  await page.goto(S + '/'); await page.waitForTimeout(800); await pick('李四（lisi）');
  console.log('== 点李四后的地址：' + short(page.url()) + '\n' + await page.innerText('body'));
  await page.reload(); await page.waitForTimeout(800);
  console.log('== 刷新后：' + short(page.url()) + '\n' + await page.innerText('body')); await shot('ch08-04-不去掉code刷新.png');
}
await browser.close();
