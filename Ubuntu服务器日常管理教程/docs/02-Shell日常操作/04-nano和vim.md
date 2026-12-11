# 第 2-4 章 用 nano 和 vim 改配置文件

## 这一章解决什么问题

服务器管理的大部分工作，最后都落到"改一个配置文件"上：改 ssh 端口、改 nginx 的网站目录、改定时任务。服务器上没有记事本，要在命令行里用文字编辑器改。Ubuntu 自带两个：**nano** 简单，屏幕底部就写着怎么保存、怎么退出；**vim** 功能强，但第一次用的人常常连退出都退不出来。这一章用一个练习配置文件，先用 nano 改两处、再用 vim 改一处，学会"改之前先备份、改完用 `diff` 看改了什么、改坏了怎么恢复"这套固定动作。

## 开始之前

- 上一章你已经会了：`cat`、`less` 看文件，`grep` 找文字，`find` 找文件。
- 需要的环境：`ssh web01` 登录服务器（也可以在 WSL 的 Ubuntu 里做）。
- 本章在 `~/practice/site` 里练习，不碰系统文件。
- 本章的新概念有三个：**nano 的快捷键**、**vim 的两种模式**（普通模式和插入模式）、**改前备份 + `diff` 对比**。

本章的界面和输出都在 Ubuntu 26.04.1 里实测（nano 8.7.1、vim 9.1）。截取的界面按 90 列宽，你的窗口更宽时，底部的快捷键提示会排得更开，内容一样。

---

## 2-4.1 准备练习文件，并先备份

### 步骤

1. 进入目录：

   ```bash
   ubuntu@web01:~$ cd ~/practice/site
   ```

2. 复制下面整段，粘贴到 ssh 窗口，回车（和上一章建日志的方法一样）：

   ```bash
   cat > app.conf <<'EOF'
   # app.conf - practice config for the demo site
   # lines starting with # are comments

   server_name = web01
   listen_port = 8080
   log_dir = /home/ubuntu/practice/site/logs
   max_upload_mb = 10
   debug = false
   EOF
   ```

   这是一个模仿真实软件的配置文件：`#` 开头的是注释，其余每行"名字 = 值"。内容也在仓库里：[code/02-04/app.conf](../../code/02-04/app.conf)。

3. 确认内容：

   ```bash
   ubuntu@web01:~/practice/site$ cat app.conf
   ```

   应该和上面粘贴的 8 行一模一样。

4. **改之前先备份**：

   ```bash
   ubuntu@web01:~/practice/site$ cp app.conf app.conf.bak
   ```

   这一步看起来多余，但它是本章最重要的习惯。改坏了，`cp app.conf.bak app.conf` 一条命令就能恢复；改完了，`diff` 能精确告诉你改了哪几行（2-4.5 节）。正式服务器上建议在备份名里带日期，例如 `sshd_config.bak.20261129`，改过几次都能找回来。

**看到什么算做对**：`ls` 能看到 `app.conf` 和 `app.conf.bak` 两个文件。

---

## 2-4.2 用 nano 修改并保存

### 白话定义

nano 是一个"所见即所得"的终端编辑器：打开后直接就能打字，光标在哪就改哪，和记事本的用法差不多。区别是没有菜单和鼠标，**所有操作靠 `Ctrl+字母`**，屏幕最下面两行随时提示可用的快捷键。

### 步骤

要做的修改：把 `listen_port` 从 `8080` 改成 `9090`，把 `debug` 从 `false` 改成 `true`。

1. 打开文件：

   ```bash
   ubuntu@web01:~/practice/site$ nano app.conf
   ```

   实测界面：

   ```text
     GNU nano 8.7.1 app.conf
   # app.conf - practice config for the demo site
   # lines starting with # are comments

   server_name = web01
   listen_port = 8080
   log_dir = /home/ubuntu/practice/site/logs
   max_upload_mb = 10
   debug = false




                                        [ Read 8 lines ]
   ^G Help        ^O Write Out   ^F Where Is    ^K Cut         ^T Execute     ^C Location
   ^X Exit        ^R Read File   ^\ Replace     ^U Paste       ^J Justify     ^/ Go To Line
   ```

   | 位置 | 内容 |
   |---|---|
   | 第一行 | nano 版本和文件名 |
   | 中间 | 文件内容，光标在第一行开头 |
   | `[ Read 8 lines ]` | 读入了 8 行 |
   | 最下两行 | 快捷键。**`^` 表示 `Ctrl`**，`^X Exit` 就是按 `Ctrl+X` 退出 |

![nano 的界面](image/2-4-01-nano界面.png)

2. 用 `↓` 键往下移 4 行，光标到 `listen_port = 8080` 这一行的开头；再按 `End` 键，光标跳到行尾（`8080` 后面）。

3. 按 4 次 `Backspace`（退格键）删掉 `8080`，输入 `9090`。实测界面：

   ```text
     GNU nano 8.7.1 app.conf                            *
   # app.conf - practice config for the demo site
   # lines starting with # are comments

   server_name = web01
   listen_port = 9090
   log_dir = /home/ubuntu/practice/site/logs
   max_upload_mb = 10
   debug = false
   ```

   第一行右边多了一个 `*`，表示"文件改过了、还没保存"。

4. 用搜索跳到 `debug`：按 `Ctrl+F`，最下面出现 `Search:`，输入 `debug` 回车。光标跳到 `debug = false` 这一行。

   > `Ctrl+F` 是 nano 8 的写法；以前的版本是 `Ctrl+W`，在 26.04 里按 `Ctrl+W` 也能搜索（实测出现同样的 `Search:` 提示）。

5. 按 `End` 到行尾，按 5 次 `Backspace` 删掉 `false`，输入 `true`。

6. 保存：按 `Ctrl+O`（字母 O，Write Out 写出）。最下面实测出现：

   ```text
   Write to File: app.conf
   ```

   问你"写到哪个文件"，默认就是原文件名，直接按回车。实测最下面变成：

   ```text
                                       [ Wrote 8 lines ]
   ```

   "写入了 8 行"，第一行的 `*` 也消失了，保存成功。

7. 退出：按 `Ctrl+X`，回到提示符。

8. 检查：

   ```bash
   ubuntu@web01:~/practice/site$ grep -e listen_port -e debug app.conf
   listen_port = 9090
   debug = true
   ```

**看到什么算做对**：`grep` 显示 `9090` 和 `true`。

### 另一种退出方式：直接 `Ctrl+X`

改完不按 `Ctrl+O`，直接按 `Ctrl+X`，nano 会问是否保存。实测：

![按 Ctrl+X 时 nano 问要不要保存](image/2-4-02-nano退出时.png)

```text
Save modified buffer?
 Y Yes
 N No           ^C Cancel
```

"要保存修改吗？"

| 按 | 结果 |
|---|---|
| `Y` | 接着出现 `Write to File: app.conf`，回车保存并退出 |
| `N` | **不保存**，直接退出，刚才的修改全部丢掉 |
| `Ctrl+C` | 取消，回到编辑 |

"改错了不想要了"就按 `Ctrl+X` 再按 `N`，文件保持原样。

### nano 常用快捷键

| 按键 | 作用 |
|---|---|
| `Ctrl+O` 然后回车 | 保存 |
| `Ctrl+X` | 退出（改过会问是否保存） |
| `Ctrl+F` | 搜索（26.04 里 `Ctrl+W` 也行），再按 `Alt+W` 找下一个 |
| `Ctrl+\` | 搜索并替换 |
| `Ctrl+K` | 剪切整行（也就是删除一行） |
| `Ctrl+U` | 粘贴刚剪切的行 |
| `Ctrl+/` | 跳到指定行号（配置文件报"第几行出错"时用） |
| `Alt+U` | 撤销 |
| `Home` / `End` | 行首 / 行尾 |

打开时加 `-l`，每行前面显示行号。实测：

```bash
ubuntu@web01:~/practice/site$ nano -l app.conf
```

```text
  GNU nano 8.7.1 app.conf
 1 # app.conf - practice config for the demo site
 2 # lines starting with # are comments
 3
 4 server_name = web01
 ……
```

### 改坏一处试试：没有权限的文件

用普通用户打开系统文件 `/etc/hostname`：

```bash
ubuntu@web01:~/practice/site$ nano /etc/hostname
```

实测，一打开最下面就提示：

```text
                          [ File '/etc/hostname' is unwritable ]
```

"文件不可写"。如果没注意到，照样改了，按 `Ctrl+X` → `Y` → 回车保存，实测：

```text
                    [ Error writing /etc/hostname: Permission denied ]
```

保存失败。这时按 `Ctrl+X`，再按 `N` 不保存退出。**改了半天才发现存不上**是新手最常见的懊恼，所以：

- 看到 `is unwritable`，马上 `Ctrl+X` 退出，换成用管理员权限打开（2-4.4 节）。
- 改 `/etc` 下的文件，一开始就用 `sudo`。

---

## 2-4.3 用 vim 修改并保存

### 为什么还要学 vim

很多服务器（尤其是精简安装的、或者别的 Linux 发行版）上只有 vi/vim 没有 nano；网上的教程、同事的操作说明里也常写"用 vi 打开"。你不需要精通它，但**至少要会打开、改一个值、保存退出、不保存退出**。

### 两种模式

vim 和 nano 最大的不同：**打开后不能直接打字**。

```mermaid
graph TB
    A["vim 文件名<br/>进入普通模式"] -->|"按 i 或 a"| B["插入模式<br/>左下角显示 -- INSERT --<br/>可以打字"]
    B -->|"按 Esc"| A
    A -->|"输入 :wq 回车"| C["保存并退出"]
    A -->|"输入 :q! 回车"| D["不保存，强制退出"]
```

| 模式 | 怎么知道在哪个模式 | 按键的作用 |
|---|---|---|
| 普通模式（Normal） | 左下角**没有** `-- INSERT --` | 每个键都是命令：移动光标、删除、搜索、`:` 开头的保存退出 |
| 插入模式（Insert） | 左下角显示 `-- INSERT --` | 和记事本一样，按什么键就输入什么字 |

**不知道自己在哪个模式时，先按一次 `Esc`**，肯定回到普通模式。

### 步骤

要做的修改：把 `max_upload_mb` 从 `10` 改成 `120`。

1. 打开：

   ```bash
   ubuntu@web01:~/practice/site$ vim app.conf
   ```

   实测界面（空行用 `~` 表示文件结束后的部分）：

   ```text
   # app.conf - practice config for the demo site
   # lines starting with # are comments

   server_name = web01
   listen_port = 9090
   log_dir = /home/ubuntu/practice/site/logs
   max_upload_mb = 10
   debug = true
   ~
   ~
   "app.conf" 8L, 198B                                                     1,1           All
   ```

   最下面一行：文件名、8 行（8L）、198 字节；右边 `1,1` 是光标在第 1 行第 1 列。

   > 以后再打开同一个文件，vim 会把光标放在**上次离开时的位置**，右下角的行号不一定是 `1,1`，不影响操作。

2. 搜索 `max_upload`：**在普通模式下**输入 `/max_upload`，回车。输入时左下角显示你敲的内容，回车后光标跳到那一行开头，实测右下角显示 `7,1`（第 7 行第 1 列）。

3. 按 `$`（`Shift+4`），光标跳到行尾，停在最后一个字符 `0` 上（右下角 `7,18`）。

4. 按 `x`，删掉光标所在的那一个字符。实测这一行变成：

   ```text
   max_upload_mb = 1
   ```

5. 按 `a`（append，在光标**后面**开始插入），左下角实测出现：

   ```text
   -- INSERT --
   ```

   现在可以打字了。输入 `20`，这一行变成：

   ```text
   max_upload_mb = 120
   ```

6. 按 `Esc`，`-- INSERT --` 消失，回到普通模式。

7. 保存并退出：输入 `:wq`，回车（`:` 进入命令行，`w` 是 write 写入，`q` 是 quit 退出）。实测最下面闪过：

   ```text
   "app.conf" 8L, 199B written
   ```

   回到提示符。

8. 检查：

   ```bash
   ubuntu@web01:~/practice/site$ grep max_upload app.conf
   max_upload_mb = 120
   ```

**看到什么算做对**：`grep` 显示 `max_upload_mb = 120`。

> 第 4、5 步也可以换成：按 `i`（在光标**前面**插入），用 `Delete` 和方向键改。`i` 和 `a` 只差在光标前还是后，记一个就行。

### 退出 vim 的几种写法

都是在**普通模式**下输入（先按 `Esc`），然后回车：

| 输入 | 作用 |
|---|---|
| `:wq` | 保存并退出 |
| `:q` | 退出（没改过才能退出） |
| `:q!` | **不保存**，强制退出，修改全部丢掉 |
| `:w` | 只保存，不退出 |

改过文件后只输入 `:q`，实测最下面提示：

```text
E37: No write since last change (add ! to override)
```

"上次修改后还没保存（加 `!` 可以强制）"。要保存就 `:wq`，不要修改就 `:q!`。

### 改坏一处试试：没按 `i` 就开始打字

这是 vim 新手最常见的事故。打开文件后，忘了按 `i`，直接输入 `hello`，实测：

```text
max_upload_mb = 120
                                    ← 这里凭空多出了一个空行，光标在这里
debug = true
-- INSERT --                                                            8,1           All
```

在普通模式下，`h`、`e`、`l`、`l` 都是移动光标的命令，`o` 是"在下面新开一行并进入插入模式"。所以你以为在打字，实际上是一串命令：光标乱跑了一通，多了一个空行，还莫名其妙进了插入模式。如果再按别的键，可能还会删掉一些内容。

**处理办法：按 `Esc`，输入 `:q!` 回车，不保存退出，一切当没发生。** 实测退出后文件没有变化：

```bash
ubuntu@web01:~/practice/site$ head -4 app.conf
# app.conf - practice config for the demo site
# lines starting with # are comments

server_name = web01
```

（只想撤销刚才那一步，在普通模式下按 `u`。）

### 改坏一处试试：没有权限的文件

```bash
ubuntu@web01:~/practice/site$ vim /etc/hostname
```

实测，最下面显示 `"/etc/hostname" [readonly]`（只读）。照样按 `x` 改了，提示：

```text
W10: Warning: Changing a readonly file
```

输入 `:w` 保存，实测：

```text
E45: 'readonly' option is set (add ! to override)
```

再用 `:w!` 强制保存，实测：

```text
"/etc/hostname" E212: Can't open file for writing
```

"无法打开文件来写入"：加 `!` 也没用，普通用户就是没有权限。按回车，输入 `:q!` 退出。

### vim 最少要会的按键

| 在普通模式下按 | 作用 |
|---|---|
| `i` / `a` | 在光标前 / 后开始插入 |
| `Esc` | 回到普通模式 |
| `/文字` 回车 | 搜索；`n` 下一个 |
| `$` / `0` | 行尾 / 行首 |
| `gg` / `G` | 文件开头 / 文件末尾 |
| `x` | 删除一个字符 |
| `dd` | 删除整行 |
| `u` | 撤销 |
| `:set nu` 回车 | 显示行号 |
| `:wq` / `:q!` | 保存退出 / 不保存退出 |

想系统地练，服务器上自带一个 30 分钟的交互式教程：执行 `vimtutor`。

### nano 还是 vim

| | nano | vim |
|---|---|---|
| 上手 | 打开就能改，底部有提示 | 要先记住模式和几个按键 |
| 改一两个值 | 够用 | 够用 |
| 改大量内容、批量替换 | 一般 | 快得多（熟练以后） |
| 哪里都有 | Ubuntu、Debian 默认有，有些系统没有 | 几乎所有 Linux 都有 |

**本书后面改配置都用 nano 写步骤**；遇到只有 vi 的机器，用本节的几个按键就能完成同样的修改。

---

## 2-4.4 改系统配置文件：用管理员权限

> ⚠ 本节未实机验证（测试环境不能用 sudo 提权）。命令是 Ubuntu 的标准用法，第 3-2 章讲 sudo 时会再用到。

`/etc` 下的文件属于 root，要用 `sudo` 打开编辑器：

```bash
ubuntu@web01:~$ sudo cp /etc/ssh/sshd_config /etc/ssh/sshd_config.bak.20261129
ubuntu@web01:~$ sudo nano /etc/ssh/sshd_config
```

第一条是先备份（备份也要 `sudo`，因为普通用户不能在 `/etc/ssh` 里建文件），第二条用管理员权限打开。之后的操作和 2-4.2 完全一样，保存时就不会报 Permission denied 了。

还有一种更安全的写法：

```bash
ubuntu@web01:~$ sudoedit /etc/ssh/sshd_config
```

`sudoedit`（等于 `sudo -e`）先把文件复制一份临时文件，用**你自己的身份**打开编辑器改临时文件，保存退出后再用管理员权限复制回去。好处是编辑器本身不以 root 身份运行。它默认用 nano（Ubuntu 的默认编辑器 `/etc/alternatives/editor` 指向 `/bin/nano`，实测）。

**改完系统配置，别忘了让程序读取新配置**，而且大多数软件有自己的检查命令，先检查再重启。第 1-3 章改 sshd 就是这个顺序：

```text
备份  →  sudo nano 修改  →  sudo sshd -t 检查  →  sudo systemctl restart ssh  →  另开窗口验证
```

---

## 2-4.5 用 `diff` 看改了什么

现在 `app.conf` 被 nano 改了两处、被 vim 改了一处，`app.conf.bak` 是最初的样子。对比一下。

### 步骤

1. 普通格式：

   ```bash
   ubuntu@web01:~/practice/site$ diff app.conf.bak app.conf
   ```

   实测输出：

   ```text
   5c5
   < listen_port = 8080
   ---
   > listen_port = 9090
   7,8c7,8
   < max_upload_mb = 10
   < debug = false
   ---
   > max_upload_mb = 120
   > debug = true
   ```

   | 部分 | 意思 |
   |---|---|
   | `5c5` | 第 5 行被改了（c = change）。如果是 `a` 表示增加了行，`d` 表示删除了行 |
   | `<` 开头 | 第一个文件（旧的 `.bak`）里的内容 |
   | `>` 开头 | 第二个文件（新的）里的内容 |
   | `7,8c7,8` | 第 7 到 8 行被改了 |

   **记住顺序：`diff 旧文件 新文件`**，这样 `<` 是改前、`>` 是改后。写反了，含义也就反了。

2. 统一格式 `-u`，更容易看，也是网上贴改动时的通用格式：

   ```bash
   ubuntu@web01:~/practice/site$ diff -u app.conf.bak app.conf
   ```

   实测输出：

   ```text
   --- app.conf.bak        2026-11-29 12:52:05.012691320 +0800
   +++ app.conf    2026-11-29 12:51:37.592713431 +0800
   @@ -2,7 +2,7 @@
    # lines starting with # are comments

    server_name = web01
   -listen_port = 8080
   +listen_port = 9090
    log_dir = /home/ubuntu/practice/site/logs
   -max_upload_mb = 10
   -debug = false
   +max_upload_mb = 120
   +debug = true
   ```

   | 部分 | 意思 |
   |---|---|
   | `---` / `+++` | 旧文件 / 新文件，以及各自的修改时间 |
   | `@@ -2,7 +2,7 @@` | 下面显示的是旧文件从第 2 行起的 7 行、新文件从第 2 行起的 7 行 |
   | 空格开头 | 没变的行，作为上下文 |
   | `-` 开头 | 删掉的（旧的） |
   | `+` 开头 | 加上的（新的） |

   （测试时 `.bak` 是后来复制的，所以它的时间比 `app.conf` 晚；你按步骤做的话，`.bak` 的时间更早。）

3. 恢复成原样，再对比：

   ```bash
   ubuntu@web01:~/practice/site$ cp app.conf.bak app.conf
   ubuntu@web01:~/practice/site$ diff app.conf.bak app.conf
   ubuntu@web01:~/practice/site$ echo $?
   0
   ```

   两个文件完全相同时，`diff` **什么都不输出**，退出码是 `0`（不同时是 `1`）。

**看到什么算做对**：第 1 步的输出和上面一致；第 3 步没有任何输出。

### 什么时候用 diff

- 改完配置，重启服务前，`diff -u 备份 现在` 看一眼，确认只改了想改的地方。
- 服务出问题了，怀疑"谁动了配置"，拿备份一比就知道。
- 两台服务器配置不一样、表现也不一样，把一台的文件复制过来比。

**什么时候 diff 帮不上忙**：没有备份就没得比。所以"改之前先 `cp` 一份"必须成为习惯。

| 要做的事 | Windows | Ubuntu |
|---|---|---|
| 编辑文本文件 | 记事本、Notepad++ | `nano`、`vim` |
| 编辑系统配置 | 以管理员身份运行记事本 | `sudo nano` / `sudoedit` |
| 对比两个文件 | `fc /n 旧 新` / `Compare-Object (gc 旧) (gc 新)` | `diff 旧 新`、`diff -u 旧 新` |

---

## 🧱 类比

nano 像记事本：打开就写，菜单换成了底部的快捷键提示。vim 像老式收银机：平时按键都是"功能键"（找商品、删除、结账），按一下"输入键"（`i`）才能敲数字，敲完按"返回"（`Esc`）。备份加 `diff` 像改合同前先复印一份原件：改完拿复印件对照，哪一条动过一目了然；改砸了，原件还在。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| nano 改完保存，提示 `Error writing … Permission denied` | 普通用户没有权限写这个文件；其实一打开就提示过 `is unwritable`（实测） | `Ctrl+X` → `N` 退出，`sudo nano 文件` 重新打开 |
| 在 vim 里打字，内容乱了、多了空行 | 没按 `i` 进入插入模式，字母都被当成命令执行（实测 `hello` 中的 `o` 新开了一行） | `Esc`，`:q!` 不保存退出，重新打开后先按 `i` |
| vim 退不出来 | 在插入模式里输入 `:q`，冒号被当成文字；或者改过文件只输了 `:q`（实测 `E37`） | 先按 `Esc`，再 `:wq` 或 `:q!` |
| vim 里 `:w!` 也保存不了，提示 `E212: Can't open file for writing` | 权限不够，`!` 解决不了（实测） | `:q!` 退出，用 `sudo` 重新打开 |
| 改坏了配置，想不起原来写的是什么 | 改之前没备份 | 养成先 `cp 文件 文件.bak.日期` 的习惯，再改 |
| `diff` 的 `<` `>` 看反了 | 参数顺序写反了 | 固定写 `diff 旧文件 新文件` |
| nano 里按 `Ctrl+S`，屏幕不动了 | 习惯性按了 Windows 的保存键（终端可能把它当成"暂停输出"） | 按 `Ctrl+Q` 恢复；nano 的保存是 `Ctrl+O` |

> 最后一条中 nano 对 `Ctrl+S` 的处理未实机验证（取决于终端设置，新版 nano 也可能直接把它当作保存）。

---

## 🎯 动手练习

开始前先把文件恢复成原样：`cp ~/practice/site/app.conf.bak ~/practice/site/app.conf`。

### 练习 1：用 nano 改主机名配置

用 nano 把 `app.conf` 里的 `server_name = web01` 改成 `server_name = web01.example.com`。要求用**搜索**跳到这一行，不要用方向键一行行往下数。

**验收标准**：`grep server_name app.conf` 输出 `server_name = web01.example.com`；说得出你按了哪些键来搜索、保存、退出。

### 练习 2：用 vim 删一行，再用备份恢复

1. 用 vim 删掉 `debug = false` 这一整行，保存退出。
2. 用一条命令证明这一行没了，再用 `diff -u` 看到所有改动（包括练习 1 的）。
3. 假设这次删除是误操作，用备份把文件恢复成最初的样子。

**验收标准**：第 2 步 `grep -c debug app.conf` 输出 `0`，`diff -u` 里有一行 `-debug = false`；第 3 步之后 `grep -c debug app.conf` 输出 `1`，`diff app.conf.bak app.conf` 没有任何输出。

卡住了看文末参考答案。

---

## 📌 一句话总结

改前先 cp 备份；nano 用 Ctrl+O 存、Ctrl+X 退；vim 先 i 后 Esc，:wq 存、:q! 弃；改完 diff -u。

## 下一章

[第 2-5 章 管道和重定向：把命令组合起来用](05-管道和重定向.md)：前几章零散用过的 `|`、`>`、`>>`、`2>/dev/null` 一次讲清楚，并用它们统计日志（例如访问最多的 IP）。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

以下操作和输出都已实测。

### 练习 1

```bash
ubuntu@web01:~/practice/site$ nano app.conf
```

1. 按 `Ctrl+F`，输入 `server_name` 回车，光标跳到 `server_name = web01` 行首。
2. 按 `End` 到行尾，按 5 次 `Backspace` 删掉 `web01`，输入 `web01.example.com`。
3. 按 `Ctrl+X`，按 `Y`，回车（或者先 `Ctrl+O` 回车保存，再 `Ctrl+X` 退出）。

```bash
ubuntu@web01:~/practice/site$ grep server_name app.conf
server_name = web01.example.com
```

思路：文件长时，搜索比数行快得多；`End` 加退格只改值，不会误删 `server_name = ` 这部分。

### 练习 2

```bash
ubuntu@web01:~/practice/site$ vim app.conf
```

普通模式下输入 `/debug` 回车（如果右下角提示 `search hit BOTTOM, continuing at TOP`，是因为光标停在上次的位置，搜到文件末尾又从头找，不影响），光标到 `debug = false` 行；按 `dd` 删除整行；输入 `:wq` 回车。

```bash
ubuntu@web01:~/practice/site$ grep -c debug app.conf
0
ubuntu@web01:~/practice/site$ diff -u app.conf.bak app.conf
--- app.conf.bak        2026-11-29 12:52:05.012691320 +0800
+++ app.conf    2026-11-29 12:52:36.812666800 +0800
@@ -1,8 +1,7 @@
 # app.conf - practice config for the demo site
 # lines starting with # are comments

-server_name = web01
+server_name = web01.example.com
 listen_port = 8080
 log_dir = /home/ubuntu/practice/site/logs
 max_upload_mb = 10
-debug = false
ubuntu@web01:~/practice/site$ cp app.conf.bak app.conf
ubuntu@web01:~/practice/site$ grep -c debug app.conf
1
ubuntu@web01:~/practice/site$ diff app.conf.bak app.conf
```

思路：`dd` 删整行最快；`grep -c` 数出 0 说明没有了；`@@ -1,8 +1,7 @@` 里旧文件 8 行、新文件 7 行，正好少了删掉的那一行；恢复就是把备份复制回来，`diff` 无输出说明和备份完全一样。
