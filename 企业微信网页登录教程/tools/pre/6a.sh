python3 - <<'P'
s=open('Program.cs',encoding='utf-8').read()
i=s.index('    if (userid == null)\n'); j=s.index('    app.Logger.LogInformation("3/4 code 换出 userid')
s=s[:i]+s[j:]
open('Program.cs','w',encoding='utf-8').write(s)
P
