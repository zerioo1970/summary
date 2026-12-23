python3 - <<'P'
s=open('Program.cs',encoding='utf-8').read()
i=s.index('    // 企业微信出错时 HTTP 也是 200'); j=s.index('    string token =')
open('Program.cs','w',encoding='utf-8').write(s[:i]+s[j:])
P
