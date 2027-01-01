# 第 5 章测量方法

- `oobe.py 场景`：在 `.tools/u2604-oobe`（u2604 的 reflink 副本，删掉了 zhang，uutils 链接改成 GNU 版，/dev/null 换成普通文件）里用伪终端运行 `/usr/lib/wsl/wsl-setup`。场景 ok / bad / weak / empty。每次运行前先：
  `chroot $O /usr/sbin/userdel -r zhang; sed -i '/^\[user\]/,$d' $O/etc/wsl.conf; : > $O/dev/null`
- 登录后的欢迎信息：`urun.sh 'printf "exit\n" | (exec -a -bash bash -i)'`（先以 root 运行一次 `run-parts --lsbsysinit /etc/update-motd.d` 生成内容）。
- CRLF 报错：`printf "#!/bin/bash\r\necho hello\r\n" > crlf.sh` 后运行。
