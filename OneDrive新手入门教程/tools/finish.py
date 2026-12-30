#!/usr/bin/env python3
# 一章写完后：检查 → 更新 README 目录链接和进度表 → 提交 → 推送。
# 用法：python3 tools/finish.py 01        附录：python3 tools/finish.py A
import glob, os, re, subprocess, sys, urllib.parse
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
n = sys.argv[1]
env = dict(os.environ, HOME='/projects/sandbox/.tools/home')
if n.isdigit():
    n = n.zfill(2)
    f = glob.glob(f'{ROOT}/docs/第{n}章-*.md')[0]
    if subprocess.run(['python3', f'{ROOT}/tools/check.py', n]).returncode: sys.exit('check.py 未通过')
    label = f'第{n}章'
else:
    f = glob.glob(f'{ROOT}/docs/附录{n}-*.md')[0]
    label = f'附录{n}'
if subprocess.run(['timeout', '170', 'node', f'{ROOT}/tools/mmcheck.mjs', f], env=env).returncode: sys.exit('Mermaid 有错')
name = os.path.basename(f)
title = open(f, encoding='utf-8').readline().strip('# \n')
subprocess.run(['python3', f'{ROOT}/tools/toc.py'], check=True)   # 重写 README 进度、目录和详细目录
os.chdir(ROOT)
subprocess.run(['git', 'add', '-A', '.'], check=True)
subprocess.run(['git', 'commit', '-qm', f'OneDrive新手入门教程：{title}'], check=True)
r = subprocess.run(['timeout', '120', 'git', 'push', '-q'], capture_output=True, text=True)
print('推送', '成功' if r.returncode == 0 else '失败：' + r.stderr[-300:])
print('https://github.com/zerioo1970/summary/blob/docs/onedrive-beginner-intro/' + urllib.parse.quote('OneDrive新手入门教程/docs/' + name))
