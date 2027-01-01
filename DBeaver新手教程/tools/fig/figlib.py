from pathlib import Path
import html,subprocess,os
ROOT=Path(__file__).resolve().parents[2]
SRC=Path(__file__).resolve().parent/'src'; IMG=ROOT/'docs'/'images'
CHROME=Path('/inner_container/opt/playwright/chromium_headless_shell-1232/chrome-headless-shell-linux64/chrome-headless-shell')

def page(ch,kind,title,sub,content,note='',footer='示意图，与真实界面可能有细节差异'):
 return f'''<!doctype html><html><head><meta charset="utf-8"><link rel="stylesheet" href="../common.css"></head><body><div class="canvas"><div class="eyebrow">第 {ch} 章 · {kind}</div><div class="title">{title}</div><div class="sub">{sub}</div>{content}{f'<div class="note">{note}</div>' if note else ''}<div class="footer">{footer}</div></div></body></html>'''

def cards(items):
 width={1:'100%',2:'49%',3:'32%',4:'23.5%'}.get(len(items),'32%')
 colors=['blue','green','orange','purple','red']
 out='<div class="row">'
 for i,(title,body) in enumerate(items): out+=f'<div class="card {colors[i%len(colors)]}" style="width:{width}"><div class="num">{i+1}</div><h2>{title}</h2><p>{body}</p></div>'
 return out+'</div>'

def form(title,fields,button='测试连接'):
 rows=''.join(f'<div style="display:flex;margin:13px 0;align-items:center"><b style="width:190px">{html.escape(k)}</b><div class="field" style="flex:1">{html.escape(v)}</div></div>' for k,v in fields)
 return f'<div class="win" style="height:500px"><div class="winbar">{title}<span class="dots">— □ ×</span></div><div class="body">{rows}</div><div class="bottom"><span class="btn gray">取消</span>　<span class="btn">{button}</span></div></div>'

def terminal(lines):
 body='<br>'.join(html.escape(x) for x in lines)
 return f'<div class="win" style="height:480px;background:#0d1a2a;color:#dbe8f7"><div class="winbar" style="background:#1c2b3d;color:#fff">输出<span class="dots">— □ ×</span></div><div class="body mono" style="font-size:17px;line-height:1.6">{body}</div></div>'

def write(name,text):
 SRC.mkdir(parents=True,exist_ok=True); IMG.mkdir(parents=True,exist_ok=True)
 p=SRC/(name+'.html'); p.write_text(text,encoding='utf-8')
 env=os.environ.copy(); env['FONTCONFIG_FILE']='/projects/sandbox/.tools/fonts.conf'
 subprocess.run([str(CHROME),'--headless','--no-sandbox','--disable-gpu','--hide-scrollbars','--window-size=1200,760',f'--screenshot={IMG/(name+".png")}',f'file://{p}'],env=env,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True,timeout=120)
