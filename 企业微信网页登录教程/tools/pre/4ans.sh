python3 - <<'P'
s=open('Program.cs',encoding='utf-8').read()
a='    ["sunqi"] = ("孙七", [2]),\n'
s=s.replace(a, a+'    ["zhaoliu"] = ("赵六", [4]),   // 🟨 练习 1：新加的成员\n')
open('Program.cs','w',encoding='utf-8').write(s)
P
