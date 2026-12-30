"""应用消息接口 message/send、message/recall 的模拟。

格式和限制按官方文档（2026-12-16 核对）：
  发送应用消息 90236、撤回应用消息 94867、上传临时素材 90253、全局错误码 90313。
错误码取自全局错误码 90313。真实服务器在某种情况下具体返回哪一个，需要真实企业才能验证，
正文里标「⚠ 未实测」。下面凡是写「⚠」的规则，都是官方文档没写清楚、模拟接口自己定的。

本应用：「通知助手」，AgentId 1000002。另有一个别的应用 1000003（用来演示 agentid 填错）。

可见范围（决定谁能收到）：
  默认是部门 2 销售部，包含下级部门 3 华东区。成员：张三、李四、王五、赵六。
  孙七在根部门 1，不在范围内。
  ⚠ 选部门时包含下级部门：管理后台选部门的界面就是按「整个部门」选的，模拟接口按包含处理。

收消息的人怎样算出来：
  touser   每个账号：不存在或不在可见范围 → invaliduser；在范围内但没有接口许可 → unlicenseduser
           账号不区分大小写，返回包里统一转成小写（官方文档写明）
  toparty  部门不存在，或部门不在可见范围内 → invalidparty（⚠ 部门是可见范围的上级时也算无效）
           有效的部门：发给该部门及全部下级部门里、在可见范围内且有许可的成员（⚠ 包含下级部门）
  totag    标签不存在 → invalidtag；有效的标签：发给标签里在可见范围内的成员，
           不在范围内的成员不收、也不列进 invaliduser（⚠）
  touser 写 "@all"：发给可见范围内的全部成员，忽略 toparty、totag（官方文档写明）
  同一个人被几种方式同时选中，只收一条（⚠）
  一个有效接收人都没有 → 81013（官方文档写明）

每次投递在模拟接口日志（SHOWMOCK=1）里打印一行，方便看「谁收到了什么」：
  [收到] zhangsan 张三  text  你的报销单已审批通过
  [丢弃] lisi 李四  超过每分钟 30 条
  [不重复投递] …、[撤回] …

环境变量（不设置时按上面的默认值）：
  MOCK_VISIBLE      可见范围，例如 "party=2"（默认）、"party=1"（根部门）、"party=3;user=sunqi"、"tag=1"
  MOCK_UNLICENSED   逗号分隔的账号，这些人在可见范围内但没有基础接口许可，例如 "zhaoliu"
  MOCK_RECALL_EXPIRED=1  所有撤回都返回 42052（演示超过 24 小时）
  MOCK_PER_MINUTE   同一成员每分钟最多收几条，默认 30（官方文档写明）；演示时可调小
  MOCK_PER_HOUR     同一成员每小时最多收几条，默认 1000（官方文档写明）
"""
import json, os, re, time
from core import route, ok, err, STATE

APP = 1000002
OTHER_APP = 1000003


def _parse_visible(s):
    v = {"party": set(), "user": set(), "tag": set()}
    for part in filter(None, s.split(";")):
        k, _, vals = part.partition("=")
        for x in filter(None, vals.split(",")):
            v[k.strip()].add(int(x) if k.strip() in ("party", "tag") else x.strip().lower())
    return v


VIS = _parse_visible(os.environ.get("MOCK_VISIBLE", "party=2"))
UNLICENSED = set(x.strip().lower() for x in os.environ.get("MOCK_UNLICENSED", "").split(",") if x.strip())
RECALL_EXPIRED = os.environ.get("MOCK_RECALL_EXPIRED") == "1"
PER_MINUTE = int(os.environ.get("MOCK_PER_MINUTE", "30"))
PER_HOUR = int(os.environ.get("MOCK_PER_HOUR", "1000"))

STATE["extra"]["messages"] = {}      # msgid -> {"body":…, "to":[…], "time":…, "recalled":bool}
STATE["extra"]["dup"] = {}           # 请求 JSON -> (msgid, 时间)
STATE["extra"]["recv_times"] = {}    # userid -> [投递时间…]
STATE["extra"]["msg_seq"] = 0


def log(line):
    import sys
    print(line, file=sys.stderr, flush=True)


def subtree(dept_id):
    """部门自己和全部下级部门的 ID。"""
    ids, todo = set(), [dept_id]
    while todo:
        d = todo.pop()
        ids.add(d)
        todo += [x["id"] for x in STATE["depts"].values() if x["parentid"] == d]
    return ids


def visible_depts():
    s = set()
    for p in VIS["party"]:
        s |= subtree(p)
    for t in VIS["tag"]:
        for p in STATE["tags"].get(t, {}).get("partylist", []):
            s |= subtree(p)
    return s


def is_visible(uid):
    u = STATE["users"].get(uid)
    if u is None:
        return False
    if uid in VIS["user"]:
        return True
    if set(u["department"]) & visible_depts():
        return True
    for t in VIS["tag"]:
        if uid in STATE["tags"].get(t, {}).get("userlist", []):
            return True
    return False


def name_of(uid):
    return STATE["users"][uid]["name"]


def _split(v):
    """touser/toparty/totag 都是 | 分隔的字符串。官方示例里有 "TagID1 | TagID2" 这样带空格的写法，所以去掉两边空格。"""
    if v is None:
        return []
    if not isinstance(v, str):
        v = str(v)
    return [x.strip() for x in v.split("|") if x.strip() != ""]


def _summary(t, part):
    """日志里显示的消息摘要。"""
    if not isinstance(part, dict):
        return ""
    if t in ("text", "markdown"):
        s = part.get("content", "")
    elif t == "textcard":
        s = part.get("title", "")
    elif t in ("news", "mpnews"):
        arts = part.get("articles") or []
        s = " / ".join(a.get("title", "") for a in arts if isinstance(a, dict))
    elif t in ("image", "voice", "video", "file"):
        m = STATE["extra"].get("media", {}).get(part.get("media_id"), {})
        s = m.get("filename", part.get("media_id", ""))
    elif t == "template_card":
        s = (part.get("main_title") or {}).get("title") or part.get("sub_title_text", "")
    else:
        s = ""
    s = str(s).replace("\n", "\\n")
    return s if len(s) <= 60 else s[:60] + "…"


def _trans(text, on):
    """id 转译：只在日志里演示替换结果（真实服务器在接收人的客户端上显示）。"""
    if not on or not isinstance(text, str):
        return text
    def user(m):
        u = STATE["users"].get(m.group(1).lower())
        return u["name"] if u else m.group(0)
    def dept(m):
        d = STATE["depts"].get(int(m.group(1)))
        return d["name"] if d else m.group(0)
    text = re.sub(r"\$userName=([^$]+)\$", user, text)
    text = re.sub(r"\$userAliasOrName=([^$]+)\$", user, text)
    text = re.sub(r"\$departmentName=(\d+)\$", dept, text)
    return text


TYPES = {"text", "image", "voice", "video", "file", "textcard", "news", "mpnews", "markdown",
         "miniprogram_notice", "template_card"}
CARD_TYPES = {"text_notice", "news_notice", "button_interaction", "vote_interaction", "multiple_interaction"}


def _check_content(t, part, body):
    """检查各消息类型的内容字段。返回 None 表示通过，否则返回错误 JSON。"""
    media = STATE["extra"].get("media", {})
    if t == "text":
        c = part.get("content")
        if not isinstance(c, str) or c == "":
            return err(44004, "empty content")
        raw = c.encode("utf-8")
        if len(raw) > 2048:
            # 官方文档：最长不超过 2048 个字节，超过将截断
            part["content"] = raw[:2048].decode("utf-8", "ignore")
            log(f"[截断] text.content 共 {len(raw)} 字节，只保留前 2048 字节")
    elif t == "markdown":
        c = part.get("content")
        if not isinstance(c, str) or c == "":
            return err(44004, "empty content")
        if len(c.encode("utf-8")) > 2048:
            return err(45002, "content size out of limit")    # ⚠ 文档只说最长 2048 字节，没说超过怎样
    elif t in ("image", "voice", "video", "file"):
        mid = part.get("media_id")
        if not mid:
            return err(41006, "missing media_id")
        m = media.get(mid)
        # 全局错误码 40007 的帮助：发送图片消息时不能用音频文件的 media_id
        if m is None or m["type"] != t:
            return err(40007, "invalid media_id")
    elif t == "textcard":
        for k in ("title", "description", "url"):
            if not part.get(k):
                return err(40035, "invalid parameter")        # ⚠ 缺哪个字段都用 40035
    elif t == "news":
        arts = part.get("articles")
        if not isinstance(arts, list) or len(arts) == 0:
            return err(40035, "invalid parameter")
        if len(arts) > 8:
            return err(45008, "article size out of limit")
        for a in arts:
            if not isinstance(a, dict) or not a.get("title"):
                return err(41016, "missing title")
            if not a.get("url") and not (a.get("appid") and a.get("pagepath")):
                return err(40035, "invalid parameter")        # 文档：小程序或者 url 必须填写一个
    elif t == "mpnews":
        arts = part.get("articles")
        if not isinstance(arts, list) or len(arts) == 0:
            return err(40035, "invalid parameter")
        if len(arts) > 8:
            return err(45008, "article size out of limit")
        for a in arts:
            if not isinstance(a, dict) or not a.get("title"):
                return err(41016, "missing title")
            if not a.get("thumb_media_id"):
                return err(41006, "missing media_id")
            if a["thumb_media_id"] not in media:
                return err(40007, "invalid media_id")
            c = a.get("content")
            if not isinstance(c, str) or c == "":
                return err(40035, "invalid parameter")
            if len(c.encode("utf-8")) > 666 * 1024:
                return err(45002, "content size out of limit")
    elif t == "template_card":
        ct = part.get("card_type")
        if ct not in CARD_TYPES:
            return err(40035, "invalid parameter")            # ⚠
        ca = part.get("card_action")
        if ct in ("text_notice", "news_notice"):
            if not isinstance(ca, dict) or ca.get("type") not in (1, 2):
                return err(40035, "invalid parameter")        # 文档：card_action 必填，type 取 1 或 2
            if ca.get("type") == 1 and not ca.get("url"):
                return err(40035, "invalid parameter")
            if ca.get("type") == 2 and not ca.get("appid"):
                return err(40035, "invalid parameter")
        mt = part.get("main_title") or {}
        if ct == "text_notice" and not mt.get("title") and not part.get("sub_title_text"):
            return err(40035, "invalid parameter")            # 文档：main_title.title 和 sub_title_text 不能都不填
        if ct == "news_notice":
            if not mt.get("title"):
                return err(40035, "invalid parameter")
            if not part.get("card_image") and not part.get("image_text_area"):
                return err(40035, "invalid parameter")        # 文档：两者必填一个
        if part.get("action_menu") and not part.get("task_id"):
            return err(40035, "invalid parameter")            # 文档：填了 action_menu 时 task_id 必填
        if ct not in ("text_notice", "news_notice"):
            log("[提示] 按钮交互型、投票型、多项选择型卡片需要应用配置回调地址（附录 D），模拟接口只检查 card_type")
    elif t == "miniprogram_notice":
        if not part.get("appid") or not part.get("title"):
            return err(40035, "invalid parameter")
    safe = body.get("safe", 0)
    if safe not in (0, 1, 2, "0", "1", "2"):
        return err(40035, "invalid parameter")
    if str(safe) == "1" and t == "news":
        return err(40074, "news msg not support safe")        # 全局错误码 40074
    if str(safe) == "2" and t != "mpnews":
        return err(40035, "invalid parameter")                # 文档：仅 mpnews 支持 safe 为 2
    return None


@route("POST", "message/send")
def send(q, body, req):
    if not isinstance(body, dict):
        return err(47001, "data format error")
    t = body.get("msgtype")
    if t not in TYPES:
        return err(40008, "invalid message type")
    # agentid：⚠ 模拟接口接受整数，也接受数字字符串 "1000002"；真实服务器是否接受字符串未实测
    if "agentid" not in body or body.get("agentid") in (None, ""):
        if t != "miniprogram_notice":
            return err(41011, "missing agentid")
    else:
        try:
            agent = int(body["agentid"])
        except (TypeError, ValueError):
            return err(40056, "invalid agentid")
        if agent == OTHER_APP:
            return err(301002, "not allow to operate another app")   # ⚠ access_token 属于 1000002，却填了别的应用
        if agent != APP:
            return err(40056, "invalid agentid")
    part = body.get(t)
    if not isinstance(part, dict):
        return err(40035, "invalid parameter")

    users_in = _split(body.get("touser"))
    parties_in = _split(body.get("toparty"))
    tags_in = _split(body.get("totag"))
    if not users_in and not parties_in and not tags_in:
        return err(82001, "All touser & toparty & totag invalid")     # ⚠ 文档：三个不能同时为空
    if len(users_in) > 1000:
        return err(40032, "invalid userid list size")
    if len(parties_in) > 100:
        return err(82002, "invalid partyid list size")
    if len(tags_in) > 100:
        return err(82003, "invalid tagid list size")

    e = _check_content(t, part, body)
    if e:
        return e

    to, inv_u, inv_p, inv_t, unlic = [], [], [], [], []

    def add(uid):
        if uid not in to:
            to.append(uid)

    def take(uid):
        """部门、标签、@all 选中的人：没有接口许可的列进 unlicenseduser，其余收消息。"""
        if uid in UNLICENSED:
            if uid not in unlic:
                unlic.append(uid)
        else:
            add(uid)

    if len(users_in) == 1 and users_in[0] == "@all":
        if t == "miniprogram_notice":
            return err(40035, "invalid parameter")           # 文档：小程序通知不支持 @all
        for uid in STATE["users"]:
            if is_visible(uid):
                take(uid)
    else:
        for raw in users_in:
            uid = raw.lower()
            if uid not in STATE["users"] or not is_visible(uid):
                inv_u.append(uid)
            else:
                take(uid)
        vis = visible_depts()
        for p in parties_in:
            try:
                pid = int(p)
            except ValueError:
                inv_p.append(p)
                continue
            if pid not in STATE["depts"] or pid not in vis:
                inv_p.append(p)
                continue
            members = subtree(pid)
            for uid, u in STATE["users"].items():
                if set(u["department"]) & members and is_visible(uid):
                    take(uid)
        for tg in tags_in:
            try:
                tid = int(tg)
            except ValueError:
                inv_t.append(tg)
                continue
            tag = STATE["tags"].get(tid)
            if tag is None:
                inv_t.append(tg)
                continue
            members = set(tag["userlist"])
            for p in tag["partylist"]:
                sub = subtree(p)
                members |= {uid for uid, u in STATE["users"].items() if set(u["department"]) & sub}
            for uid in STATE["users"]:
                if uid in members and is_visible(uid):
                    take(uid)

    if not to:
        return err(81013, "user & party & tag all invalid")

    # 重复消息检查：整个请求 JSON 相同、在间隔时间内，就不再投递（官方文档）
    now = time.time()
    if str(body.get("enable_duplicate_check", 0)) == "1":
        interval = int(body.get("duplicate_check_interval", 1800) or 1800)
        interval = min(interval, 4 * 3600)
        key = json.dumps(body, ensure_ascii=False, sort_keys=True)
        old = STATE["extra"]["dup"].get(key)
        if old and now - old[1] < interval:
            log(f"[不重复投递] 与 {int(now - old[1])} 秒前的 {old[0]} 内容相同（间隔 {interval} 秒内），这次不投递")
            # ⚠ 真实服务器这时返回什么未实测；模拟接口返回成功和上一次的 msgid
            return ok(invaliduser="", invalidparty="", invalidtag="", unlicenseduser="", msgid=old[0])
        STATE["extra"]["dup"][key] = None   # 先占位，拿到 msgid 后再填

    STATE["extra"]["msg_seq"] += 1
    msgid = "MOCK_MSG_%06d_vcT8gGc7dFb4bxT35ONjBDz9" % STATE["extra"]["msg_seq"]
    if str(body.get("enable_duplicate_check", 0)) == "1":
        STATE["extra"]["dup"][json.dumps(body, ensure_ascii=False, sort_keys=True)] = (msgid, now)

    on = str(body.get("enable_id_trans", 0)) == "1"
    summary = _trans(_summary(t, part), on)
    delivered = []
    for uid in to:
        times = [x for x in STATE["extra"]["recv_times"].get(uid, []) if now - x < 3600]
        last_min = [x for x in times if now - x < 60]
        if len(last_min) >= PER_MINUTE:
            log(f"[丢弃] {uid} {name_of(uid)}  超过每分钟 {PER_MINUTE} 条（接口照常返回成功）")
            continue
        if len(times) >= PER_HOUR:
            log(f"[丢弃] {uid} {name_of(uid)}  超过每小时 {PER_HOUR} 条（接口照常返回成功）")
            continue
        times.append(now)
        STATE["extra"]["recv_times"][uid] = times
        delivered.append(uid)
        flag = "  [保密]" if str(body.get("safe", 0)) in ("1", "2") else ""
        log(f"[收到] {uid} {name_of(uid)}  {t}{flag}  {summary}")
    STATE["extra"]["messages"][msgid] = {"body": body, "to": delivered, "time": now, "recalled": False}
    return ok(invaliduser="|".join(inv_u), invalidparty="|".join(inv_p), invalidtag="|".join(inv_t),
              unlicenseduser="|".join(unlic), msgid=msgid)


@route("POST", "message/recall")
def recall(q, body, req):
    if not isinstance(body, dict):
        return err(47001, "data format error")
    mid = body.get("msgid")
    if not mid:
        return err(40035, "invalid parameter")               # ⚠
    m = STATE["extra"]["messages"].get(mid)
    if m is None:
        return err(40035, "invalid msgid")                    # ⚠ msgid 不存在时的错误码未实测
    if RECALL_EXPIRED or time.time() - m["time"] > 24 * 3600:
        return err(42052, "msgid expired")                    # 全局错误码 42052：仅可撤回 24 小时内的消息
    if m["recalled"]:
        return err(40035, "msg already recalled")             # ⚠ 撤回两次时的返回未实测
    m["recalled"] = True
    names = "、".join(f"{u} {name_of(u)}" for u in m["to"]) or "（没有人）"
    log(f"[撤回] {mid}  从这些人的会话里撤回：{names}")
    return ok()


# ---------------------------------------------------------------- 只有模拟接口才有的辅助接口
@route("GET", "mock/messages", need_token=False)
def list_messages(q, body, req):
    """列出模拟接口收到过的消息（只为调试，真实服务器没有这个接口）。"""
    return ok(messages=[{"msgid": k, "msgtype": v["body"].get("msgtype"), "to": v["to"], "recalled": v["recalled"]}
                        for k, v in STATE["extra"]["messages"].items()])
