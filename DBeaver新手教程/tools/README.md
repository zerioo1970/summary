# 写作和实测工具

这些工具用于实测 DBeaver 26.3.1 + MySQL 8.4.13，并生成正文图片。读者学习本教程时不需要运行它们。

## 沙箱里的组件

沙箱重置后需要在 `/projects/sandbox/.tools/` 重建：

- `dbeaver/`：DBeaver Community 26.3.1 Linux tar 包。用于核实菜单、窗口和实际行为；正文只写 Windows 11。
- `mysql84/`：MySQL 8.4.13 minimal tar 包。
- `data84/`：由 `mysqld --initialize-insecure` 建的测试数据目录。
- `x/`：从 Amazon Linux RPM 解出的 Xvfb、GTK 3、Metacity、字体、图标和依赖。
- `py/`：python-xlib 与 Pillow。
- `fonts.conf`：让界面和 HTML 图片使用 Noto Sans CJK SC。

`run.sh` 在独立网络命名空间里启动 MySQL、Xvfb、Metacity 和 DBeaver。命名空间把 `192.168.1.60` 配成数据库服务器地址，把 `192.168.1.20` 配成客户端来源地址，不会改宿主机网络。

```bash
bash tools/run.sh 动作文件 [初始化.sql]
```

`drive.py` 按动作文件点击、输入和截图。每条命令最长 3 分钟，不能让图形程序一直等待。

## 原理图

图片源文件在 `tools/fig/src/`，共用样式是 `tools/fig/common.css`。使用沙箱自带的 Chromium headless shell，以 `1200 × 760` 生成 PNG 到 `docs/images/`。

每次改图后要检查：

1. 中文没有缺字；
2. 图片不需要放大就能看清；
3. 没有文字溢出或被裁掉；
4. 正文图号连续。

## 章节检查

```bash
python3 tools/check.py 1
```

检查章节固定结构、图片文件、图号和常见问题的五个要素。

## 带代码的正文

第 3 章起，带完整代码的章节可以放在 `tools/tpl/`，用占位符引用 `code/`：

```text
{{code:sql/01-create-shop-demo.sql}}
```

渲染：

```bash
python3 tools/render.py 第03章-确认服务器和练习账号
```

这样正文代码块与落盘脚本保持一致。正文修改要先改模板再重新渲染。
