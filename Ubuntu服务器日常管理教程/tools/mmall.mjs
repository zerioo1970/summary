import { chromium } from 'playwright-core';
import fs from 'fs';
const files = process.argv.slice(2);
const b = await chromium.launch({ executablePath: '/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell', args:['--allow-file-access-from-files'] });
const p = await b.newPage();
for (const f of files) {
  const src = fs.readFileSync(f,'utf8'); const blocks=[...src.matchAll(/```mermaid\n([\s\S]*?)```/g)].map(m=>m[1]);
  for (const [i,code] of blocks.entries()) {
    fs.writeFileSync('m.html', `<html><body><pre class="mermaid">${code.replace(/</g,'&lt;')}</pre><script type="module">import m from "./node_modules/mermaid/dist/mermaid.esm.min.mjs";m.initialize({startOnLoad:false});try{await m.run();document.title="OK "+Math.round(document.querySelector("svg").getBoundingClientRect().width)}catch(e){document.title="ERR "+e.message}</script></body></html>`);
    await p.goto('file://'+process.cwd()+'/m.html'); await p.waitForFunction(()=>document.title,{timeout:10000}).catch(()=>{});
    console.log(f.split('/').pop(), i, await p.title());
  }
}
await b.close();
