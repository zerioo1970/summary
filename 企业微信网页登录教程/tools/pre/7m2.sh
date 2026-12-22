python3 - <<'P'
s=open('Program.cs',encoding='utf-8').read()
s=s.replace('''// 发出去的 access_token''','''members.Remove("sunqi");   // 测试：读成员失败
// 发出去的 access_token''')
s=s.replace('''    foreach (var (userid, m) in members)
    {''','''    foreach (var (userid, m) in members.Append(new("sunqi", ("孙七", [2]))))
    {''')
open('Program.cs','w',encoding='utf-8').write(s)
P
