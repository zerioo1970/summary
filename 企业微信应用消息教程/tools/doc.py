import re, html, sys, subprocess
n=sys.argv[1]
subprocess.run(["curl","-s","-m","30",f"https://developer.work.weixin.qq.com/document/path/{n}","-o",f"d{n}.html"])
t = open(f"d{n}.html", encoding="utf-8", errors="ignore").read()
t = re.sub(r"<script.*?</script>|<style.*?</style>", " ", t, flags=re.S)
t = html.unescape(re.sub(r"<[^>]+>", " ", t))
t = re.sub(r"\s+", " ", t)
open(f"d{n}.txt","w").write(t)
