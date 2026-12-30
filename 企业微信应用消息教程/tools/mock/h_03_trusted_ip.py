"""第 4 章：模拟「电脑的公网 IP 不在企业可信IP里」。

环境变量 MOCK_BLOCK_IP=1 时，除 gettoken 以外、需要 access_token 的接口一律返回 60020。
不设这个变量时什么都不改，其他章节不受影响。

依据：
  全局错误码 90313：60020「不安全的访问IP」，帮助里说自建应用要把本企业服务器 IP
  配到应用详情的「企业可信IP」，配完 1 分钟后生效。
  开发前必读 90664：2022-06-20 20 点以后新建的自建应用必须配置可信IP。
⚠ 未核实的两点（正文里也这样标）：
  1. 真实服务器的 gettoken 检不检查可信 IP。这里按开发者社区多数反馈处理：gettoken 照常成功。
  2. errmsg 的确切文字。这里用社区贴出的 "not allow to access from your ip"，
     后面的 hint / from ip / more info 按真实服务器其他错误的格式拼。
"""
import os
import core

if os.environ.get("MOCK_BLOCK_IP") == "1":
    _orig = core.check_token

    def check_token(q):
        e = _orig(q)
        if e:
            return e          # token 本身不对时先报 token 的错（顺序 ⚠ 未核实）
        return core.err(60020, "not allow to access from your ip")

    core.check_token = check_token
