#!/bin/bash
# 把标准输入里的每一行当成键盘输入，交给一个真正的交互式登录 bash（在伪终端里），打印屏幕上看到的内容（去掉颜色）。
# 用法：printf 'ls\nexit\n' | tools/sess.sh        （以 zhang 运行，TERM=xterm-256color，宽 80 列）
# 行里的 ^C 会被换成 Ctrl+C；行 #sleep N 表示停 N 秒再输入下一行；
# 行 "#b 内容" 按 printf %b 原样发送、不自动加回车（可以发 \t Tab、\x12 Ctrl+R、\e[A 上箭头、\r 回车）。
T=/projects/sandbox/.tools
sed 's/\^C/\x03/g' > $T/uhome/.sess_in
cat > $T/uhome/.sess_run <<'EOS'
#!/bin/bash
export TERM=xterm-256color
cd ~
( sleep 0.6
  while IFS= read -r l; do
    case "$l" in "#sleep "*) sleep "${l#\#sleep }"; continue;;
      "#b "*) printf '%b' "${l#\#b }"; sleep 0.6; continue;; esac
    printf '%s\r' "$l"; sleep 0.5
  done < ~/.sess_in ) | script -qfc "stty cols 80 rows 30; exec -a -bash bash -i" /dev/null
EOS
sed -i 's|script -qfc "stty cols 80 rows 30; exec -a -bash bash -i"|script -qfc "stty cols 80 rows 30; exec bash -c \\"exec -a -bash bash -i\\""|' $T/uhome/.sess_run
$T/urun.sh 'bash ~/.sess_run' 2>/dev/null \
 | python3 -c 'import re,sys; t=sys.stdin.buffer.read().decode("utf-8","replace"); t=re.sub(r"\x1b\][^\x07\x1b]*(\x07|\x1b\\)","",t); t=re.sub(r"\x1b\[[0-9;?]*[A-Za-z]","",t); t=re.sub(r"\x1b[()][A-Z0-9]","",t); t=t.replace("\a","");
t=re.sub(r"\x1b\[[0-9]*P","",t)
while "\x08" in t:
  n=re.sub(r"[^\n\x08]\x08","",t,count=1)
  t=n if n!=t else t.replace("\x08","")
t=t.replace("\r",""); sys.stdout.write(t.expandtabs())' 
rm -f $T/uhome/.sess_in $T/uhome/.sess_run
