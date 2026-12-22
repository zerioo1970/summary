"""第 46–48 章：异步导出。export/simple_user（94849）、export/user（94851）、
export/department（94852）、export/taguser（94853）、export/get_result（94854）。

按文档实现的部分：
  - 提交时 encoding_aeskey 必填，43 个字符，取自 a-z、A-Z、0-9；AESKey = Base64_Decode(encoding_aeskey + "=")，32 字节
  - 文件用 AES-256-CBC 加密，IV 取 AESKey 前 16 字节，PKCS#7 填充到 32 字节的倍数
  - block_size 可选，范围 [10^4, 10^6]，默认 10^6；导出标签成员时按「人数 + 部门数」计
  - get_result 的 status：0 未处理，1 处理中，2 完成，3 异常失败；data_list 每项有 url、size（密文大小）、md5（密文 md5）
  - 解密后的内容：成员 {"userlist":[...]}，字段和 user/simplelist 一致；成员详情 {"userlist":[...]}，字段和 user/list 一致；
    部门 {"department":[...]}，字段和 department/list 一致；标签成员 {"tagname":..., "userlist":[...], "partylist":[...]}
  - 下载地址不需要 access_token（文档只说「数据下载链接」，示例是 https://xxxxx）

文档没写清、由模拟接口自己定的地方（正文里都标了未核实）：
  - 解密后的明文就是上面的 JSON（UTF-8），前后没有别的字节
  - 参数不对时的错误码：encoding_aeskey 缺少或格式不对、block_size 超出范围返回 40058；tagid 缺少或不存在返回 40068；
    get_result 的 jobid 缺少或不存在返回 40088（全局错误码 90313 里「jobid不存在」）
  - 任务进度：提交后第 1 次查询返回 status 0，第 2 次返回 1，第 3 次起返回 2 和 data_list；没完成时 data_list 是 []
    （真实服务器 get_result 出错时：不带 access_token 的 41001 带 "data_list":[]，假 token 的 40014 不带，curl 实测）
  - 导出的数据是提交任务那一刻的快照
  - md5 用小写十六进制
  - 下载地址的 2 小时有效期、Range 分段下载没有实现

额外的环境变量：
  MOCK_EXPORT_BLOCK=N  每个文件最多放 N 条（忽略 block_size 的下限），用来演示 data_list 里有好几个文件
  MOCK_EXPORT_FAIL=1   任务最后返回 status 3（异常失败），不给 data_list
"""
import base64, hashlib, json, os, re, time
from cryptography.hazmat.primitives import padding
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
from core import route, ok, err, STATE
from h_20_user import user_out
from h_30_dept import subtree

PORT = int(os.environ.get("MOCK_PORT", "18080"))
BLOCK = int(os.environ.get("MOCK_EXPORT_BLOCK", "0"))
FAIL = os.environ.get("MOCK_EXPORT_FAIL", "") == "1"
KEY_RE = re.compile(r"^[A-Za-z0-9]{43}$")


def _jobs():
    return STATE["extra"].setdefault("export_jobs", {})


def _encrypt(key, data):
    p = padding.PKCS7(256).padder()           # 填充到 32 字节（256 位）的倍数
    padded = p.update(data) + p.finalize()
    enc = Cipher(algorithms.AES(key), modes.CBC(key[:16])).encryptor()
    return enc.update(padded) + enc.finalize()


def _chunks(items, size):
    return [items[i:i + size] for i in range(0, len(items), size)] or [[]]


def _submit(body, typ, make_files):
    """校验公共参数，登记任务。make_files(每块条数) 返回明文 JSON 对象的列表。"""
    b = body or {}
    aes = b.get("encoding_aeskey")
    if not isinstance(aes, str) or not KEY_RE.match(aes):
        return err(40058, "invalid encoding_aeskey")
    bs = b.get("block_size", 1000000)
    if not isinstance(bs, int) or not (10000 <= bs <= 1000000):
        return err(40058, "invalid block_size")
    key = base64.b64decode(aes + "=")
    jobs = _jobs()
    jobid = f"jobid_MOCK{len(jobs) + 1:04d}_{typ}"
    files = []
    for i, obj in enumerate(make_files(BLOCK or bs)):
        ct = _encrypt(key, json.dumps(obj, ensure_ascii=False, separators=(",", ":")).encode("utf-8"))
        files.append(ct)
    jobs[jobid] = {"type": typ, "polls": 0, "files": files, "created": time.time()}
    return ok(jobid=jobid)


def _simple(u):
    return {"userid": u["userid"], "name": u["name"], "department": list(u["department"])}


@route("POST", "export/simple_user")
def export_simple_user(q, body, req):
    users = [_simple(u) for u in STATE["users"].values()]
    return _submit(body, "export_simple_user", lambda n: [{"userlist": c} for c in _chunks(users, n)])


@route("POST", "export/user")
def export_user(q, body, req):
    users = [user_out(u) for u in STATE["users"].values()]
    return _submit(body, "export_user", lambda n: [{"userlist": c} for c in _chunks(users, n)])


@route("POST", "export/department")
def export_department(q, body, req):
    keys = ("id", "name", "name_en", "department_leader", "parentid", "order")
    depts = [{k: d[k] for k in keys} for d in subtree(1)]
    return _submit(body, "export_department", lambda n: [{"department": c} for c in _chunks(depts, n)])


@route("POST", "export/taguser")
def export_taguser(q, body, req):
    b = body or {}
    try:
        t = STATE["tags"].get(int(b.get("tagid")))
    except (TypeError, ValueError):
        t = None
    if t is None:
        return err(40068, "invalid tagid")
    users = [("u", {"userid": u, "name": STATE["users"][u]["name"]}) for u in t["userlist"] if u in STATE["users"]]
    parties = [("p", p) for p in t["partylist"]]

    def make(n):   # 按「人数 + 部门数」分块，每块都带 tagname
        return [{"tagname": t["tagname"],
                 "userlist": [x for k, x in c if k == "u"],
                 "partylist": [x for k, x in c if k == "p"]} for c in _chunks(users + parties, n)]
    return _submit(body, "export_tag", make)


@route("GET", "export/get_result")
def export_get_result(q, body, req):
    j = _jobs().get(q.get("jobid", [""])[0])
    if j is None:
        return err(40088, "invalid jobid")
    j["polls"] += 1
    if j["polls"] == 1:
        return ok(status=0, data_list=[])
    if j["polls"] == 2:
        return ok(status=1, data_list=[])
    if FAIL:
        return ok(status=3, data_list=[])
    jobid = q["jobid"][0]
    return ok(status=2, data_list=[
        {"url": f"http://127.0.0.1:{PORT}/mock_cdn/export?jobid={jobid}&part={i + 1}",
         "size": len(ct), "md5": hashlib.md5(ct).hexdigest()}
        for i, ct in enumerate(j["files"])])


@route("GET", "mock_cdn/export", need_token=False)
def export_download(q, body, req):
    j = _jobs().get(q.get("jobid", [""])[0])
    try:
        n = int(q.get("part", ["0"])[0])
        if n < 1:
            raise IndexError
        ct = j["files"][n - 1]
    except (TypeError, ValueError, IndexError):
        return 404, {"Content-Type": "text/plain"}, b"not found"
    return 200, {"Content-Type": "application/octet-stream"}, ct
