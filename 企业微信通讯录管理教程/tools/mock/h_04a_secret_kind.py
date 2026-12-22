"""第 4A 章：区分「通讯录同步」和「自建应用」两种 Secret 换来的 access_token。

依据官方文档《通讯录同步接口调整》（96079）和全局错误码（90313）：
  - 通讯录同步的 Secret 从新 IP 调用时，读取成员、获取单个部门详情、导出成员、导出成员详情、导出部门等
    读详情的接口停用。全局错误码 48009 的说明对应这种情况。
  - 写通讯录的接口只能用通讯录同步助手的 access_token 调用（48002 的说明第 1 条）。

环境变量（不设置时本文件什么都不做，其他章节的输出完全不变）：
  MOCK_CHECK_SECRET=1  打开检查

打开后的规则：
  - gettoken 按 corpsecret 判断这个 token 是哪一种：corpsecret 里含「自建应用」四个字的（例如全书代码里的
    "自建应用的Secret"）算自建应用 token，其余都算通讯录同步 token。真实服务器当然不是按字面判断的，
    这只是模拟接口为了让示例代码能演示「用错 Secret」而定的约定。
  - 通讯录同步 token 调 user/get、department/get、export/simple_user、export/user、export/department
    返回 48009。模拟接口假定可信 IP 都是「新 IP」（读者按第 4 章新配置的 IP 都是）。
  - 自建应用 token 调写入接口（成员、部门的新增、修改、删除，批量删除，异步导入，标签的写接口）返回 48002。
  - 其余接口照常（例如 user/list_id、department/simplelist、tag/get 两种 token 都能调；
    真实服务器上 user/list_id 文档写明只支持通讯录同步的 Secret，模拟接口没有拦截它）。
  - token 本身不对、过期时，照常先返回 40014、42001。

errmsg 是模拟接口自拟的（带 mock 字样）。真实服务器返回的 errmsg 原文未核实。
"""
import os, threading
from urllib.parse import urlparse, parse_qs
import core

CHECK = os.environ.get("MOCK_CHECK_SECRET", "") == "1"

# 通讯录同步 token 不能调的读详情接口（96079 的停用列表里本书用到的）
SYNC_DENY = {"user/get", "department/get", "export/simple_user", "export/user", "export/department"}

# 自建应用 token 不能调的写入接口
APP_DENY = {
    "user/create", "user/update", "user/delete", "user/batchdelete",
    "department/create", "department/update", "department/delete",
    "batch/syncuser", "batch/replaceuser", "batch/replaceparty",
    "tag/create", "tag/update", "tag/delete", "tag/addtagusers", "tag/deltagusers",
}

if CHECK:
    _kinds = {}                  # token -> "sync" 或 "app"
    _local = threading.local()   # 当前请求的路径和 corpsecret（一个请求在一个线程里处理完）

    _orig_handle = core.H._handle

    def _handle(self, method):
        u = urlparse(self.path)
        path = u.path[len("/cgi-bin/"):] if u.path.startswith("/cgi-bin/") else u.path.lstrip("/")
        _local.path = path
        _local.secret = parse_qs(u.query).get("corpsecret", [""])[0] if path == "gettoken" else ""
        _orig_handle(self, method)

    core.H._handle = _handle

    # gettoken（core.py 和 h_01 两个版本）都通过 core.new_token() 生成 token，在这里记下种类
    _orig_new_token = core.new_token

    def new_token():
        t = _orig_new_token()
        _kinds[t] = "app" if "自建应用" in getattr(_local, "secret", "") else "sync"
        return t

    core.new_token = new_token

    # core.H._handle 按模块全局名字调用 check_token；h_12 之后再包一层也没关系
    _orig_check = core.check_token

    def check_token(q):
        e = _orig_check(q)
        if e:
            return e
        kind = _kinds.get(q["access_token"][0])
        path = getattr(_local, "path", "")
        if kind == "sync" and path in SYNC_DENY:
            return core.err(48009, "api forbidden, mock: contact sync secret cannot read details from new ip")
        if kind == "app" and path in APP_DENY:
            return core.err(48002, "api forbidden, mock: app secret cannot write contacts")
        return None

    core.check_token = check_token
