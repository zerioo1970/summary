"""第 22 章：可选的「素材格式检查」，演示语音用了 MP3、视频用了别的格式。

h_42_media.py 只检查大小，不看文件内容。本文件在 MOCK_MEDIA_FORMAT=1 时给 media/upload 加一条检查
（不设置这个变量时什么都不做，不影响其他章节）：

  type=voice  文件开头必须是 AMR 文件头 "#!AMR\\n"
  type=video  第 5–8 个字节必须是 MP4 的 "ftyp"
  type=image  开头必须是 PNG（89 50 4E 47）或 JPEG（FF D8 FF）
  不符合返回 40004「不合法的媒体文件类型」（全局错误码 90313）。

依据：上传临时素材 90253 写明语音仅支持 AMR、视频支持 MP4、图片支持 JPG/PNG。
⚠ 真实服务器怎样判断格式（看文件头、看扩展名还是看 Content-Type）、具体返回哪个错误码，需要真实企业，未实测。
写法参考《企业微信群聊会话教程》的 h_27_media_check.py。
"""
import os
import h_42_media      # noqa: F401  先确保被包装的接口已经注册（import 有缓存，不会注册两次）
from core import ROUTES, err, STATE

if os.environ.get("MOCK_MEDIA_FORMAT") == "1":
    _up_fn, _up_tok = ROUTES[("POST", "media/upload")]

    def upload(q, body, req):
        res = _up_fn(q, body, req)
        if not isinstance(res, dict) or res.get("errcode") != 0:
            return res
        item = STATE["extra"]["media"][res["media_id"]]
        data = item["data"]
        bad = (item["type"] == "voice" and not data.startswith(b"#!AMR\n")) or \
              (item["type"] == "video" and data[4:8] != b"ftyp") or \
              (item["type"] == "image" and not (data.startswith(b"\x89PNG") or data.startswith(b"\xff\xd8\xff")))
        if bad:
            del STATE["extra"]["media"][res["media_id"]]
            return err(40004, "invalid media file type")
        return res

    ROUTES[("POST", "media/upload")] = (upload, _up_tok)
