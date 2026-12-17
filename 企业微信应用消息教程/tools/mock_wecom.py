"""模拟企业微信服务端接口，用来实测教程代码的逻辑。

启动：python3 tools/mock_wecom.py（端口用环境变量 MOCK_PORT，默认 18080）
核心和示例数据在 tools/mock/core.py，各章的接口在 tools/mock/h_*.py。
"""
import importlib, pathlib, sys

here = pathlib.Path(__file__).resolve().parent / "mock"
sys.path.insert(0, str(here))
import core  # noqa: E402

for f in sorted(here.glob("h_*.py")):
    importlib.import_module(f.stem)

core.serve()
