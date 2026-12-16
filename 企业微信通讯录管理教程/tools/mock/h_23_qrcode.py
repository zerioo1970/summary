"""第 23 章：corp/get_join_qrcode（获取加入企业二维码，官方文档 91714）。

真实接口返回的 join_qrcode 是企业微信的地址：
  https://work.weixin.qq.com/wework_admin/genqrcode?action=join&vcode=...&r=hb_share_api_mjoin&qr_size=3
沙箱里的程序连的是模拟接口，下载企业微信的地址没有意义，所以这里返回一个本机地址
  http://127.0.0.1:端口/mock/join_qrcode.png?vcode=...&qr_size=N
由下面的 mock/join_qrcode.png 返回一张 PNG（像二维码的图案，扫不出内容），边长按文档的 size_type 对应尺寸。
"""
import struct, zlib, random
from core import route, ok, err

# 文档：1: 171 x 171; 2: 399 x 399; 3: 741 x 741; 4: 2052 x 2052
SIZES = {"1": 171, "2": 399, "3": 741, "4": 2052}
_cache = {}


def fake_qr_png(side):
    """画一张 side x side 的灰度 PNG：25x25 个方块，三个角有定位框，其余随机（固定种子）。"""
    if side in _cache:
        return _cache[side]
    n = 25
    rnd = random.Random(23)
    grid = [[rnd.random() < 0.45 for _ in range(n)] for _ in range(n)]

    def finder(r0, c0):
        for r in range(7):
            for c in range(7):
                edge = r in (0, 6) or c in (0, 6)
                core = 2 <= r <= 4 and 2 <= c <= 4
                grid[r0 + r][c0 + c] = edge or core
            # 定位框外面留一圈白
        for i in range(8):
            for (r, c) in ((r0 + 7, c0 + i), (r0 + i, c0 + 7), (r0 - 1, c0 + i), (r0 + i, c0 - 1)):
                if 0 <= r < n and 0 <= c < n and not (r0 <= r < r0 + 7 and c0 <= c < c0 + 7):
                    grid[r][c] = False

    finder(0, 0)
    finder(0, n - 7)
    finder(n - 7, 0)
    quiet = 2                      # 四周留白的方块数
    cell = side / (n + 2 * quiet)
    rows = []
    for y in range(side):
        gy = int(y / cell) - quiet
        line = bytearray([0])      # 每行开头的过滤类型 0
        for x in range(side):
            gx = int(x / cell) - quiet
            black = 0 <= gy < n and 0 <= gx < n and grid[gy][gx]
            line.append(0 if black else 255)
        rows.append(bytes(line))
    raw = b"".join(rows)

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)

    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", side, side, 8, 0, 0, 0, 0)) \
        + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    _cache[side] = png
    return png


@route("GET", "corp/get_join_qrcode")
def join_qrcode(q, body, req):
    size = q.get("size_type", ["2"])[0]   # 文档没写不传时的默认尺寸，这里按 2 处理
    if size not in SIZES:
        return err(40058, "invalid size_type")   # 真实服务器对非法 size_type 的处理没有核实
    host = req.headers.get("Host", "127.0.0.1")
    return ok(join_qrcode=f"http://{host}/mock/join_qrcode.png?vcode=3db1fab03118ae2aa1544cb9abe84&r=hb_share_api_mjoin&qr_size={size}")


@route("GET", "mock/join_qrcode.png", need_token=False)
def join_qrcode_png(q, body, req):
    size = q.get("qr_size", ["2"])[0]
    side = SIZES.get(size, 399)
    return 200, {"Content-Type": "image/png"}, fake_qr_png(side)
