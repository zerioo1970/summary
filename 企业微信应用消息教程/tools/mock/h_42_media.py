"""第 19 章：media/upload（上传临时素材，官方文档 90253）。

按 multipart/form-data 解析请求体，取 name 为 media 的那一部分，存进 STATE["extra"]["media"]，
h_50_message.py 发图片、语音、视频、文件、mpnews 时用 media_id 检查素材是否存在、类型是否一致。

和文档对应的规则：
  type 只能是 image、voice、video、file（其他值返回 40005「不合法的type参数」）
  文件必须大于 5 个字节（否则 40006「不合法的文件大小」）
  普通文件不超过 20MB（否则 45001「多媒体文件大小超过限制」）
  请求体里找不到 name 为 media 的文件部分时返回 44001「多媒体文件为空」
这几个错误码取自全局错误码 90313；真实服务器在这些情况下具体返回哪个，未实测（需要真实企业）。
模拟接口对引号宽松：name=media 和 name="media" 都接受；boundary 带不带引号都接受。
成功返回照文档示例：errmsg 是空字符串，created_at 是字符串形式的时间戳。
"""
import re, time
from core import route, ok, err, STATE

# 官方文档 90253：图片 10MB（JPG/PNG）、语音 2MB（AMR，≤60 秒）、视频 10MB（MP4）、普通文件 20MB，所有文件必须大于 5 个字节
LIMITS = {"image": 10 * 1024 * 1024, "voice": 2 * 1024 * 1024, "video": 10 * 1024 * 1024, "file": 20 * 1024 * 1024}


def _param(header, key):
    """从 Content-Disposition 里取 name、filename，值带不带双引号都行。"""
    m = re.search(r'(?:^|;)\s*' + key + r'\s*=\s*(?:"([^"]*)"|([^;]*))', header, flags=re.I)
    if not m:
        return None
    return m.group(1) if m.group(1) is not None else m.group(2).strip()


def parse_multipart(raw, content_type):
    """返回 [(headers 字典(小写键), 数据 bytes)]；不是 multipart 时返回 []。"""
    m = re.search(r'boundary\s*=\s*(?:"([^"]+)"|([^;\s]+))', content_type or "", flags=re.I)
    if not content_type or not content_type.lower().startswith("multipart/form-data") or not m:
        return []
    boundary = (m.group(1) or m.group(2)).encode()
    parts = []
    for chunk in raw.split(b"--" + boundary)[1:]:
        if chunk.startswith(b"--"):
            break
        chunk = chunk[2:] if chunk.startswith(b"\r\n") else chunk
        head, sep, data = chunk.partition(b"\r\n\r\n")
        if not sep:
            continue
        if data.endswith(b"\r\n"):
            data = data[:-2]
        headers = {}
        for line in head.decode("utf-8", "replace").split("\r\n"):
            k, _, v = line.partition(":")
            headers[k.strip().lower()] = v.strip()
        parts.append((headers, data))
    return parts


@route("POST", "media/upload")
def media_upload(q, body, req):
    typ = q.get("type", [""])[0]
    if typ not in LIMITS:
        return err(40005, "invalid file type")
    media = None
    for headers, data in parse_multipart(req.raw, req.headers.get("Content-Type")):
        cd = headers.get("content-disposition", "")
        if _param(cd, "name") == "media":
            media = (headers, data, _param(cd, "filename") or "")
            break
    if media is None:
        return err(44001, "empty media data")
    headers, data, filename = media
    if len(data) <= 5:
        return err(40006, "invalid file size")
    if len(data) > LIMITS[typ]:
        return err(45001, "media size out of limit")
    store = STATE["extra"].setdefault("media", {})
    media_id = f"MOCK_MEDIA_{len(store) + 1:04d}_3a8asd892asd8asd"
    now = int(time.time())
    store[media_id] = {"type": typ, "filename": filename, "content_type": headers.get("content-type", ""),
                       "data": data, "created_at": now}
    return {"errcode": 0, "errmsg": "", "type": typ, "media_id": media_id, "created_at": str(now)}
