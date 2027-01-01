# 写作环境变量（沙箱重置后按 tools/README.md 重建 /projects/sandbox/.tools）
T=/projects/sandbox/.tools
X=$T/x
export PATH=$X/usr/sbin:$X/usr/bin:$T/mysql84/bin:$PATH
export LD_LIBRARY_PATH=$X/usr/lib64:$T/mysql84/lib/private
export PYTHONPATH=$T/py
export HOME=$T/home
export XDG_DATA_DIRS=$X/usr/share:/usr/share
export GSETTINGS_SCHEMA_DIR=$X/usr/share/glib-2.0/schemas
export FONTCONFIG_FILE=$T/fonts.conf
export GDK_PIXBUF_MODULE_FILE=$T/loaders.cache
export GTK_PATH=$X/usr/lib64/gtk-3.0
export NO_AT_BRIDGE=1
export LANG=zh_CN.UTF-8
export JAVA_TOOL_OPTIONS="-Duser.home=$HOME -Duser.timezone=Asia/Shanghai"
export TZ=Asia/Shanghai
