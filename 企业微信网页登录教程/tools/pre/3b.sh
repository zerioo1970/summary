python3 - <<'P'
s=open('Program.cs',encoding='utf-8').read()
s=s.replace('app.UseDefaultFiles();\n','#TMP#',1).replace('app.UseStaticFiles();\n','app.UseStaticFiles();\napp.UseDefaultFiles();\n',1).replace('#TMP#','')
open('Program.cs','w',encoding='utf-8').write(s)
P
