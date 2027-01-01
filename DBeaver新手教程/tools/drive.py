"""按动作文件操作 Xvfb 里的 DBeaver 并截图（python-xlib + XTEST + Pillow）。

动作文件每行一个动作，# 开头是注释：
  sleep 秒
  waitwin 正则 [超时秒]      等到标题匹配的窗口出现并激活
  wins                       打印所有窗口标题和位置
  key 组合键                 如 ctrl+shift+n、Return、Tab、alt+f、F5
  type 文字                  逐字输入（只支持 ASCII）
  click X Y [右]             点击（屏幕坐标）；最后写「右」是右键
  dclick X Y                 双击
  wclick X Y                 相对当前活动窗口左上角点击
  shot 名字 [x y w h]        整屏或指定区域截图，存 $T/shots/名字.png
  wshot 名字 [边距]          只截当前活动窗口（含标题栏）
"""
import os, re, sys, time
from Xlib import X, XK, display
from Xlib.ext import xtest
from PIL import Image

T = os.environ.get("T", "/projects/sandbox/.tools")
SHOTS = os.path.join(T, "shots")
d = None
for _ in range(60):
    try:
        d = display.Display(os.environ.get("DISPLAY", ":9"))
        break
    except Exception:
        time.sleep(0.5)
root = d.screen().root
NET_NAME = d.intern_atom("_NET_WM_NAME")
UTF8 = d.intern_atom("UTF8_STRING")
NET_ACTIVE = d.intern_atom("_NET_ACTIVE_WINDOW")
NET_CLIENTS = d.intern_atom("_NET_CLIENT_LIST")


def title(w):
    try:
        p = w.get_full_property(NET_NAME, UTF8)
        if p:
            return p.value.decode("utf-8", "replace")
        n = w.get_wm_name()
        return n or ""
    except Exception:
        return ""


def clients():
    p = root.get_full_property(NET_CLIENTS, X.AnyPropertyType)
    if not p:
        return []
    return [d.create_resource_object("window", i) for i in p.value]


def frame_geom(w):
    """返回含标题栏的可见窗口外框 (x, y, w, h)，不含阴影。"""
    ext = w.get_full_property(d.intern_atom("_NET_FRAME_EXTENTS"), X.AnyPropertyType)
    if ext:
        l, r, t, b = ext.value
        g = w.get_geometry()
        c = w.translate_coords(root, 0, 0)
        return -c.x - l, -c.y - t, g.width + l + r, g.height + t + b
    return raw_frame(w)


def raw_frame(w):
    f = w
    while True:
        q = f.query_tree()
        if q.parent == root or q.parent.id == root.id:
            break
        f = q.parent
    g = f.get_geometry()
    t = f.translate_coords(root, 0, 0)
    return -t.x, -t.y, g.width, g.height


def active():
    p = root.get_full_property(NET_ACTIVE, X.AnyPropertyType)
    if p and p.value[0]:
        return d.create_resource_object("window", p.value[0])
    return None


def activate(w):
    ev_data = [2, X.CurrentTime, 0, 0, 0]
    from Xlib.protocol import event
    e = event.ClientMessage(window=w, client_type=NET_ACTIVE, data=(32, ev_data))
    root.send_event(e, event_mask=X.SubstructureRedirectMask | X.SubstructureNotifyMask)
    d.flush()


def keycode(name):
    if len(name) == 1:
        ks = XK.string_to_keysym(name)
        if ks == 0:
            ks = ord(name)
    else:
        ks = XK.string_to_keysym(name)
    if ks == 0:
        raise SystemExit("未知按键 " + name)
    return d.keysym_to_keycode(ks), ks


MOD = {"ctrl": "Control_L", "shift": "Shift_L", "alt": "Alt_L", "super": "Super_L"}


def press(combo):
    parts = combo.split("+")
    mods = [d.keysym_to_keycode(XK.string_to_keysym(MOD[m])) for m in parts[:-1]]
    kc, _ = keycode(parts[-1])
    for m in mods:
        xtest.fake_input(d, X.KeyPress, m)
    xtest.fake_input(d, X.KeyPress, kc)
    xtest.fake_input(d, X.KeyRelease, kc)
    for m in reversed(mods):
        xtest.fake_input(d, X.KeyRelease, m)
    d.sync()
    time.sleep(0.08)


SPECIAL = {" ": "space", "\t": "Tab", "\n": "Return"}


def typetext(s):
    shift = d.keysym_to_keycode(XK.string_to_keysym("Shift_L"))
    for ch in s:
        name = SPECIAL.get(ch)
        ks = XK.string_to_keysym(name) if name else XK.string_to_keysym(ch)
        if ks == 0:
            ks = ord(ch)
        kc = d.keysym_to_keycode(ks)
        need_shift = False
        if kc == 0:
            raise SystemExit("不能输入字符 %r" % ch)
        if d.keycode_to_keysym(kc, 0) != ks:
            need_shift = True
        if need_shift:
            xtest.fake_input(d, X.KeyPress, shift)
        xtest.fake_input(d, X.KeyPress, kc)
        xtest.fake_input(d, X.KeyRelease, kc)
        if need_shift:
            xtest.fake_input(d, X.KeyRelease, shift)
        d.sync()
        time.sleep(0.02)


def click(x, y, button=1, n=1):
    xtest.fake_input(d, X.MotionNotify, x=x, y=y)
    d.sync()
    time.sleep(0.15)
    for _ in range(n):
        xtest.fake_input(d, X.ButtonPress, button)
        xtest.fake_input(d, X.ButtonRelease, button)
        d.sync()
        time.sleep(0.05)


def grab(box=None):
    g = root.get_geometry()
    raw = root.get_image(0, 0, g.width, g.height, X.ZPixmap, 0xFFFFFFFF)
    im = Image.frombytes("RGB", (g.width, g.height), raw.data, "raw", "BGRX")
    if box:
        x, y, w, h = box
        im = im.crop((max(x, 0), max(y, 0), min(x + w, g.width), min(y + h, g.height)))
    return im


def save(im, name):
    os.makedirs(SHOTS, exist_ok=True)
    p = os.path.join(SHOTS, name + ".png")
    im.save(p)
    print("截图", p, im.size)


def run(lines):
    for raw in lines:
        line = raw.strip()
        if not line or line.startswith("#"):
            continue
        cmd, _, arg = line.partition(" ")
        a = arg.split()
        if cmd == "sleep":
            time.sleep(float(a[0]))
        elif cmd == "waitwin":
            pat = re.compile(a[0])
            limit = float(a[1]) if len(a) > 1 else 60
            t0 = time.time()
            while True:
                hit = [w for w in clients() if pat.search(title(w))]
                if hit:
                    activate(hit[-1])
                    time.sleep(0.5)
                    print("窗口出现", title(hit[-1]), "%.1fs" % (time.time() - t0))
                    break
                if time.time() - t0 > limit:
                    print("等待超时", a[0], [title(w) for w in clients()])
                    break
                time.sleep(0.5)
        elif cmd == "wins":
            for w in clients():
                print("窗口", repr(title(w)), frame_geom(w))
            aw = active()
            print("活动窗口", repr(title(aw)) if aw else None)
        elif cmd == "key":
            for c in a:
                press(c)
        elif cmd == "type":
            typetext(arg)
        elif cmd in ("click", "dclick"):
            click(int(a[0]), int(a[1]), 3 if len(a) > 2 and a[2] == "右" else 1, 2 if cmd == "dclick" else 1)
        elif cmd == "wclick":
            aw = active()
            fx, fy, _, _ = frame_geom(aw)
            click(fx + int(a[0]), fy + int(a[1]), 3 if len(a) > 2 and a[2] == "右" else 1)
        elif cmd == "shot":
            box = tuple(int(v) for v in a[1:5]) if len(a) >= 5 else None
            save(grab(box), a[0])
        elif cmd == "wshot":
            aw = active()
            m = int(a[1]) if len(a) > 1 else 0
            x, y, w, h = frame_geom(aw)
            save(grab((x - m, y - m, w + 2 * m, h + 2 * m)), a[0])
        else:
            raise SystemExit("未知动作 " + line)


run(open(sys.argv[1], encoding="utf-8").read().splitlines())
