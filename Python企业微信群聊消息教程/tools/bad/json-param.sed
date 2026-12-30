s/^    data=json.dumps(body, ensure_ascii=False).encode("utf-8"),$/    json=body,/
/^    headers=/d
