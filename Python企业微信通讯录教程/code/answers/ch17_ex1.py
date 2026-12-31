# D:\wecom-contact-py\ch17_ex1.py（第 17 章练习的参考答案）
# 同步前先检查 staff.csv：列名、账号重复、账号姓名部门为空、部门路径写法。不调用任何接口
import csv

CSV_FILE = "staff.csv"

problems = []
seen = []             # 已经出现过的账号（小写）
count = 0
f = open(CSV_FILE, encoding="utf-8-sig", newline="")
reader = csv.DictReader(f)
if reader.fieldnames != ["账号", "姓名", "手机", "部门", "职务"]:
    problems.append(f"第 1 行的列名必须正好是：账号,姓名,手机,部门,职务，现在是 {reader.fieldnames}")
else:
    for row in reader:
        line = reader.line_num                    # 这一行在文件里是第几行（空行也算）
        userid = (row["账号"] or "").strip()
        user_name = (row["姓名"] or "").strip()
        dept = (row["部门"] or "").strip()
        if userid == "" and user_name == "":
            continue                              # 空行，同步程序也会跳过
        count = count + 1
        if userid == "":
            problems.append(f"第 {line} 行：账号是空的")
        elif userid.lower() in seen:              # 企业微信检查账号时不区分大小写
            problems.append(f"第 {line} 行：账号 {userid} 重复")
        seen.append(userid.lower())
        if user_name == "":
            problems.append(f"第 {line} 行：姓名是空的")
        paths = []
        for p in dept.split(";"):
            p = p.strip()
            if p == "" or p.startswith("/") or p.endswith("/") or "//" in p or "／" in p:
                problems.append(f"第 {line} 行：部门「{dept}」写法不对")
            elif p in paths:
                problems.append(f"第 {line} 行：部门「{p}」写了两次")
            paths.append(p)
f.close()

if problems:
    for text in problems:
        print("×", text)
else:
    print(f"√ 检查通过，共 {count} 人")
