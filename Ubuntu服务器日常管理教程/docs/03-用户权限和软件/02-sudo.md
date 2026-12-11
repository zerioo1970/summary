# 第 3-2 章 sudo：给别人管理权限

## 这一章解决什么问题

上一章给张三开了账号。现在网站出了问题需要重启，你不在，张三没有权限。把他加进 `sudo` 组最省事，但那等于把整台服务器交给了他：他能删用户、改防火墙、装任何软件。更好的做法是**只给他需要的那几条命令**的管理员权限。这一章先弄清 sudo 是怎么判断"谁能执行什么"的，然后分别做"给完整管理员权限"和"只给重启 nginx 的权限"两种授权，并学会用 `visudo -c` 检查。sudo 的规则文件写错一个字符，可能所有人都用不了 sudo，检查这一步不能省。

## 开始之前

- 上一章你已经会了：`adduser`、`usermod -aG`、`id`、组的概念；用户 `zhangsan` 已经建好。
- 需要的环境：`ssh web01` 登录服务器。
- **保持一个已登录、能用 sudo 的 ssh 窗口不关**，所有修改在另一个窗口验证。万一 sudo 配置弄坏了，还有这个窗口（或 VMware 控制台）可以改回来。
- 本章的新概念有三个：**sudo 的工作方式**（谁能用、输谁的密码、用完记多久）、**sudoers 规则的写法**、**`/etc/sudoers.d/` 和 `visudo -c` 检查**。

> **关于本章的实测**：Ubuntu 26.04 的 `sudo` 是用 Rust 重写的 **sudo-rs**（`/usr/bin/sudo` 指向 `/usr/lib/cargo/bin/sudo`，实测），规则文件的写法和传统 sudo 相同。测试环境不允许程序提权（实测 sudo 报 `The "no new privileges" flag is set, which prevents sudo from running as root.`），所以**规则文件的写入和 `visudo -c` 检查都是实测的**，而"张三实际执行 sudo 时看到什么"标注了未实机验证。

---

## 3-2.1 sudo 是怎么工作的

```mermaid
graph TB
    A["zhangsan 输入<br/>sudo systemctl restart nginx"] --> B{"规则里允许<br/>zhangsan 执行这条命令吗"}
    B -->|"不允许"| C["拒绝，并记录日志"]
    B -->|"允许"| D["要求输入 zhangsan<br/>自己的密码"]
    D --> E["以 root 身份执行<br/>15 分钟内再用不用输密码"]
```

| 要点 | 说明 |
|---|---|
| 输**谁**的密码 | 输**你自己**的密码，不是 root 的。Ubuntu 的 root 账号默认没有密码，不能直接登录 |
| 谁能用 | 由规则文件 `/etc/sudoers` 和 `/etc/sudoers.d/` 下的文件决定 |
| 记多久 | 输一次密码后，一段时间内（默认 15 分钟）再用 sudo 不再问 |
| 留记录 | 每次 sudo 都会记进系统日志，谁在什么时间用 sudo 执行了什么，事后都查得到（第 8-1 章） |

和 Windows 的对照：

| | Windows Server | Ubuntu Server |
|---|---|---|
| 临时用管理员权限 | "以管理员身份运行"，UAC 弹窗 | 命令前加 `sudo` |
| 给某人完整管理员权限 | 加入 Administrators 组 | 加入 `sudo` 组 |
| 只给某几项管理权限 | 组策略的"用户权限分配"、JEA（Just Enough Administration） | `/etc/sudoers.d/` 里写规则 |
| 谁做了什么 | 安全日志 | `journalctl` 里 sudo 的记录 |

### 看系统默认的规则

```bash
ubuntu@web01:~$ sudo grep -vE '^#|^$' /etc/sudoers
```

实测：

```text
Defaults	env_reset
Defaults	mail_badpass
Defaults	secure_path="/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin:/snap/bin"
Defaults	use_pty
root	ALL=(ALL:ALL) ALL
%admin ALL=(ALL) ALL
%sudo	ALL=(ALL:ALL) ALL
@includedir /etc/sudoers.d
```

重要的是最后三行：

| 行 | 意思 |
|---|---|
| `%sudo ALL=(ALL:ALL) ALL` | **`sudo` 组的所有成员**（`%` 开头表示组）可以以任何身份执行任何命令。你的 `ubuntu` 用户能用 sudo，就是因为安装程序把它放进了 sudo 组 |
| `%admin ALL=(ALL) ALL` | 老版本 Ubuntu 用 `admin` 组，为了兼容还留着 |
| `@includedir /etc/sudoers.d` | 再读取 `/etc/sudoers.d/` 目录里的文件。**你自己的规则都放在这个目录里**，不改 `/etc/sudoers` 本身 |

`secure_path` 是 sudo 执行命令时使用的 PATH，里面**没有你的 `~/bin`**。所以第 2-7 章说，用 sudo 运行 `~/bin` 里的脚本要写完整路径。

---

## 3-2.2 给完整管理员权限：加入 sudo 组

适合你信得过、本来就要负责整台服务器的人。

### 步骤

1. 加入 sudo 组（上一章的 `-aG`）：

   ```bash
   ubuntu@web01:~$ sudo usermod -aG sudo zhangsan
   ubuntu@web01:~$ id zhangsan
   uid=1001(zhangsan) gid=1001(zhangsan) groups=1001(zhangsan),27(sudo),100(users),1004(webadmin)
   ubuntu@web01:~$ getent group sudo
   sudo:x:27:ubuntu,zhangsan
   ```

   （实测。）

2. 张三**重新登录后**就能用 sudo 了（组在登录时读取）。

   > ⚠ 以下张三这边的输出未实机验证。

   ```bash
   zhangsan@web01:~$ sudo whoami
   [sudo: authenticate] Password:
   root
   ```

   输入**张三自己**的密码，`whoami` 输出 `root`，说明这条命令是以 root 身份执行的。

3. 收回：

   ```bash
   ubuntu@web01:~$ sudo gpasswd -d zhangsan sudo
   Removing user zhangsan from group sudo
   ubuntu@web01:~$ getent group sudo
   sudo:x:27:ubuntu
   ```

   （实测。）他下次登录起就没有 sudo 权限了。

**什么时候不该这样做**：对方只需要做一两件事（重启服务、看日志）时。sudo 组的权限是全部，包括 `sudo su -` 直接变成 root、`sudo rm -rf /`。

---

## 3-2.3 只给几条命令：在 `/etc/sudoers.d/` 写规则

### 规则的格式

```text
谁      在哪些主机=(以谁的身份)  能执行哪些命令
zhangsan ALL=(root)              /usr/bin/systemctl restart nginx, /usr/bin/systemctl status nginx
```

| 部分 | 本例 | 意思 |
|---|---|---|
| 谁 | `zhangsan` | 用户名；写 `%组名` 表示一个组 |
| 在哪些主机 | `ALL` | 规则文件可以给多台服务器共用，所以有这一项；单台服务器一律写 `ALL` |
| `(以谁的身份)` | `(root)` | 以 root 身份执行；`(ALL:ALL)` 表示可以以任何用户、任何组执行 |
| 命令 | `/usr/bin/systemctl restart nginx, …` | **必须写完整路径**；多条用逗号分开；带参数时，参数必须一字不差 |

![一条 sudo 规则怎么读](image/3-2-01-sudoers规则.png)

命令的完整路径用 `which` 查：

```bash
ubuntu@web01:~$ which systemctl
/usr/bin/systemctl
```

（实测。）

### 步骤

1. 写规则文件（文件名用 `zhangsan-nginx`，**不要带点**，原因见 3-2.4）：

   ```bash
   ubuntu@web01:~$ echo 'zhangsan ALL=(root) /usr/bin/systemctl restart nginx, /usr/bin/systemctl status nginx' | sudo tee /etc/sudoers.d/zhangsan-nginx
   zhangsan ALL=(root) /usr/bin/systemctl restart nginx, /usr/bin/systemctl status nginx
   ```

   （实测。）为什么用 `echo … | sudo tee`，第 2-5 章讲过：`>` 没有 sudo 权限。

2. 把文件权限设成只读：

   ```bash
   ubuntu@web01:~$ sudo chmod 440 /etc/sudoers.d/zhangsan-nginx
   ubuntu@web01:~$ sudo ls -l /etc/sudoers.d
   total 8
   -r--r----- 1 root root  863 Jan 15  2026 README
   -r--r----- 1 root root   86 Nov 30 20:08 zhangsan-nginx
   ```

   （实测。）和自带的 `README` 一样是 `-r--r-----`（440）。规则文件谁都不该能改，普通用户也不该能读到别人有什么权限（权限的数字写法下一章讲）。

3. **检查语法**：

   ```bash
   ubuntu@web01:~$ sudo visudo -c
   /etc/sudoers: parsed OK
   ```

   （实测。）`-c` 是 check，检查 `/etc/sudoers` 和它包含的所有文件。`parsed OK` 表示没问题。**每次改完都要执行这一步。**

4. 张三那边的效果。

   > ⚠ 以下张三这边的输出未实机验证（规则本身已经过 `visudo -c` 实测）。

   允许的命令：

   ```bash
   zhangsan@web01:~$ sudo systemctl restart nginx
   [sudo: authenticate] Password:
   ```

   输入他自己的密码后执行。

   不在规则里的命令，会被拒绝并记录：

   ```bash
   zhangsan@web01:~$ sudo systemctl stop nginx
   ```

   提示他没有权限执行这条命令。注意 `restart` 允许、`stop` 不允许：**参数也是规则的一部分**。

   查看自己被允许执行哪些命令：

   ```bash
   zhangsan@web01:~$ sudo -l
   ```

   列出适用于他的规则。

**看到什么算做对**：`visudo -c` 输出 `/etc/sudoers: parsed OK`；`/etc/sudoers.d/zhangsan-nginx` 的权限是 `-r--r-----`。

### 按组授权

人多时把规则写给组，比一个个人写更好管理。让 `webadmin` 组的人都能重新加载和查看 nginx：

```text
%webadmin ALL=(root) /usr/bin/systemctl reload nginx, /usr/bin/systemctl status nginx
```

新同事来了加进组（上一章），就自动有了这个权限。

### 改坏一处试试：命令没写完整路径

```bash
ubuntu@web01:~$ echo 'zhangsan ALL=(root) systemctl restart nginx' | sudo tee /etc/sudoers.d/bad1
ubuntu@web01:~$ sudo visudo -c
```

实测：

```text
/etc/sudoers.d/bad1:1:21: syntax error: fully qualified path needed
zhangsan ALL=(root) systemctl restart nginx
                    ^~~~~~~~~~~~~~~~~~~~~~~
visudo: invalid sudoers file
```

`bad1:1:21` 是"文件 bad1 的第 1 行第 21 个字符"，下面用 `^~~~` 标出了出错的位置："需要完整路径"。

### 改坏一处试试：括号没配对

```bash
ubuntu@web01:~$ sudo rm /etc/sudoers.d/bad1
ubuntu@web01:~$ echo 'zhangsan ALL=(root /usr/bin/systemctl restart nginx' | sudo tee /etc/sudoers.d/bad2
ubuntu@web01:~$ sudo visudo -c
```

实测：

```text
/etc/sudoers.d/bad2:1:20: syntax error: expecting ')' but found '/'
zhangsan ALL=(root /usr/bin/systemctl restart nginx
                   ^
visudo: invalid sudoers file
```

"期望是 `)`，却遇到了 `/`"。删掉这个坏文件：

```bash
ubuntu@web01:~$ sudo rm /etc/sudoers.d/bad2
```

**规则文件有语法错误时，sudo 可能拒绝工作**，所有人（包括你自己）都用不了 sudo，那时连删这个文件都需要 sudo。这就是为什么要保留一个已登录的 root 窗口，以及每次都先 `visudo -c`。真到了这一步，救法在第 9-2 章（用 VMware 控制台进入恢复模式）。

> 只检查一个文件，可以用 `sudo visudo -c -f /etc/sudoers.d/bad2`，实测输出和上面相同。

---

## 3-2.4 一个不报错的坑：文件名里不能有点

按照很多软件的习惯，你可能会把规则文件起名叫 `webadmin.conf`。看看会怎样：

```bash
ubuntu@web01:~$ echo '%webadmin ALL=(root /broken' | sudo tee /etc/sudoers.d/webadmin.conf
ubuntu@web01:~$ sudo visudo -c
/etc/sudoers: parsed OK
```

（实测。）这一行明明有语法错误（括号没配对），检查却说 `parsed OK`。把文件名改掉点：

```bash
ubuntu@web01:~$ sudo mv /etc/sudoers.d/webadmin.conf /etc/sudoers.d/webadmin
ubuntu@web01:~$ sudo visudo -c
/etc/sudoers.d/webadmin:1:21: syntax error: expecting ')' but found '/'
%webadmin ALL=(root /broken
                    ^
visudo: invalid sudoers file
ubuntu@web01:~$ sudo rm /etc/sudoers.d/webadmin
```

（实测。）这次报错了。原因写在目录自带的说明里：

```bash
ubuntu@web01:~$ sudo cat /etc/sudoers.d/README
```

里面写着：sudo 只读取这个目录里**名字不以 `~` 结尾、不含 `.`** 的文件。`webadmin.conf` 含有点，**整个文件被忽略**：写错了不报错，写对了也不生效。你以为给了权限，其实什么都没发生。

**`/etc/sudoers.d/` 里的文件名：只用字母、数字、`-`、`_`，不要扩展名。** 这一点和第 1-3 章的 `sshd_config.d/`（文件必须以 `.conf` 结尾）正好相反，很容易记混。

| 目录 | 文件名要求 |
|---|---|
| `/etc/ssh/sshd_config.d/` | **必须**以 `.conf` 结尾 |
| `/etc/sudoers.d/` | **不能**含 `.` |
| `/etc/apt/sources.list.d/` | 以 `.sources` 或 `.list` 结尾（第 3-4 章） |

---

## 3-2.5 用 `visudo` 直接编辑

上面用 `echo | tee` 写一行规则，适合照着教程做。要修改已有的规则文件，用 `visudo`：

```bash
ubuntu@web01:~$ sudo visudo -f /etc/sudoers.d/zhangsan-nginx
```

> ⚠ 交互编辑过程未实机验证（测试环境不能 sudo）。

它用默认编辑器（Ubuntu 是 nano）打开文件的一份临时副本，你保存退出时它先检查语法，**有错就不写入**，并提示你回去改。这比 `sudo nano` 直接改安全。不带 `-f` 的 `sudo visudo` 编辑的是 `/etc/sudoers` 本身，一般不需要。

`visudo` 的选项（实测 `visudo --help`）：

```text
usage: visudo [-chqsV] [[-f] sudoers ]

Options:
  -c, --check              check-only mode
  -f, --file=sudoers       specify sudoers file location
  -h, --help               display help message and exit
  -V, --version            display version information and exit
```

---

## 3-2.6 收回权限

删掉规则文件即可，立刻生效，不用重启任何东西：

```bash
ubuntu@web01:~$ sudo rm /etc/sudoers.d/zhangsan-nginx
ubuntu@web01:~$ sudo visudo -c
/etc/sudoers: parsed OK
```

> 本章后面不再需要这条规则，可以删掉；第 4-1 章装好 nginx 后，练习里会再建一次。

### 不要这样授权

| 写法 | 问题 |
|---|---|
| `zhangsan ALL=(ALL) NOPASSWD: ALL` | 不要密码、什么都能做。他的电脑被人拿到，这台服务器就完全没有防护 |
| `zhangsan ALL=(root) /usr/bin/nano` | 用 nano 能改任何文件，包括 `/etc/sudoers`，等于给了全部权限 |
| `zhangsan ALL=(root) /usr/bin/less /var/log/*` | `less` 里可以执行 shell 命令（输入 `!命令`），同样等于全部权限 |
| `zhangsan ALL=(root) /usr/bin/systemctl` | 不带参数就是允许 systemctl 的所有用法，包括停掉 ssh |

**原则**：只给完成工作所需的最少命令，带上完整的参数；不给编辑器、`less`、shell 这类"能干任何事"的程序。要让人看日志，加入 `adm` 组（上一章），不用 sudo。

`NOPASSWD:` 只在一种情况下用：自动运行的脚本需要执行某一条特定命令（第 9-1 章的备份），而且这条规则只写给专门的账号、只写那一条命令。

---

## 🧱 类比

sudo 像公司的领用登记：仓库（root 权限）平时锁着，需要的人到登记处报上自己的名字和工号（输自己的密码），登记处查名单（sudoers 规则）：你在"可领用所有物品"名单上（sudo 组），就什么都能领；你只在"可领扳手"名单上，就只能领扳手。每次领用都记在本子上（日志）。登记名单写错了一个格式（语法错误），登记处可能直接关门，谁都领不了东西，所以改名单之前要先找人核对（`visudo -c`）。

---

## ⚠️ 踩坑警告

| 现象 | 原因 | 怎么改 |
|---|---|---|
| 写了规则不生效，`visudo -c` 也不报错 | 文件名里有 `.`，整个文件被忽略（实测 `webadmin.conf` 里的语法错误都检查不出来） | 文件名去掉点，例如 `webadmin` |
| `visudo -c` 报 `fully qualified path needed` | 规则里的命令没写完整路径（实测） | 用 `which 命令` 查路径，写成 `/usr/bin/systemctl` |
| 改了规则后所有人都用不了 sudo | 规则文件语法错误 | 每次改完 `sudo visudo -c`；保留一个已登录窗口；已经坏了见第 9-2 章 |
| 加入 sudo 组后还是不能用 sudo | 组在登录时读取 | 退出重新登录 |
| sudo 找不到 `~/bin` 里的脚本 | sudo 用自己的 `secure_path`（实测里没有 `~/bin`） | 写完整路径 |
| sudo 要密码时输了 root 密码，一直错 | sudo 要的是你自己的密码 | 输入当前登录用户的密码 |
| 给了 `nano`、`less` 的 sudo 权限，对方能改任何东西 | 这些程序能打开任意文件或执行命令 | 不给编辑器和分页器 sudo 权限 |

---

## 🎯 动手练习

### 练习 1：按组授权

让 `webadmin` 组的所有成员都能执行 `systemctl reload nginx` 和 `systemctl status nginx`（只有这两条），规则放在 `/etc/sudoers.d/webadmin` 里。

**验收标准**：`sudo visudo -c` 输出 `/etc/sudoers: parsed OK`；`sudo ls -l /etc/sudoers.d` 里 `webadmin` 的权限是 `-r--r-----`；`sudo cat /etc/sudoers.d/webadmin` 显示的规则以 `%webadmin` 开头，命令都是完整路径。

### 练习 2：找出"不生效"的原因

同事说他写了 `/etc/sudoers.d/deploy.rules`，内容是：

```text
deploy ALL=(root) /usr/bin/systemctl restart myapp
```

`visudo -c` 也通过了，可 `deploy` 用户就是用不了这条命令。说出原因，并写出修正的命令。

**验收标准**：答出"文件名里有点、被忽略"，给出改名命令，改名后再 `visudo -c`。

卡住了看文末参考答案。

---

## 📌 一句话总结

规则放 sudoers.d、文件名不带点、命令写全路径、改完必 visudo -c；只给需要的命令。

## 下一章

[第 3-3 章 文件权限和网站目录规划](03-文件权限和网站目录.md)：看懂 `rwx`，用 `chmod`、`chown` 规划 `/srv/www`：让 webadmin 组的人能改网站文件，网站程序只能读。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->
































## 参考答案

### 练习 1

```bash
ubuntu@web01:~$ printf '%%webadmin ALL=(root) /usr/bin/systemctl reload nginx, /usr/bin/systemctl status nginx\n' | sudo tee /etc/sudoers.d/webadmin
%webadmin ALL=(root) /usr/bin/systemctl reload nginx, /usr/bin/systemctl status nginx
ubuntu@web01:~$ sudo chmod 440 /etc/sudoers.d/webadmin
ubuntu@web01:~$ sudo visudo -c
/etc/sudoers: parsed OK
ubuntu@web01:~$ sudo ls -l /etc/sudoers.d
total 12
-r--r----- 1 root root  863 Jan 15  2026 README
-r--r----- 1 root root   86 Nov 30 20:23 webadmin
-r--r----- 1 root root   86 Nov 30 20:08 zhangsan-nginx
```

（以上已实测。你如果在 3-2.6 已经删了 `zhangsan-nginx`，列表里就没有它。）

思路：`%` 开头表示组；`printf` 里的 `%` 有特殊含义要写成 `%%`（用 `echo '%webadmin …'` 也可以）；权限 440、`visudo -c` 通过，两步都不能省。

### 练习 2

原因：`/etc/sudoers.d/` 里名字含 `.` 的文件会被 sudo 整个忽略（目录里的 README 写明了这条规则），所以 `visudo -c` 也不检查它，规则也不生效。

```bash
ubuntu@web01:~$ sudo mv /etc/sudoers.d/deploy.rules /etc/sudoers.d/deploy
ubuntu@web01:~$ sudo chmod 440 /etc/sudoers.d/deploy
ubuntu@web01:~$ sudo visudo -c
```

> ⚠ 这几条命令的写法和 3-2.4 节实测过的一样，这道题本身没有单独实测。

思路：`visudo -c` 通过不代表规则生效，它根本没读这个文件；排查"写了不生效"时，先看文件名。
