# D:\wecom-contact-py\ch17_ex1.py（第 17 章练习的参考答案）
# 同步前先检查 staff.csv：账号重复、姓名或部门为空、部门路径写法不对。不调用任何接口
import csv

CSV_FILE = "staff.csv"

problems = []
seen = []             # 已经出现过的账号
f = open(CSV_FILE, encoding="utf-8-sig", newline="")
line = 1              # 第 1 行是列名，数据从第 2 行开始
for row in csv.DictReader(f):
    line = line + 1
    userid = row["账号"].strip()
    if userid == "":
        problems.append(f"第 {line} 行：账号是空的")
    elif userid.lower() in seen:                  # 企业微信检查账号时不区分大小写
        problems.append(f"第 {line} 行：账号 {userid} 重复")
    seen.append(userid.lower())
    if row["姓名"].strip() == "":
        problems.append(f"第 {line} 行：姓名是空的")
    for p in row["部门"].split(";"):
        p = p.strip()
        if p == "" or p.startswith("/") or p.endswith("/") or "//" in p:
            problems.append(f"第 {line} 行：部门「{row['部门']}」写法不对")
f.close()

if problems:
    for text in problems:
        print("×", text)
else:
    print(f"√ 检查通过，共 {line - 1} 人")
