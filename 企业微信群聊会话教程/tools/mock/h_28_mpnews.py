"""第 28 章：appchat/send 发 mpnews 时按官方文档检查每篇文章的必填字段和长度。

h_50_appchat.py 对 mpnews 只检查文章数 1–8。官方「应用推送消息」文档 90248 写明
title、thumb_media_id、content 必填，content 不超过 666K 字节。本文件补上这些检查：

  title 缺少或为空          41016「缺少title参数」
  thumb_media_id 缺少或为空 41006「缺少media_id参数」
  thumb_media_id 不存在     40007「不合法的media_id参数」
  content 缺少或为空        40035「不合法的参数」
  content 超过 666×1024 字节 45002「消息内容大小超过限制」（45002 的帮助：图文消息最长 666k 个字节）

错误码取自全局错误码 90313；真实服务器在这些情况下具体返回哪一个，需要真实企业，未实测。
只影响 msgtype 为 mpnews 的请求，其他消息类型照旧交给 h_50_appchat.py。
"""
import core
import h_42_media      # noqa: F401
import h_50_appchat    # noqa: F401
from core import ROUTES, err, STATE

_send_fn, _send_tok = ROUTES[("POST", "appchat/send")]


def send(q, body, req):
    if isinstance(body, dict) and body.get("msgtype") == "mpnews" and isinstance(body.get("mpnews"), dict):
        arts = body["mpnews"].get("articles") or []
        for a in arts if isinstance(arts, list) else []:
            if not isinstance(a, dict):
                return err(40035, "invalid parameter")
            if not a.get("title"):
                return err(41016, "missing title")
            if not a.get("thumb_media_id"):
                return err(41006, "missing media_id")
            if a["thumb_media_id"] not in STATE["extra"].get("media", {}):
                return err(40007, "invalid media_id")
            content = a.get("content")
            if not isinstance(content, str) or content == "":
                return err(40035, "invalid parameter")
            if len(content.encode("utf-8")) > 666 * 1024:
                return err(45002, "content size out of limit")
    return _send_fn(q, body, req)


ROUTES[("POST", "appchat/send")] = (send, _send_tok)
