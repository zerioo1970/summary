# 第 2-7 章 写第一个 Shell 脚本

## 这一章解决什么问题

到这里你已经会敲不少命令了，也会发现有些事每次都是同样的几步：改配置前先 `cp` 一份带日期的备份；每天看一眼日志里访问最多的 IP。每次手敲既慢又容易漏一步、敲错一个字母。把这几条命令写进一个文件，以后敲一个名字就全部执行，这个文件就是 Shell 脚本，作用相当于 Windows 上的 `.bat` 或 `.ps1`。这一章从三行的脚本写起，加上参数、判断和循环，最后写成一个真正能用的"配置文件备份"工具，并让它出错时立刻停下，不往下乱执行。

## 开始之前

- 上一章你已经会了：变量和 `export`、PATH、`~/bin`、`.bashrc`。
- 前面几章的这些也要用到：用 nano 新建和保存文件（第 2-4 章），`>`、`2>`、`/dev/null`、管道（第 2-5 章），退出码 `$?`（第 2-1 章）。
- 需要的环境：`ssh web01` 登录服务器（也可以在 WSL 里做）。
- 本章的脚本放在 `~/scripts` 目录里，完整文件也在仓库的 [code/02-07](../../code/02-07/) 里。
- 本章的新概念有三个：**脚本文件**（第一行 `#!/bin/bash`、执行权限）、**参数和退出码**（`$1`、`$#`、`exit`、`&&`、`||`）、**判断和循环**（`if`、`for`），出错就停的 `set -euo pipefail` 作为写脚本的固定开头一起讲。

本章的输出都在 Ubuntu 26.04.1 里实测，时间以你执行时为准。

---

## 2-7.1 第一个脚本：三条命令放进一个文件

### 步骤

1. 建目录，用 nano 新建脚本：

   ```bash
   ubuntu@web01:~$ mkdir -p ~/scripts
   ubuntu@web01:~$ cd ~/scripts
   ubuntu@web01:~/scripts$ nano hello.sh
   ```

2. 在 nano 里输入（或复制粘贴）下面的内容，`Ctrl+O` 回车保存，`Ctrl+X` 退出：

   ```bash
   #!/bin/bash
   # ~/scripts/hello.sh：第一个脚本，依次执行三条命令
   echo "现在是：$(date '+%Y-%m-%d %H:%M:%S')"
   echo "我是：$(whoami)，在主机 $(hostname) 上"
   echo "当前目录：$PWD"
   ```

   逐行看：

   | 行 | 作用 |
   |---|---|
   | `#!/bin/bash` | **必须是文件的第一行**，告诉系统"用 `/bin/bash` 来执行这个文件"。`#!` 读作 shebang |
   | `# ……` | 注释，bash 不执行。写清楚这个脚本是干什么的 |
   | `$(命令)` | **命令替换**：先执行括号里的命令，把它的输出放到这里。`$(whoami)` 会变成 `ubuntu` |
   | `$PWD` | 上一章讲的变量 |

3. 运行：

   ```bash
   ubuntu@web01:~/scripts$ ./hello.sh
   ```

   实测：

   ```text
   -bash: ./hello.sh: Permission denied
   ```

   "权限不足"：新建的文件默认不能执行。看一下权限：

   ```bash
   ubuntu@web01:~/scripts$ ls -l hello.sh
   -rw-r--r-- 1 ubuntu ubuntu 207 Nov 30 19:19 hello.sh
   ```

   只有 `rw`（读、写），没有 `x`（执行）。

4. 加上执行权限，再运行：

   ```bash
   ubuntu@web01:~/scripts$ chmod +x hello.sh
   ubuntu@web01:~/scripts$ ls -l hello.sh
   -rwxr-xr-x 1 ubuntu ubuntu 207 Nov 30 19:19 hello.sh
   ubuntu@web01:~/scripts$ ./hello.sh
   现在是：2026-11-30 19:19:36
   我是：ubuntu，在主机 web01 上
   当前目录：/home/ubuntu/scripts
   ```

   （实测。）权限里多了 `x`，脚本能运行了。权限的细节在第 3-3 章讲。

**看到什么算做对**：输出三行，第二行是你的用户名和 `web01`。

![运行脚本时发生了什么](image/2-7-01-脚本怎么运行.png)

### 运行脚本的几种写法

| 写法 | 需要 `x` 权限吗 | 说明 |
|---|---|---|
| `./hello.sh` | 要 | 最常用。`./` 表示当前目录（上一章讲过，不写就不在当前目录找） |
| `~/scripts/hello.sh` | 要 | 写完整路径，在哪个目录下都能运行 |
| `bash hello.sh` | **不要** | 直接让 bash 读这个文件。实测在没加 `x` 之前也能运行 |
| `hello.sh` | 要 | 只有脚本所在目录在 PATH 里才行。实测在 `~/scripts` 里直接敲报 `command not found` |

想敲名字就运行，把脚本放进 `~/bin`（上一章），或者把 `~/scripts` 加进 PATH。

### 改坏一处试试：在 Windows 上写好再传上来

在 Windows 记事本里写好脚本、传到服务器上，常常运行不了。用 `printf` 造一个带 Windows 换行符的脚本试试，实测：

```text
ubuntu@web01:~/scripts$ printf '#!/bin/bash\r\necho hi\r\n' > win.sh
ubuntu@web01:~/scripts$ chmod +x win.sh
ubuntu@web01:~/scripts$ ./win.sh
-bash: ./win.sh: /bin/bash^M: bad interpreter: No such file or directory
```

Windows 的每行末尾是 `\r\n` 两个字符，Linux 只有 `\n`。多出来的 `\r`（屏幕上显示成 `^M`）让第一行变成了 `/bin/bash\r`，系统找不到这个程序。用 `file` 命令可以看出来：

```text
ubuntu@web01:~/scripts$ file win.sh
win.sh: Bourne-Again shell script, ASCII text executable, with CRLF line terminators
```

`with CRLF line terminators` 就是"用的是 Windows 换行符"。去掉 `\r` 就好了：

```text
ubuntu@web01:~/scripts$ sed -i 's/\r$//' win.sh
ubuntu@web01:~/scripts$ file win.sh
win.sh: Bourne-Again shell script, ASCII text executable
ubuntu@web01:~/scripts$ ./win.sh
hi
ubuntu@web01:~/scripts$ rm win.sh
```

`sed -i 's/\r$//' 文件` 的意思是"把每行末尾的 `\r` 替换成空"。**最省事的办法是直接在服务器上用 nano 写脚本**；在 Windows 上写的话，用 VS Code 之类的编辑器，把右下角的换行符设置从 `CRLF` 改成 `LF` 再保存。

---

## 2-7.2 变量和命令替换

上一章学的变量在脚本里一样用。在命令行里试一下（实测）：

```bash
ubuntu@web01:~/scripts$ name=web01
ubuntu@web01:~/scripts$ echo "主机：$name"
主机：web01
ubuntu@web01:~/scripts$ echo '主机：$name'
主机：$name
ubuntu@web01:~/scripts$ today=$(date +%F)
ubuntu@web01:~/scripts$ echo "今天是 $today"
今天是 2026-11-30
ubuntu@web01:~/scripts$ files=$(ls ~/practice | wc -l)
ubuntu@web01:~/scripts$ echo "practice 里有 $files 项"
practice 里有 3 项
```

| 写法 | 意思 |
|---|---|
| `变量=值` | 赋值，等号两边不能有空格 |
| `变量=$(命令)` | 把命令的输出存进变量 |
| `"…$变量…"` | 双引号里会替换变量 |
| `'…$变量…'` | 单引号里原样输出 |

**在脚本里，用到变量的地方一律加双引号**，写成 `"$file"` 而不是 `$file`。理由在下一节的"改坏一处试试"里。

---

## 2-7.3 参数：让脚本处理不同的文件

运行脚本时跟在后面的词就是参数，脚本里用 `$1`、`$2` 取出来。

### 步骤

1. 新建 `args.sh`，内容如下（用 nano 写，或者直接执行这条 `printf` 生成）：

   ```bash
   ubuntu@web01:~/scripts$ printf '#!/bin/bash\necho "脚本名：$0"\necho "第一个参数：$1"\necho "第二个参数：$2"\necho "参数个数：$#"\n' > args.sh
   ubuntu@web01:~/scripts$ chmod +x args.sh
   ubuntu@web01:~/scripts$ cat args.sh
   #!/bin/bash
   echo "脚本名：$0"
   echo "第一个参数：$1"
   echo "第二个参数：$2"
   echo "参数个数：$#"
   ```

2. 带两个参数运行，实测：

   ```bash
   ubuntu@web01:~/scripts$ ./args.sh app.conf 8080
   脚本名：./args.sh
   第一个参数：app.conf
   第二个参数：8080
   参数个数：2
   ```

3. 不带参数运行，实测：

   ```bash
   ubuntu@web01:~/scripts$ ./args.sh
   脚本名：./args.sh
   第一个参数：
   第二个参数：
   参数个数：0
   ```

   没给的参数就是空的，不报错。所以脚本要自己检查参数够不够（2-7.5 节）。

| 写法 | 意思 |
|---|---|
| `$0` | 脚本自己的名字 |
| `$1`、`$2` …… | 第 1、2 …… 个参数 |
| `$#` | 参数个数 |
| `"$@"` | 全部参数，每个保持独立（2-7.6 节用） |

### 改坏一处试试：带空格的参数

实测：

```bash
ubuntu@web01:~/scripts$ ./args.sh "my file.txt"
脚本名：./args.sh
第一个参数：my file.txt
第二个参数：
参数个数：1
ubuntu@web01:~/scripts$ ./args.sh my file.txt
脚本名：./args.sh
第一个参数：my
第二个参数：file.txt
参数个数：2
```

不加引号，空格把一个文件名拆成了两个参数（和第 2-2 章 `rm my notes.txt` 是同一个原因）。脚本里面也一样：如果写成 `cp $1 $1.bak`，`$1` 的值里有空格时就会被拆开。**所以脚本里写 `"$1"`、`"$file"`，用双引号括起来。**

---

## 2-7.4 退出码：成功还是失败

第 2-1 章讲过，每条命令结束时留下一个退出码：`0` 是成功，不是 `0` 就是失败。实测：

```bash
ubuntu@web01:~/scripts$ ls ~/practice > /dev/null
ubuntu@web01:~/scripts$ echo $?
0
ubuntu@web01:~/scripts$ ls ~/nosuch
ls: cannot access '/home/ubuntu/nosuch': No such file or directory
ubuntu@web01:~/scripts$ echo $?
2
```

### `&&` 和 `||`：根据成功失败决定下一步

![&& 和 ||](image/2-7-02-与或.png)

| 写法 | 意思 |
|---|---|
| `命令1 && 命令2` | 命令 1 **成功**了才执行命令 2 |
| `命令1 \|\| 命令2` | 命令 1 **失败**了才执行命令 2 |

实测：

```bash
ubuntu@web01:~/scripts$ ls ~/practice > /dev/null && echo 成功
成功
ubuntu@web01:~/scripts$ ls ~/nosuch 2>/dev/null && echo 成功
ubuntu@web01:~/scripts$ ls ~/nosuch 2>/dev/null || echo 失败了
失败了
```

第二条：`ls` 失败了，`echo 成功` 没有执行。

最实用的场景是"进入目录成功了才继续"，实测：

```bash
ubuntu@web01:~/scripts$ mkdir -p ~/tmpdir && cd ~/tmpdir && pwd
/home/ubuntu/tmpdir
ubuntu@web01:~/tmpdir$ cd ~/scripts
ubuntu@web01:~/scripts$ rmdir ~/tmpdir
```

用 `;` 连接的话不管成功失败都会往下执行；用 `&&` 连接的话，任何一步失败就停在那里。2-7.7 节会看到，"失败了还往下执行"在脚本里有多危险。

### 判断文件在不在：`[ ]`

`[ 条件 ]` 本身是一个命令：条件成立时退出码是 0，不成立时是 1。实测：

```bash
ubuntu@web01:~/scripts$ [ -f ~/practice/site/app.conf ] && echo 文件存在
文件存在
ubuntu@web01:~/scripts$ [ -f ~/practice/site/nosuch ] || echo 文件不存在
文件不存在
ubuntu@web01:~/scripts$ [ -d ~/practice ] && echo 是目录
是目录
```

常用的条件：

| 条件 | 成立的情况 |
|---|---|
| `[ -f 路径 ]` | 是一个存在的普通文件 |
| `[ -d 路径 ]` | 是一个存在的目录 |
| `[ -e 路径 ]` | 存在（文件、目录都行） |
| `[ ! -f 路径 ]` | **不**是存在的文件（`!` 表示"不"） |
| `[ "$a" = "$b" ]` | 两个字符串相同（`!=` 不同） |
| `[ "$n" -eq 3 ]` | 数字相等；`-ne` 不等、`-gt` 大于、`-lt` 小于、`-ge` 大于等于、`-le` 小于等于 |
| `[ -z "$a" ]` | 字符串为空 |

### 改坏一处试试：`[ ]` 里的空格

`[` 是一个命令名，所以它和后面的内容之间必须有空格，`]` 前面也要有空格。实测：

```text
ubuntu@web01:~/scripts$ [-f ~/practice/site/app.conf]
-bash: [-f: command not found
```

bash 去找一个叫 `[-f` 的命令，当然找不到。

更隐蔽的是 `-f` 后面少了空格：

```text
ubuntu@web01:~/scripts$ [ -f~/practice/site/app.conf ]
ubuntu@web01:~/scripts$ echo $?
0
```

**不报错，而且结果是"成立"**（退出码 0）。`-f~/practice/…` 被当成了一个普通字符串，而 `[ 非空字符串 ]` 永远成立。换成一个不存在的文件，它也会说"成立"，这种错误最难发现。**`[`、`]`、`-f` 前后都要空格。**

---

## 2-7.5 `if`：根据条件做不同的事

### 格式

```bash
if [ 条件 ]; then
    条件成立时执行的命令
else
    条件不成立时执行的命令
fi
```

`fi` 是 `if` 倒过来写，表示结束。`else` 那部分不需要的话可以省略。

### 最小例子

```bash
ubuntu@web01:~/scripts$ printf '#!/bin/bash\nif [ -f "$1" ]; then\n    echo "$1 存在"\nelse\n    echo "$1 不存在"\nfi\n' > check.sh
ubuntu@web01:~/scripts$ chmod +x check.sh
ubuntu@web01:~/scripts$ cat check.sh
#!/bin/bash
if [ -f "$1" ]; then
    echo "$1 存在"
else
    echo "$1 不存在"
fi
```

运行，实测：

```bash
ubuntu@web01:~/scripts$ ./check.sh ~/practice/site/app.conf
/home/ubuntu/practice/site/app.conf 存在
ubuntu@web01:~/scripts$ ./check.sh ~/practice/site/nosuch
/home/ubuntu/practice/site/nosuch 不存在
```

### 写错了先检查语法

`bash -n 脚本` 只检查语法、不执行。故意少写 `then` 和 `fi`，实测：

```text
ubuntu@web01:~/scripts$ printf 'if [ 1 = 1 ]\necho x\n' > bad.sh
ubuntu@web01:~/scripts$ bash -n bad.sh
bad.sh: line 3: syntax error: unexpected end of file from `if' command on line 1
ubuntu@web01:~/scripts$ rm bad.sh
```

"第 3 行：语法错误，第 1 行的 `if` 还没结束文件就完了"。语法正确时什么都不输出。改完脚本、交给定时任务之前，先 `bash -n` 一下。

---

## 2-7.6 `for`：对一批东西逐个做同样的事

### 格式

```bash
for 变量 in 列表; do
    对每一项执行的命令（用 $变量 取当前这一项）
done
```

### 最小例子

实测：

```bash
ubuntu@web01:~/scripts$ for f in a b c; do echo "处理 $f"; done
处理 a
处理 b
处理 c
ubuntu@web01:~/scripts$ for i in 1 2 3; do echo "第 $i 次"; done
第 1 次
第 2 次
第 3 次
```

列表可以是通配符，这是最常用的写法，实测：

```bash
ubuntu@web01:~/scripts$ for f in ~/practice/site/*.conf*; do echo "找到：$f"; done
找到：/home/ubuntu/practice/site/app.conf
找到：/home/ubuntu/practice/site/app.conf.bak
```

`for` 也可以写成多行，写在脚本里更清楚：

```bash
for f in ~/practice/site/*.conf*; do
    echo "找到：$f"
done
```

| 列表的写法 | 循环的是 |
|---|---|
| `a b c` | 这几个词 |
| `~/practice/site/*.conf` | 匹配的文件 |
| `"$@"` | 脚本收到的全部参数 |
| `$(命令)` | 命令输出的每个词 |

---

## 2-7.7 出错就停：`set -euo pipefail`

### 不加会怎样

bash 脚本默认**出错了也继续往下执行**。看这个脚本（实测）：

```bash
ubuntu@web01:~/scripts$ cat nosete.sh
#!/bin/bash
cd /nosuchdir
echo "现在在 $PWD，接着删除这里的 *.tmp"
ubuntu@web01:~/scripts$ ./nosete.sh
./nosete.sh: line 2: cd: /nosuchdir: No such file or directory
现在在 /home/ubuntu/scripts，接着删除这里的 *.tmp
```

`cd` 失败了，脚本照样往下走，而且**还在原来的目录里**。如果第 3 行是 `rm *.tmp`，删的就是错误目录下的文件；如果是 `rm -rf *`，后果不堪设想。

（`nosete.sh` 和下面的 `sete.sh`、`setu.sh` 只是演示，用 nano 照着写就行，演示完删掉。）

### 加上 `set -e`

```bash
ubuntu@web01:~/scripts$ cat sete.sh
#!/bin/bash
set -e
cd /nosuchdir
echo "现在在 $PWD，接着删除这里的 *.tmp"
ubuntu@web01:~/scripts$ ./sete.sh
./sete.sh: line 3: cd: /nosuchdir: No such file or directory
ubuntu@web01:~/scripts$ echo $?
1
```

（实测。）`cd` 失败后脚本立即结束，后面的 `echo` 没有执行，退出码是 1。

### `set -u`：变量名写错了就报错

上一章讲过，拼错的变量是空的、不报错。在脚本里这很危险，实测：

```bash
ubuntu@web01:~/scripts$ cat nosetu.sh
#!/bin/bash
echo "备份到 $bakdir/app.conf"
ubuntu@web01:~/scripts$ bash nosetu.sh
备份到 /app.conf
```

`$bakdir` 没赋值，路径变成了 `/app.conf`，直接写到根目录去了。加上 `set -u`：

```bash
ubuntu@web01:~/scripts$ cat setu.sh
#!/bin/bash
set -u
echo "备份到 $bakdir/app.conf"
ubuntu@web01:~/scripts$ bash setu.sh
setu.sh: line 3: bakdir: unbound variable
```

（实测。）"变量 `bakdir` 没有赋值"，脚本停止。

清理演示文件：

```bash
ubuntu@web01:~/scripts$ rm -f nosete.sh sete.sh nosetu.sh setu.sh
```

### 固定写法

**每个脚本的第二行都写上**：

```bash
set -euo pipefail
```

| 部分 | 作用 |
|---|---|
| `-e` | 任何一条命令失败（退出码不是 0），脚本立即停止 |
| `-u` | 用到没赋值的变量，算出错，停止 |
| `-o pipefail` | 管道里任何一段失败，整个管道就算失败（默认只看最后一段） |

**什么时候 `set -e` 会挡路**：有些命令"失败"是正常的，比如 `grep` 没找到时退出码是 1。在 `set -e` 的脚本里，这样的命令要写成 `grep … || true`（失败了也当成功），或者放在 `if` 的条件里（`if` 条件里的失败不会触发停止）。

---

## 2-7.8 实战：配置文件备份脚本

把前面学的拼起来，写一个改配置前用的备份工具：`backup-conf.sh 文件`，就在同一个目录下生成 `文件.bak.年月日-时分秒`。

### 步骤

1. 用 nano 新建：

   ```bash
   ubuntu@web01:~/scripts$ nano backup-conf.sh
   ```

2. 输入下面的内容，保存退出（也在仓库 [code/02-07/backup-conf.sh](../../code/02-07/backup-conf.sh) 里）：

   ```bash
   #!/bin/bash
   # ~/scripts/backup-conf.sh：改配置文件之前，先给它做一份带日期时间的备份
   # 用法：backup-conf.sh 文件路径
   # 例子：backup-conf.sh ~/practice/site/app.conf

   # 任何一条命令出错就停止；用到没赋值的变量也算出错；管道里任何一段出错也算出错
   set -euo pipefail

   # 没给参数时，提示用法并以退出码 1 结束
   if [ $# -ne 1 ]; then
       echo "用法：$0 文件路径" >&2
       exit 1
   fi

   file="$1"

   # 文件不存在就不备份，免得生成一个空的"备份"
   if [ ! -f "$file" ]; then
       echo "错误：文件不存在：$file" >&2
       exit 2
   fi

   # 备份文件名：原文件名.bak.年月日-时分秒，例如 app.conf.bak.20261130-191530
   stamp=$(date '+%Y%m%d-%H%M%S')
   backup="${file}.bak.${stamp}"

   # -a 保留原文件的时间和权限（第 2-2 章）
   cp -a "$file" "$backup"
   echo "已备份：$file -> $backup"
   ```

   新出现的写法：

   | 写法 | 意思 |
   |---|---|
   | `[ $# -ne 1 ]` | 参数个数不等于 1 |
   | `echo "…" >&2` | 把这句话送到**标准错误**（第 2-5 章）。提示、报错信息应该走标准错误，别人用 `> 文件` 保存结果时不会混进去 |
   | `exit 1`、`exit 2` | 立刻结束脚本，并设定退出码。不同的错误用不同的数字，调用的人可以用 `$?` 区分 |
   | `${file}` | 第 2-6 章讲的花括号，把变量名和后面的 `.bak` 分开 |

3. 加执行权限，先检查语法：

   ```bash
   ubuntu@web01:~/scripts$ chmod +x backup-conf.sh
   ubuntu@web01:~/scripts$ bash -n backup-conf.sh && echo 语法没问题
   语法没问题
   ```

4. 试三种情况，实测：

   不给参数：

   ```bash
   ubuntu@web01:~/scripts$ ./backup-conf.sh
   用法：./backup-conf.sh 文件路径
   ubuntu@web01:~/scripts$ echo $?
   1
   ```

   文件不存在：

   ```bash
   ubuntu@web01:~/scripts$ ./backup-conf.sh ~/practice/site/nosuch.conf
   错误：文件不存在：/home/ubuntu/practice/site/nosuch.conf
   ubuntu@web01:~/scripts$ echo $?
   2
   ```

   正常备份：

   ```bash
   ubuntu@web01:~/scripts$ ./backup-conf.sh ~/practice/site/app.conf
   已备份：/home/ubuntu/practice/site/app.conf -> /home/ubuntu/practice/site/app.conf.bak.20261130-191936
   ubuntu@web01:~/scripts$ echo $?
   0
   ubuntu@web01:~/scripts$ ls ~/practice/site
   app.conf  app.conf.bak  app.conf.bak.20261130-191936  html  logs
   ```

**看到什么算做对**：三种情况的输出和退出码分别是"用法提示 / 1""文件不存在 / 2""已备份 / 0"，并且 `ls` 里多了一个带日期时间的备份文件。

### 再写一个：列出备份

用 `for` 写一个列出某目录下所有备份的脚本 `list-backups.sh`（[code/02-07/list-backups.sh](../../code/02-07/list-backups.sh)）：

```bash
#!/bin/bash
# ~/scripts/list-backups.sh：列出某个目录下所有 .bak 备份文件，并统计个数
set -euo pipefail

dir="${1:-$HOME/practice}"   # 不给参数时，默认看 ~/practice
count=0

for f in "$dir"/*.bak*; do
    # 一个都没匹配上时，"$dir"/*.bak* 会原样留下，用 -e 判断它是否真的存在
    [ -e "$f" ] || continue
    echo "备份：$f"
    count=$((count + 1))
done

echo "共 $count 个备份"
```

新出现的写法：

| 写法 | 意思 |
|---|---|
| `${1:-默认值}` | 有第 1 个参数就用它，没有就用默认值。`set -u` 下取一个可能不存在的参数，要这样写 |
| `continue` | 跳过这一轮，进入下一轮循环 |
| `$((count + 1))` | 算术运算，算出 count 加 1 的结果 |

运行，实测：

```bash
ubuntu@web01:~/scripts$ chmod +x list-backups.sh
ubuntu@web01:~/scripts$ ./list-backups.sh ~/practice/site
备份：/home/ubuntu/practice/site/app.conf.bak
备份：/home/ubuntu/practice/site/app.conf.bak.20261130-191936
共 2 个备份
ubuntu@web01:~/scripts$ ./list-backups.sh ~/practice/html
共 0 个备份
```

第二条的目录里没有备份（其实这个目录根本不存在），`[ -e "$f" ] || continue` 让它正确地输出"共 0 个"。去掉这一行的话，会把 `~/practice/html/*.bak*` 这串字当成一个文件打印出来（第 2-2 章讲过：通配符匹配不上时会原样留下）。

### 让脚本到处能用

和上一章一样，把它们放进 `~/bin`：

```bash
ubuntu@web01:~/scripts$ cp backup-conf.sh list-backups.sh ~/bin/
```

重新登录后，在任何目录下都可以直接 `backup-conf.sh 文件` 了。以后改真正的配置（例如 `/etc/ssh/sshd_config`）前，就用 `sudo ~/bin/backup-conf.sh /etc/ssh/sshd_config`。

> ⚠ 最后这条 sudo 用法未实机验证（测试环境不能 sudo）。`sudo` 用的是 root 的 PATH，不包含你的 `~/bin`，所以要写完整路径。

| | Windows（批处理 .bat / PowerShell .ps1） | bash 脚本 .sh |
|---|---|---|
| 第一行 | 不需要 | `#!/bin/bash` |
| 允许运行 | PowerShell 执行策略 `Set-ExecutionPolicy` | `chmod +x` |
| 参数 | `%1`、`%2` / `$args[0]`、`param()` | `$1`、`$2`、`$#`、`"$@"` |
| 退出码 | `exit /b 1`、`%ERRORLEVEL%` / `exit 1`、`$LASTEXITCODE` | `exit 1`、`$?` |
| 判断文件存在 | `if exist 文件` / `Test-Path` | `[ -f 文件 ]` |
| 循环文件 | `for %%f in (*.conf) do` / `foreach` | `for f in *.conf; do … done` |
| 出错就停 | `$ErrorActionPreference = 'Stop'` | `set -euo pipefail` |
| 换行符 | CRLF | **LF**，CRLF 会报 `bad interpreter` |

---

## 🧱 类比

脚本像一张写好的操作单：以前每次口头交代"先复印、再写日期、再存档"，现在写成单子，谁拿到都按同样的顺序做。`#!/bin/bash` 是单子抬头"本单交给 bash 执行"；参数是填空栏；`if` 是"如果……就……否则……"；`for` 是"对这一摞文件逐个处理"；`set -e` 是写在单子最上面的一句"任何一步出了问题，立刻停下来报告，不要往下做"。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `./脚本.sh` 报 `Permission denied` | 没有执行权限（实测） | `chmod +x 脚本.sh` |
| `脚本.sh` 报 `command not found` | 当前目录不在 PATH 里（实测） | 写 `./脚本.sh`，或放进 `~/bin` |
| 报 `/bin/bash^M: bad interpreter` | 脚本是在 Windows 上写的，换行符是 CRLF（实测） | `sed -i 's/\r$//' 脚本.sh`；以后在服务器上用 nano 写 |
| `[-f 文件]` 报 `command not found` | `[` 后面少了空格（实测） | `[ -f 文件 ]` |
| `[ -f文件 ]` 不报错，但不管文件在不在都"成立" | `-f` 和文件名之间少了空格，变成了一个非空字符串（实测退出码 0） | 每个部分之间都留空格 |
| 前一步失败了，脚本还往下执行，在错误的目录里操作 | bash 默认出错继续（实测 `cd` 失败后照样往下走） | 第二行写 `set -euo pipefail` |
| 变量名写错，路径变成了 `/app.conf` | 没赋值的变量是空的（实测） | `set -u` 让它报错（实测 `unbound variable`） |
| 带空格的文件名被拆成两个 | 变量没加双引号（实测） | 写 `"$1"`、`"$file"` |
| 写了个 `if` 没写 `fi` | 语法不完整 | 运行前 `bash -n 脚本` 检查（实测会指出缺的是哪个 `if`） |

---

## 🎯 动手练习

### 练习 1：一次备份多个文件

写一个 `backup-many.sh`，可以一次给它多个文件：存在的就备份成 `文件.bak.年月日-时分秒`，不存在的跳过并提示；最后输出"成功几个、跳过几个"。只要有文件被跳过，退出码就是 2。

**验收标准**：执行

```bash
./backup-many.sh ~/practice/site/app.conf ~/practice/site/nosuch.conf ~/practice/backup/index.html
```

输出两行"已备份"、一行"跳过"、一行"完成：成功 2 个，跳过 1 个"；`echo $?` 是 `2`；`ls ~/practice/site ~/practice/backup` 能看到两个新的带时间的备份。提示：循环全部参数用 `for file in "$@"`。

### 练习 2：把第 2-5 章的日志统计做成脚本

写一个 `top-ip.sh 日志文件 [N]`：输出日志一共多少条请求，以及访问最多的前 N 个 IP；N 不写时默认 3。日志文件不存在时提示并以退出码 2 结束；一个参数都不给时提示用法并以退出码 1 结束。

**验收标准**：

- `./top-ip.sh ~/practice/site/logs/access.log` 先输出一行"… 共 8 条请求，访问最多的前 3 个 IP："，接着 3 行，第一行是 `4 192.168.1.10`；
- 加参数 `1` 时只输出 1 个 IP；
- `./top-ip.sh /nosuch.log` 提示文件不存在，`echo $?` 是 `2`。

卡住了看文末参考答案。

---

## 📌 一句话总结

首行 #!/bin/bash，第二行 set -euo pipefail，变量加双引号，chmod +x 后用 ./ 运行。

## 下一章

[第 3-1 章 用户和组](../03-用户权限和软件/01-用户和组.md)：Shell 基本功练完了，接下来管人：给同事开账号、加入组、锁定和删除离职人员的账号。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

两个脚本的完整文件在仓库 [code/02-07/answers](../../code/02-07/answers/) 里，以下运行结果都已实测。

### 练习 1

```bash
#!/bin/bash
# ~/scripts/backup-many.sh：一次备份多个配置文件
# 用法：backup-many.sh 文件1 [文件2 ...]
set -euo pipefail

if [ $# -eq 0 ]; then
    echo "用法：$0 文件1 [文件2 ...]" >&2
    exit 1
fi

stamp=$(date '+%Y%m%d-%H%M%S')
ok=0
fail=0

# "$@" 是全部参数，每个参数单独一项，带空格的文件名也不会被拆开
for file in "$@"; do
    if [ -f "$file" ]; then
        cp -a "$file" "${file}.bak.${stamp}"
        echo "已备份：$file"
        ok=$((ok + 1))
    else
        echo "跳过（不存在）：$file" >&2
        fail=$((fail + 1))
    fi
done

echo "完成：成功 $ok 个，跳过 $fail 个"
# 有文件被跳过时，退出码为 2，方便调用它的人判断
[ "$fail" -eq 0 ] || exit 2
```

运行：

```bash
ubuntu@web01:~/scripts$ chmod +x backup-many.sh
ubuntu@web01:~/scripts$ ./backup-many.sh ~/practice/site/app.conf ~/practice/site/nosuch.conf ~/practice/backup/index.html
已备份：/home/ubuntu/practice/site/app.conf
跳过（不存在）：/home/ubuntu/practice/site/nosuch.conf
已备份：/home/ubuntu/practice/backup/index.html
完成：成功 2 个，跳过 1 个
ubuntu@web01:~/scripts$ echo $?
2
ubuntu@web01:~/scripts$ ls ~/practice/site ~/practice/backup
/home/ubuntu/practice/backup:
index.html      index.html.bak.20261130-192134  site-20261128
index.html.bak  shop-20261129

/home/ubuntu/practice/site:
app.conf  app.conf.bak  app.conf.bak.20261130-192134  html  logs
```

思路：`stamp` 在循环外面只算一次，同一批备份用同一个时间，方便认出是一起做的；不存在的文件不能让 `set -e` 把脚本停掉，所以用 `if` 判断而不是直接 `cp`；最后一行 `[ ] || exit 2` 在有跳过时设定退出码。

### 练习 2

```bash
#!/bin/bash
# ~/scripts/top-ip.sh：统计访问日志里请求次数最多的前 N 个 IP
# 用法：top-ip.sh 日志文件 [N]，N 不写时为 3
set -euo pipefail

if [ $# -lt 1 ]; then
    echo "用法：$0 日志文件 [N]" >&2
    exit 1
fi

log="$1"
n="${2:-3}"

if [ ! -f "$log" ]; then
    echo "错误：日志文件不存在：$log" >&2
    exit 2
fi

echo "$log 共 $(wc -l < "$log") 条请求，访问最多的前 $n 个 IP："
awk '{print $1}' "$log" | sort | uniq -c | sort -rn | head -n "$n"
```

运行：

```bash
ubuntu@web01:~/scripts$ chmod +x top-ip.sh
ubuntu@web01:~/scripts$ ./top-ip.sh ~/practice/site/logs/access.log
/home/ubuntu/practice/site/logs/access.log 共 8 条请求，访问最多的前 3 个 IP：
      4 192.168.1.10
      2 192.168.1.23
      2 10.0.0.5
ubuntu@web01:~/scripts$ ./top-ip.sh ~/practice/site/logs/access.log 1
/home/ubuntu/practice/site/logs/access.log 共 8 条请求，访问最多的前 1 个 IP：
      4 192.168.1.10
ubuntu@web01:~/scripts$ ./top-ip.sh /nosuch.log
错误：日志文件不存在：/nosuch.log
ubuntu@web01:~/scripts$ echo $?
2
```

思路：第 2-5 章的管道原样搬进脚本，把文件名和个数换成变量；`${2:-3}` 让第二个参数可选；`wc -l < 文件` 只输出数字，不带文件名，正好拼进句子里。
