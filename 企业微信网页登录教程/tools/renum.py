import re,glob,sys
def m(n):
    n=int(n)
    if n==4: return 'ⓧ4'
    return str(n-1) if 5<=n<=12 else str(n)
files=glob.glob('tools/tpl/*.md')+['docs/第01章-网页怎么知道你是谁.md','docs/第02章-MinimalAPI用ADO.NET读员工.md','docs/附录A-故障排查表.md','docs/附录B-安全须知.md']
for f in files:
    s=open(f,encoding='utf-8').read(); o=s
    s=re.sub(r'第 ([\d、–\-]+) 章', lambda x:'第 '+re.sub(r'\d+',lambda y:m(y.group()),x.group(1))+' 章', s)
    s=re.sub(r'^(#{1,4} 第 )(\d+)( 章)', lambda x:x.group(1)+m(x.group(2))+x.group(3), s, flags=re.M)
    s=re.sub(r'^(#{2,4} )(\d+)(\.\d+)', lambda x:x.group(1)+m(x.group(2))+x.group(3), s, flags=re.M)
    s=re.sub(r'(?<![\d.])(\d+)(\.\d+(?:\.\d+)?)( 节)', lambda x:m(x.group(1))+x.group(2)+x.group(3), s)
    s=re.sub(r'code/ch(\d\d)', lambda x:'code/ch%02d'%(int(x.group(1))-1 if 5<=int(x.group(1))<=12 else int(x.group(1))), s)
    s=re.sub(r'images/ch(\d\d)-', lambda x:'images/ch%02d-'%(int(x.group(1))-1 if 5<=int(x.group(1))<=12 else int(x.group(1))), s)
    s=re.sub(r'第(\d\d)章-', lambda x:'第%02d章-'%(int(x.group(1))-1 if 5<=int(x.group(1))<=12 else int(x.group(1))), s)
    if s!=o: open(f,'w',encoding='utf-8').write(s); print('改', f)
