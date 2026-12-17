"""第 13 章：user/list_id（获取成员ID列表）。"""
from core import route, ok, err, STATE


@route("POST", "user/list_id")
def list_id(q, body, req):
    body = body or {}
    limit = int(body.get("limit", 10000))
    if limit < 1 or limit > 10000:
        return err(40058, "invalid limit")
    records = [{"userid": u, "department": d} for u, d in STATE["membership"]]
    start = int(body.get("cursor") or 0) if str(body.get("cursor") or "0").isdigit() else 0
    end = min(start + limit, len(records))
    nxt = str(end) if end < len(records) else ""
    return ok(next_cursor=nxt, dept_user=records[start:end])
