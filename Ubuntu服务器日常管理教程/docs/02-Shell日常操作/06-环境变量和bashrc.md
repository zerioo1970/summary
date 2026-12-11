# 第 2-6 章 环境变量、PATH、别名和 .bashrc

## 这一章解决什么问题

你会遇到这样的情况：自己放到服务器上的程序，明明文件就在那里，敲名字却提示 `command not found`；网站目录路径很长，每天要敲十几遍；在命令行里设好的东西，退出登录再进来就没了。这三件事背后是同一套机制：bash 用**变量**记住各种设置，用 **PATH** 变量决定去哪些目录里找命令，登录时读 **`.bashrc`** 文件来恢复你的个人设置。这一章把它们一个个弄清楚，最后把你常用的设置写进 `.bashrc`，每次登录自动生效。

## 开始之前

- 上一章你已经会了：`>`、`>>`、`2>`、管道 `|`，用 `awk | sort | uniq -c` 统计日志。
- 需要的环境：`ssh web01` 登录服务器（也可以在 WSL 里做）。
- 本章的新概念有三个：**变量和环境变量**（`$变量名`、`export`）、**PATH**（去哪里找命令）、**`.bashrc`**（每次登录自动执行的设置文件），别名 `alias` 作为它的应用一起讲。

本章的输出都在 Ubuntu 26.04.1 里实测，用的是一个刚登录的 bash。

---

## 2-6.1 变量：给一个值起名字

### 系统已经准备好的变量

```bash
ubuntu@web01:~$ echo $HOME
/home/ubuntu
ubuntu@web01:~$ echo $USER
ubuntu
ubuntu@web01:~$ echo $SHELL
/bin/bash
ubuntu@web01:~$ echo $PWD
/home/ubuntu
ubuntu@web01:~$ cd /etc
ubuntu@web01:/etc$ echo $PWD
/etc
ubuntu@web01:/etc$ cd
```

（以上实测。）`$名字` 的意思是"取出这个变量的值"。`$PWD` 随着你 `cd` 而变化。

| 变量 | 值 | 意思 |
|---|---|---|
| `HOME` | `/home/ubuntu` | 家目录，`~` 就是它 |
| `USER` | `ubuntu` | 当前用户名 |
| `SHELL` | `/bin/bash` | 登录用的 shell |
| `PWD` | 当前目录 | `pwd` 命令显示的就是它 |
| `PATH` | 一串目录 | 去哪里找命令（2-6.3 节） |

### `$` 和引号

实测：

```bash
ubuntu@web01:~$ echo HOME
HOME
ubuntu@web01:~$ echo '$HOME'
$HOME
ubuntu@web01:~$ echo "$HOME"
/home/ubuntu
ubuntu@web01:~$ echo $HOMEE

```

| 写法 | 结果 | 原因 |
|---|---|---|
| `HOME` | `HOME` | 没有 `$`，就是普通文字 |
| `'$HOME'` | `$HOME` | **单引号里什么都不替换**，原样输出 |
| `"$HOME"` | `/home/ubuntu` | 双引号里 `$变量` 会被替换 |
| `$HOMEE` | 空行 | 没有叫 `HOMEE` 的变量；**拼错变量名不报错，只是变成空** |

最后一条要特别记住：变量名拼错了 bash 不会提醒你，第 2-7 章写脚本时会讲怎样让它报错。

### 看所有环境变量

```bash
ubuntu@web01:~$ env | wc -l
16
ubuntu@web01:~$ env | head -4
SHELL=/bin/bash
PWD=/home/ubuntu
LOGNAME=ubuntu
HOME=/home/ubuntu
```

（实测，`env` 一共 16 行；其中有一个 `LS_COLORS` 特别长，是 `ls` 用的颜色设置，不用管。）

### 自己定义变量

把练习网站的目录存成一个变量：

```bash
ubuntu@web01:~$ SITE=/home/ubuntu/practice/site
ubuntu@web01:~$ echo $SITE
/home/ubuntu/practice/site
ubuntu@web01:~$ ls $SITE
app.conf  app.conf.bak  html  logs
ubuntu@web01:~$ cd $SITE
ubuntu@web01:~/practice/site$ cd
```

（以上实测。）以后要用这个路径时写 `$SITE` 就行。变量名习惯用大写，和命令区分开。

### 改坏一处试试：等号两边加了空格

写惯了 SQL、C# 的人容易在等号两边加空格。实测：

```text
ubuntu@web01:~$ SITE = /tmp
SITE: command not found
ubuntu@web01:~$ SITE= /tmp
-bash: /tmp: Is a directory
```

| 写法 | bash 怎么理解 |
|---|---|
| `SITE = /tmp` | 执行一个叫 `SITE` 的命令，参数是 `=` 和 `/tmp` |
| `SITE= /tmp` | 把 `SITE` 临时设为空，然后执行 `/tmp` 这个"命令" |
| `SITE=/tmp` | **正确**：给 `SITE` 赋值 |

**变量赋值，等号两边不能有空格。**

### 改坏一处试试：变量名后面紧跟着文字

```text
ubuntu@web01:~$ NAME=web01
ubuntu@web01:~$ echo $NAME_backup

ubuntu@web01:~$ echo ${NAME}_backup
web01_backup
```

bash 把 `NAME_backup` 整个当成变量名（下划线可以是变量名的一部分），而这个变量不存在，结果是空。用 `${NAME}` 把变量名括起来，就和后面的文字分开了。

---

## 2-6.2 普通变量和环境变量：`export`

刚才的 `SITE` 只在**当前这个 bash** 里有效。从这个 bash 里启动的其他程序（包括脚本、另一个 bash）看不到它。实测：

```bash
ubuntu@web01:~$ SITE=/home/ubuntu/practice/site
ubuntu@web01:~$ bash -c 'echo [$SITE]'
[]
ubuntu@web01:~$ export SITE
ubuntu@web01:~$ bash -c 'echo [$SITE]'
[/home/ubuntu/practice/site]
```

`bash -c '命令'` 启动一个新的 bash 执行这条命令，相当于运行一个小脚本。`export` 之前，新 bash 里 `$SITE` 是空的；`export` 之后，它就能看到了。

```mermaid
graph TB
    A["你登录的 bash<br/>SITE=… 只有自己能用"] -->|"export SITE"| B["变成环境变量<br/>会传给它启动的程序"]
    B --> C["脚本、子 bash、<br/>各种程序都能读到"]
```

| | 普通变量 | 环境变量 |
|---|---|---|
| 怎么定义 | `SITE=值` | `export SITE=值`，或者先定义再 `export SITE` |
| 谁能用 | 只有当前 bash | 当前 bash 和它启动的所有程序 |
| `env` 里能看到吗 | 不能 | 能 |

定义和 export 可以一步写完，实测：

```bash
ubuntu@web01:~$ export LOGDIR=$SITE/logs
ubuntu@web01:~$ echo $LOGDIR
/home/ubuntu/practice/site/logs
```

**什么时候需要 export**：要给脚本或程序用的变量（例如程序的配置 `ASPNETCORE_ENVIRONMENT=Production`、代理设置 `http_proxy`）。只是自己在命令行里少敲几个字，不 export 也行。

**不管哪种，退出登录就没了。** 想每次登录都有，要写进 `.bashrc`（2-6.5 节）。

---

## 2-6.3 PATH：bash 去哪里找命令

### 白话定义

你敲 `ls` 时，bash 并不知道 `ls` 在哪。它按顺序去 `PATH` 变量里列出的目录一个个找，第一个找到的就执行。实测：

![bash 按 PATH 找命令](image/2-6-01-PATH找命令.png)

```bash
ubuntu@web01:~$ echo $PATH
/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/usr/games:/usr/local/games:/snap/bin
```

用 `:` 分隔的一串目录。换成一行一个更清楚（`tr ':' '\n'` 把冒号换成换行）：

```bash
ubuntu@web01:~$ echo $PATH | tr ':' '\n'
/usr/local/sbin
/usr/local/bin
/usr/sbin
/usr/bin
/sbin
/bin
/usr/games
/usr/local/games
/snap/bin
```

`ls` 在 `/usr/bin` 里，所以能找到：

```bash
ubuntu@web01:~$ which ls
/usr/bin/ls
```

这和 Windows 的 `Path` 环境变量（系统属性 → 高级 → 环境变量）是同一个概念，只是 Windows 用 `;` 分隔，Linux 用 `:`。

### 亲手试一次：自己的程序为什么"找不到"

1. 在家目录建一个 `bin` 目录，放一个小脚本 `myhello` 进去（脚本第 2-7 章细讲，这里照抄）：

   ```bash
   ubuntu@web01:~$ mkdir -p ~/bin
   ubuntu@web01:~$ printf '#!/bin/bash\necho hello from myhello\n' > ~/bin/myhello
   ubuntu@web01:~$ chmod +x ~/bin/myhello
   ```

   `chmod +x` 让文件可以执行（第 3-3 章讲权限）。

2. 敲名字运行，实测：

   ```text
   ubuntu@web01:~$ myhello
   myhello: command not found
   ```

   文件明明在，却找不到：`~/bin` 不在 PATH 里。

3. 进到它所在的目录也不行，实测：

   ```text
   ubuntu@web01:~$ cd ~/bin
   ubuntu@web01:~/bin$ myhello
   myhello: command not found
   ubuntu@web01:~/bin$ ./myhello
   hello from myhello
   ubuntu@web01:~/bin$ cd
   ```

   **Linux 不会在当前目录里找命令**（Windows 的 cmd 会）。要运行当前目录下的程序，必须写 `./程序名`（`.` 就是当前目录）。这是安全设计：别人在某个目录放一个叫 `ls` 的恶意程序，你进去敲 `ls` 也不会执行它。

4. 写完整路径也可以运行：

   ```bash
   ubuntu@web01:~$ ~/bin/myhello
   hello from myhello
   ```

5. 把 `~/bin` 加到 PATH 的最前面：

   ```bash
   ubuntu@web01:~$ export PATH=$HOME/bin:$PATH
   ubuntu@web01:~$ echo $PATH
   /home/ubuntu/bin:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/usr/games:/usr/local/games:/snap/bin
   ubuntu@web01:~$ myhello
   hello from myhello
   ```

   `$HOME/bin:$PATH` 是"新目录 + 冒号 + 原来的 PATH"。**一定要带上 `:$PATH`**，否则原来的目录全丢了（下面马上演示）。

**看到什么算做对**：第 2 步找不到，第 5 步能直接用名字运行。

> Ubuntu 还有一个贴心的设置：家目录里的 `.profile` 文件写着"如果 `~/bin` 存在，就把它加到 PATH 前面"（实测 `/etc/skel/.profile` 里有这一段）。所以**退出再重新登录后**，不用手动 export，`~/bin` 也会在 PATH 里。实测重新登录后 `echo $PATH` 的第一项就是 `/home/ubuntu/bin`，`myhello` 直接能用。以后自己写的小工具放在 `~/bin` 里就行。

### 改坏一处试试：把 PATH 覆盖掉了

忘了带 `:$PATH`，写成 `PATH=/home/ubuntu/bin`，实测：

```text
ubuntu@web01:~$ PATH=/home/ubuntu/bin
ubuntu@web01:~$ ls
Command 'ls' is available in the following places
 * /bin/ls
 * /usr/bin/ls
The command could not be located because '/usr/bin:/bin' is not included in the PATH environment variable.
ls: command not found
```

连 `ls` 都找不到了。Ubuntu 很贴心地告诉你：`ls` 在 `/usr/bin` 里，但 `/usr/bin` 不在 PATH 里。

不要慌，这只影响当前这个 bash：**退出重新登录**就恢复了；或者把正常的 PATH 写回去：

```bash
ubuntu@web01:~$ PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
```

### 系统级的 PATH

所有用户登录时的默认 PATH 写在 `/etc/environment` 里，实测内容：

```bash
ubuntu@web01:~$ cat /etc/environment
PATH="/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/usr/games:/usr/local/games:/snap/bin"
```

这个文件的格式很严格：每行只能是 `名字="值"`，**不能写 `$PATH`、不能写 `export`**（它不是由 bash 执行的）。要给所有用户加环境变量时才改它，要用 `sudo nano /etc/environment`，改前先备份；改坏了所有人登录后都可能找不到命令。个人的设置一律放 `~/.bashrc`。

| 要做的事 | Windows | Ubuntu |
|---|---|---|
| 看 PATH | `$env:Path` | `echo $PATH` |
| 分隔符 | `;` | `:` |
| 当前用户的 PATH | 环境变量对话框"用户变量" | `~/.bashrc` 或 `~/.profile` |
| 所有用户的 PATH | 环境变量对话框"系统变量" | `/etc/environment` |
| 当前目录下的程序 | cmd 里直接敲名字就能运行 | 必须 `./程序名` |
| 找命令在哪 | `where.exe 命令` / `Get-Command` | `which 命令` / `type 命令` |

---

## 2-6.4 别名：给常用命令起短名字

### 系统已有的别名

```bash
ubuntu@web01:~$ alias
```

实测：

```text
alias alert='notify-send --urgency=low -i "$([ $? = 0 ] && echo terminal || echo error)" "$(history|tail -n1|sed -e '\''s/^\s*[0-9]\+\s*//;s/[;&|]\s*alert$//'\'')"'
alias egrep='egrep --color=auto'
alias fgrep='fgrep --color=auto'
alias grep='grep --color=auto'
alias l='ls -CF'
alias la='ls -A'
alias ll='ls -alF'
alias ls='ls --color=auto'
```

都是 Ubuntu 默认 `.bashrc` 里定义的。`ll` 就是 `ls -alF`（第 2-1 章 `type ll` 见过）。

### 定义自己的别名

```bash
ubuntu@web01:~$ alias cdsite='cd ~/practice/site'
ubuntu@web01:~$ alias taillog='tail -n 20 -f ~/practice/site/logs/access.log'
ubuntu@web01:~$ alias cdsite
alias cdsite='cd ~/practice/site'
ubuntu@web01:~$ cdsite
ubuntu@web01:~/practice/site$ pwd
/home/ubuntu/practice/site
ubuntu@web01:~/practice/site$ cd
```

（以上实测。）格式：`alias 短名字='完整命令'`，**等号两边不能有空格**，后面用单引号括起来。`alias 名字` 查看某个别名的定义。

删除别名，实测：

```text
ubuntu@web01:~$ unalias cdsite
ubuntu@web01:~$ cdsite
cdsite: command not found
```

### 一个常见的"安全别名"，以及怎样临时绕过

有人喜欢把 `rm` 定义成 `rm -i`，每次删除都先问一下：

```bash
ubuntu@web01:~$ alias rm='rm -i'
ubuntu@web01:~$ touch x.tmp
ubuntu@web01:~$ rm x.tmp
rm: remove regular empty file 'x.tmp'?
```

（实测出现了确认提示，输入 `n` 不删。）想临时不用别名、直接执行原来的命令，在前面加 `\`：

```bash
ubuntu@web01:~$ \rm x.tmp
ubuntu@web01:~$ unalias rm
```

`\rm` 没有询问就删了。

> 这个别名有两面：习惯了它，到一台没有这个别名的服务器上，你以为会问，其实直接就删了。本书不推荐依赖它，而是用第 2-2 章"删之前先 `ls`"的习惯。

**什么时候不该用别名**：写脚本时。别名默认只在你自己敲命令的交互式 bash 里生效，脚本里要写完整的命令。别名也只在你自己的账号里有，写文档、给同事的操作步骤里同样要写完整命令。

| | Windows PowerShell | bash |
|---|---|---|
| 看所有别名 | `Get-Alias` | `alias` |
| 定义 | `Set-Alias 名字 命令`（只能是一个命令，不能带参数） | `alias 名字='命令 参数'` |
| 永久生效 | 写进 `$PROFILE` | 写进 `~/.bashrc` |

---

## 2-6.5 `.bashrc`：让设置每次登录都生效

### 它是什么

`~/.bashrc` 是你家目录下的一个文本文件，**每次打开一个交互式 bash（包括 ssh 登录）都会自动执行一遍**。上面那些 `alias ll=…`、`HISTSIZE=1000`（第 2-1 章）、提示符的颜色，都是在它里面设置的。把你自己的 `export` 和 `alias` 加到它末尾，以后登录就自动有了。

> 严格说，ssh 登录时 bash 先读 `~/.profile`，而 Ubuntu 默认的 `.profile` 里又会去执行 `.bashrc`，所以效果就是"每次登录都执行 `.bashrc`"。日常只改 `.bashrc` 就够了。

### 步骤

1. 先备份（第 2-4 章的习惯）：

   ```bash
   ubuntu@web01:~$ cp ~/.bashrc ~/.bashrc.bak
   ```

2. 在末尾追加三行。复制整段粘贴，回车：

   ```bash
   cat >> ~/.bashrc <<'EOF'
   # my settings
   export SITE=$HOME/practice/site
   alias cdsite='cd $SITE'
   alias taillog='tail -n 20 -f $SITE/logs/access.log'
   EOF
   ```

   **注意是 `>>`（追加）**。写成 `>` 会把整个 `.bashrc` 覆盖成只剩这几行，原来的别名、颜色设置全没了（真遇到了，用第 1 步的备份恢复）。也可以用 `nano ~/.bashrc`，按 `Alt+/` 跳到文件末尾手动输入。

3. 确认写进去了：

   ```bash
   ubuntu@web01:~$ tail -4 ~/.bashrc
   # my settings
   export SITE=$HOME/practice/site
   alias cdsite='cd $SITE'
   alias taillog='tail -n 20 -f $SITE/logs/access.log'
   ```

4. 马上试一下，实测：

   ```text
   ubuntu@web01:~$ cdsite
   cdsite: command not found
   ubuntu@web01:~$ echo $SITE

   ```

   **还没生效**：`.bashrc` 只在 bash 启动时执行一次，改了文件不会自动重新读。

5. 让当前 bash 重新读一遍：

   ```bash
   ubuntu@web01:~$ source ~/.bashrc
   ubuntu@web01:~$ cdsite
   ubuntu@web01:~/practice/site$ pwd
   /home/ubuntu/practice/site
   ubuntu@web01:~/practice/site$ echo $SITE
   /home/ubuntu/practice/site
   ubuntu@web01:~/practice/site$ cd
   ```

   （实测。）`source 文件` 是"在当前 bash 里执行这个文件"，也可以简写成 `. ~/.bashrc`。

6. 退出 ssh，重新登录，直接用：

   ```bash
   ubuntu@web01:~$ cdsite
   ubuntu@web01:~/practice/site$ pwd
   /home/ubuntu/practice/site
   ```

   （实测，新登录不用 `source` 就生效了。）

**看到什么算做对**：重新登录后 `cdsite` 能进入练习网站目录，`taillog` 能开始跟踪日志（按 `Ctrl+C` 退出）。

### 改坏一处试试：`.bashrc` 写错了

故意往末尾加一行引号没配对的别名，再 `source`，实测：

```text
ubuntu@web01:~$ echo "alias bad='ls" >> ~/.bashrc
ubuntu@web01:~$ source ~/.bashrc
-bash: /home/ubuntu/.bashrc: line 122: unexpected EOF while looking for matching `''
```

"第 122 行：找配对的 `'` 时文件结束了"。报错会写出文件名和行号，用 `nano -l ~/.bashrc` 打开看第 122 行就能找到。用备份恢复最快：

```bash
ubuntu@web01:~$ cp ~/.bashrc.bak ~/.bashrc
```

> `.bashrc` 出错一般不会让你登录不了，bash 会跳过出错的部分照常给你提示符，只是你的设置不生效。但如果在里面写了会卡住或退出的命令（比如 `exit`），ssh 登录后会马上断开。所以**改 `.bashrc` 后，先另开一个 ssh 窗口确认能正常登录**，再关掉原来的窗口，和第 1-3 章改 sshd 配置是同一个道理。

**做完后保留你的设置**：本章练习的 `SITE`、`cdsite`、`taillog` 留在 `.bashrc` 里，后面几章会用到。如果你刚才用备份恢复了，把第 2 步再做一遍。

### 每个文件管什么

![登录时 bash 读哪些文件](image/2-6-02-登录时读哪些文件.png)

| 文件 | 什么时候执行 | 放什么 |
|---|---|---|
| `~/.bashrc` | 每次打开交互式 bash | **你的别名、环境变量、提示符**（日常只改它） |
| `~/.profile` | 登录时一次 | PATH 加 `~/bin`，并调用 `.bashrc`；一般不用改 |
| `/etc/environment` | 所有用户登录时 | 系统级环境变量，格式严格，要 sudo |
| `/etc/bash.bashrc` | 所有用户的交互式 bash | 系统级 bash 设置，一般不改 |

---

## 🧱 类比

变量像便签：`SITE=…` 是在自己桌上贴一张便签，只有你看得到；`export` 是把便签复印发给你派出去办事的每一个人。PATH 像快递员的派送区域清单：你喊"送给 ls"，快递员按清单上的街道一条条去找，找到第一个叫 ls 的门牌就送进去；不在清单上的街道（`~/bin`），东西放在那里也送不到。`.bashrc` 是每天上班时自动执行的一张"开工清单"，把常用的便签重新贴好。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| `SITE = /tmp` 报 `SITE: command not found` | 赋值时等号两边加了空格（实测） | 写成 `SITE=/tmp` |
| `echo $NAME_backup` 输出空 | 变量名和后面的文字连在一起了（实测） | `${NAME}_backup` |
| 脚本里读不到命令行设置的变量 | 没有 `export`（实测 `bash -c` 里是空的） | `export 变量名` |
| 自己的程序 `command not found`，进到目录里也不行 | 程序所在目录不在 PATH 里；Linux 不在当前目录找命令（实测） | 用 `./程序名`，或者放进 `~/bin` 后重新登录 |
| 改了 PATH 之后连 `ls` 都找不到了 | `PATH=新目录` 覆盖了原来的值（实测） | 写成 `PATH=新目录:$PATH`；已经改坏的话退出重新登录 |
| 改了 `.bashrc` 不生效 | 它只在 bash 启动时读一次（实测） | `source ~/.bashrc`，或重新登录 |
| 往 `.bashrc` 加设置后，原来的 `ll` 等别名都没了 | 用了 `>` 覆盖整个文件 | 追加用 `>>`；改之前先 `cp ~/.bashrc ~/.bashrc.bak` |
| `source ~/.bashrc` 报 `unexpected EOF while looking for matching` | 引号没配对（实测，报错里有行号） | `nano -l ~/.bashrc` 按行号找到修改，或从备份恢复 |

---

## 🎯 动手练习

### 练习 1：永久的快捷方式

在 `.bashrc` 里再加两项设置：

- 一个环境变量 `BACKUP_DIR`，值是 `~/practice/backup` 的**完整路径**；
- 一个别名 `cdlog`，进入 `~/practice/site/logs`。

**验收标准**：退出后重新 ssh 登录，`echo $BACKUP_DIR` 输出 `/home/ubuntu/practice/backup`；`cdlog` 之后提示符变成 `ubuntu@web01:~/practice/site/logs$`；`bash -c 'echo $BACKUP_DIR'` 也能输出这个路径（说明它是环境变量）。

### 练习 2：让自己的小工具到处能用

在 `~/bin` 里放一个叫 `today` 的小程序，运行后输出今天的日期，格式是 `2026-11-30` 这样的。

**验收标准**：重新登录后，在任何目录下（比如 `cd /etc` 之后）直接敲 `today` 都能输出今天的日期；`type today` 显示它在 `/home/ubuntu/bin/today`。提示：照 2-6.3 节 `myhello` 的写法，`date +%F` 输出这种格式的日期。

卡住了看文末参考答案。

---

## 📌 一句话总结

赋值不加空格、取值用 $；要传给程序就 export；PATH 决定去哪找命令；常用设置追加进 .bashrc。

## 下一章

[第 2-7 章 写第一个 Shell 脚本](07-第一个Shell脚本.md)：把反复要敲的几条命令写进一个文件，加上判断和循环，做成一个"改配置前自动备份"的小工具。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

以下两题的操作和输出都已实测（包括重新登录后的验证）。

### 练习 1

```bash
ubuntu@web01:~$ cp ~/.bashrc ~/.bashrc.bak
ubuntu@web01:~$ cat >> ~/.bashrc <<'EOF'
export BACKUP_DIR=$HOME/practice/backup
alias cdlog='cd ~/practice/site/logs'
EOF
ubuntu@web01:~$ exit
```

重新 `ssh web01` 登录后：

```bash
ubuntu@web01:~$ echo $BACKUP_DIR
/home/ubuntu/practice/backup
ubuntu@web01:~$ cdlog
ubuntu@web01:~/practice/site/logs$ cd
ubuntu@web01:~$ bash -c 'echo $BACKUP_DIR'
/home/ubuntu/practice/backup
```

思路：用 `$HOME` 而不是 `~`，写进去的值就是完整路径（`~` 在双引号、变量值里有时不会被展开，`$HOME` 总是可靠）；`export` 让子程序也能读到；`>>` 追加，不破坏原有设置。

### 练习 2

```bash
ubuntu@web01:~$ mkdir -p ~/bin
ubuntu@web01:~$ printf '#!/bin/bash\ndate +%%F\n' > ~/bin/today
ubuntu@web01:~$ chmod +x ~/bin/today
ubuntu@web01:~$ exit
```

重新登录后：

```bash
ubuntu@web01:~$ cd /etc
ubuntu@web01:/etc$ type today
today is /home/ubuntu/bin/today
ubuntu@web01:/etc$ today
2026-11-30
```

运行过一次以后再 `type today`，显示的是 `today is hashed (/home/ubuntu/bin/today)`：bash 记住了它的位置，下次不用再沿着 PATH 找，意思一样。

思路：Ubuntu 的 `.profile` 登录时会把已经存在的 `~/bin` 加进 PATH，所以放进去、重新登录就能到处用；`printf` 里 `%` 有特殊含义，要写成 `%%` 才会输出一个 `%`（用 nano 直接写文件就不用管这个）。
