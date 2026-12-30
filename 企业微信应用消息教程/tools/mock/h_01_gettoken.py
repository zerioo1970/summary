"""第 1–5 章：gettoken 的参数检查顺序按真实服务器实测（2026-12-16，假 corpid）。

core.py 里的 gettoken 先检查 corpid 是否以 ww 开头，所以「不传 corpid」「什么都不传」都返回 40013。
真实服务器先检查参数齐不齐，再检查企业 ID 对不对：
  什么都不传                         → 41004 corpsecret missing
  只传 corpsecret，不传 corpid       → 41002 corpid missing
  corpid 是假的                      → 40013 invalid corpid
这里按同样的顺序重新注册 gettoken（文件名排在最前，启动时覆盖 core.py 的路由）。
corpid 以 ww 开头、corpsecret 非空时的行为和 core.py 完全一样（corpsecret 写 wrong 时 40001）。
"""
import core
from core import route, ok, err


@route("GET", "gettoken", need_token=False)
def gettoken(q, body, req):
    corpid = q.get("corpid", [""])[0]
    secret = q.get("corpsecret", [""])[0]
    if not secret:
        return err(41004, "corpsecret missing")
    if not corpid:
        return err(41002, "corpid missing")
    if not corpid.startswith("ww"):
        return err(40013, "invalid corpid")
    if secret == "wrong":
        return err(40001, "invalid credential")
    return ok(access_token=core.new_token(), expires_in=core.TTL)
