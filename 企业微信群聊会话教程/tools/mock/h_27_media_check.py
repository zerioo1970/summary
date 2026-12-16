"""第 27 章：可选的「素材格式检查」，演示语音用了 MP3、语音消息用了视频的 media_id。

h_42_media.py 只检查大小，不看文件内容；h_50_appchat.py 只检查 media_id 存在，不看类型。
本文件在 MOCK_MEDIA_CHECK=1 时加两条检查（不设置时什么都不做，不影响其他章节）：

  media/upload  type=voice 时文件开头必须是 AMR 文件头 "#!AMR\\n"；
                type=video 时第 5–8 个字节必须是 MP4 的 "ftyp"。
                不符合返回 40004「不合法的媒体文件类型」（全局错误码 90313）。
  appchat/send  image、voice、video、file 消息的 media_id 必须是上传时同一种 type 的素材，
                否则返回 40007「不合法的media_id参数」。依据：全局错误码 40007 的帮助
                「媒体文件类型应符合接口要求（比如发送图片消息，此时不能用音频文件的media_id）」。

真实服务器怎样判断格式（看文件头还是看扩展名）、具体返回哪个错误码，需要真实企业，未实测。
"""
import os
import core
import h_42_media      # noqa: F401  先确保被包装的接口已经注册（import 有缓存，不会注册两次）
import h_50_appchat    # noqa: F401
from core import ROUTES, err, STATE

if os.environ.get("MOCK_MEDIA_CHECK") == "1":
    _up_fn, _up_tok = ROUTES[("POST", "media/upload")]
    _send_fn, _send_tok = ROUTES[("POST", "appchat/send")]

    def upload(q, body, req):
        res = _up_fn(q, body, req)
        if not isinstance(res, dict) or res.get("errcode") != 0:
            return res
        item = STATE["extra"]["media"][res["media_id"]]
        data = item["data"]
        bad = (item["type"] == "voice" and not data.startswith(b"#!AMR\n")) or \
              (item["type"] == "video" and data[4:8] != b"ftyp")
        if bad:
            del STATE["extra"]["media"][res["media_id"]]
            return err(40004, "invalid media file type")
        return res

    def send(q, body, req):
        if isinstance(body, dict):
            t = body.get("msgtype")
            part = body.get(t) if t in ("image", "voice", "video", "file") else None
            if isinstance(part, dict):
                item = STATE["extra"].get("media", {}).get(part.get("media_id"))
                if item is not None and item["type"] != t:
                    return err(40007, "invalid media_id")
        return _send_fn(q, body, req)

    ROUTES[("POST", "media/upload")] = (upload, _up_tok)
    ROUTES[("POST", "appchat/send")] = (send, _send_tok)
