# 第 3 章 在 Ubuntu 26.04 服务器上安装 MySQL 8.4

> 所属部分：第一部分 认识和安装　·　预计用时：60 分钟（阅读 30 分钟 + 操作和练习 30 分钟）

## 这一章学什么

学习时 MySQL 装在自己的 Windows 电脑上（第 2 章）。正式运行的网站和业务系统，MySQL 通常装在 Linux 服务器上。这一章在 Ubuntu 26.04 服务器上装一遍，看看和 Windows 有哪些不同。

学完这一章，你能做到：

- 用 `apt` 一条命令装好 MySQL 8.4，知道它装了哪几个包、文件放在哪里。
- 用 `systemctl` 查看、启动、停止 MySQL 服务。
- 说清楚为什么 Ubuntu 上 `sudo mysql` 不用密码就能登录，而 `mysql -u root -p` 反而登录不了。
- 用 `mysql_secure_installation` 做安装后的安全设置。
- 找到服务器的配置文件，用新建配置文件的方式修改参数。

本章有三个新概念：apt 软件包、systemd 服务、auth_socket 认证。

## 开始之前

- 完成第 1、2 章。
- 一台 Ubuntu 26.04 服务器（虚拟机或云服务器都行），你能用 ssh 以 `ubuntu` 用户登录，并且能用 sudo。本书示例服务器的名字是 `web01`，地址是 `192.168.1.50`。
- 还没有服务器的话，可以先只读本章，知道有这些区别；本书后面的章节都用 Windows 上的 MySQL 练习，不依赖本章。

命令前的提示符表示在哪里执行：

| 提示符 | 在哪里 |
|---|---|
| `PS C:\Users\zhang>` | 你的 Windows 电脑的 PowerShell |
| `ubuntu@web01:~$` | 用 ssh 登录后的 Ubuntu 服务器，`ubuntu` 用户 |
| `mysql>` | MySQL 命令行客户端 |

实测说明：本章在 Ubuntu 26.04.1 的根文件系统里用官方软件源的 `mysql-server 8.4.13.1-0ubuntu0.26.04.1` 实测了安装、登录、`mysql_secure_installation` 和配置文件。写作环境没有 systemd，`systemctl` 的输出标注「⚠ 未实机验证」。

---

## 3.1 原理：Ubuntu 上的文件放在哪里

### 和 Windows 的区别

![程序在 /usr，数据在 /var/lib/mysql，配置在 /etc/mysql，日志在 /var/log/mysql，服务是 mysql.service](images/ch03-01-Ubuntu上装好后多了什么.png)

*图 3-1　Ubuntu 上 MySQL 的文件位置（示意图）*

Windows 上，一个软件的东西大多放在它自己的文件夹里。Linux 的习惯是**按用途分目录**：所有软件的程序都在 `/usr`，配置都在 `/etc`，数据都在 `/var/lib`，日志都在 `/var/log`。

| 东西 | Windows（第 2 章） | Ubuntu（本章） |
|---|---|---|
| 服务器程序 | `C:\Program Files\MySQL\MySQL Server 8.4\bin\mysqld.exe` | `/usr/sbin/mysqld` |
| 命令行客户端 | `…\bin\mysql.exe`，要自己加进 Path | `/usr/bin/mysql`，装好就能直接用 |
| 配置文件 | `C:\ProgramData\MySQL\MySQL Server 8.4\my.ini` | `/etc/mysql/mysql.conf.d/mysqld.cnf` 等多个文件 |
| 数据目录 | `C:\ProgramData\MySQL\MySQL Server 8.4\Data\` | `/var/lib/mysql/` |
| 错误日志 | `Data\电脑名.err` | `/var/log/mysql/error.log` |
| 服务 | Windows 服务 `MySQL84` | systemd 服务 `mysql`（`mysql.service`） |
| 服务以谁的身份运行 | Network Service | Linux 用户 `mysql` |
| 本机连接方式 | TCP/IP（localhost:3306） | 套接字文件 `/var/run/mysqld/mysqld.sock` |
| root 怎样登录 | 密码 | `sudo mysql`，不用密码（3.4 节） |
| 默认允许谁连接 | 本机和网络都可以（防火墙没开放时网络连不进来） | 只允许本机（`bind-address = 127.0.0.1`） |

表里最后三行是最容易踩坑的地方，后面几节逐个讲。

**套接字文件（socket file）是同一台机器上两个程序之间通信用的特殊文件。** 客户端和服务器在同一台 Linux 机器上时，`mysql` 默认通过 `/var/run/mysqld/mysqld.sock` 连接，不经过网络，也不用 3306 端口。

---

## 3.2 用 apt 安装

### 原理

**apt 是 Ubuntu 的软件包管理工具：它从 Ubuntu 的软件源下载软件包，自动把这个包需要的其他包（依赖）也一起装上。** 你不用去官网下载安装程序，也不用管版本搭配。

![mysql-server 依赖 mysql-server-core、mysql-client、mysql-common](images/ch03-02-apt装了哪些包.png)

*图 3-2　apt install mysql-server 装了哪几个 MySQL 包*

### 第 1 步：从 Windows 登录服务器

```text
PS C:\Users\zhang> ssh ubuntu@192.168.1.50
```

输入 ubuntu 用户的密码（或用密钥登录），看到 `ubuntu@web01:~$` 提示符。

### 第 2 步：更新软件包列表

```text
ubuntu@web01:~$ sudo apt update
```

`apt update` 从软件源下载最新的软件包列表，让 apt 知道现在能装的最新版本是哪个。`sudo` 表示以管理员身份运行，会要求输入 ubuntu 用户的密码。

**看到什么算做对**：最后一行是 `Reading package lists... Done` 或者提示有多少个包可以升级，没有 `Err:` 开头的行。

### 第 3 步：安装

```text
ubuntu@web01:~$ sudo apt install mysql-server
```

apt 会先列出要装的包，然后问 `Continue? [Y/n]`，按回车（默认是 Y）。实测的输出（中间的下载和解包过程省略，依赖包列表是最小化系统上的，你的服务器上已有的包不会再列出）：

```text
Installing:
  mysql-server

Installing dependencies:
  adduser                  libhtml-parser-perl     libprotobuf-lite32t64
  krb5-locales             libhtml-tagset-perl     libtcmalloc-minimal4t64
  libaio1t64               libhtml-template-perl   libtimedate-perl
  libcgi-fast-perl         libhttp-date-perl       libtirpc-common
  libcgi-pm-perl           libhttp-message-perl    libtirpc3t64
  libclone-perl            libicu78                libunwind8
  libedit2                 libio-html-perl         liburi-perl
  libencode-locale-perl    libk5crypto3            mysql-client
  libfcgi-bin              libkeyutils1            mysql-client-core
  libfcgi-perl             libkrb5-3               mysql-common
  libfcgi0t64              libkrb5support0         mysql-server-core
  libgdbm-compat4t64       liblwp-mediatypes-perl  netbase
  libgdbm6t64              libmecab2               perl
  libgoogle-perftools4t64  libnuma1                perl-modules-5.40
  libgssapi-krb5-2         libperl5.40             psmisc

Summary:
  Upgrading: 1, Installing: 46, Removing: 0, Not Upgrading: 42
  Download size: 47.9 MB
  Space needed: 279 MB / 91.9 GB available

Continue? [Y/n]
…
Setting up mysql-client-core (8.4.13.1-0ubuntu0.26.04.1) ...
Setting up mysql-client (8.4.13.1-0ubuntu0.26.04.1) ...
Setting up mysql-server-core (8.4.13.1-0ubuntu0.26.04.1) ...
Setting up mysql-server (8.4.13.1-0ubuntu0.26.04.1) ...
update-alternatives: using /etc/mysql/mysql.cnf to provide /etc/mysql/my.cnf (my.cnf) in auto mode
```

| 输出 | 意思 |
|---|---|
| `Installing: mysql-server` | 你要求装的包 |
| `Installing dependencies:` | 为了让 mysql-server 能运行，apt 自动加上的依赖包，其中 4 个是 MySQL 自己的包（图 3-2） |
| `Download size: 47.9 MB` | 要下载多少 |
| `Setting up mysql-server (8.4.13.1-0ubuntu0.26.04.1)` | 正在配置这个包。mysql-server 配置时会做三件事：初始化数据目录 `/var/lib/mysql`、把 root 设成 auth_socket 认证、注册并启动 mysql 服务 |
| `update-alternatives: using /etc/mysql/mysql.cnf to provide /etc/mysql/my.cnf` | 把 `/etc/mysql/my.cnf` 指向 `mysql.cnf`（3.6 节讲） |

**看到什么算做对**：最后没有 `Error` 或 `dpkg: error` 开头的行，`Setting up mysql-server` 之后回到了提示符。

`Summary` 里的 `Upgrading: 1` 和 `Not Upgrading: 42` 是因为实测用的最小化系统没有先升级（被顺带升级的是 perl-base）。在已经 `sudo apt upgrade` 过的服务器上，这两个数一般是 0。`Continue? [Y/n]` 这一行实测时用 `-y` 自动回答，没有出现。

### 第 4 步：确认版本

```text
ubuntu@web01:~$ mysql --version
mysql  Ver 8.4.13-0ubuntu0.26.04.1 for Linux on x86_64 ((Ubuntu))
```

**看到什么算做对**：版本是 `8.4.13`，后面带着 Ubuntu 的打包编号。

### 为什么 Ubuntu 的版本号和官网的一样

Ubuntu 26.04 的软件源里，MySQL 一直停在 8.4 系列，Ubuntu 会把官方的 8.4 修复版（8.4.13、8.4.14……）打包放进更新源。所以用 `sudo apt upgrade` 就能升到最新的 8.4.x，不会突然跳到 9.x。这正是 LTS 服务器上想要的效果。

---

## 3.3 确认服务在运行

### 原理

**systemd 是 Ubuntu 管理服务的程序，`systemctl` 是操作它的命令。** 作用和 Windows 的「服务」窗口一样：启动、停止、设置开机自启、查看状态。mysql-server 装好后已经自动启动，并设成了开机自启。

### 第 1 步：查看服务状态

![systemctl status mysql 的输出：enabled 表示开机自启，active (running) 表示正在运行](images/ch03-03-systemctl-status.png)

*图 3-3　systemctl status mysql 的输出（示意图）*

```text
ubuntu@web01:~$ systemctl status mysql
```

输出可能很长，看完按 `q` 退出。

**看到什么算做对**：`Loaded:` 那一行有 `enabled`，`Active:` 那一行是绿色的 `active (running)`。

⚠ systemctl 的输出未实机验证；服务名 `mysql`、说明 `MySQL Community Server`、启动命令 `/usr/sbin/mysqld` 取自软件包里的 `/usr/lib/systemd/system/mysql.service`。

### 第 2 步：看它在监听什么地址

登录 MySQL（下一节细讲为什么要加 sudo），查 `bind_address`：

```text
ubuntu@web01:~$ sudo mysql
Welcome to the MySQL monitor.  Commands end with ; or \g.
Your MySQL connection id is 10
Server version: 8.4.13-0ubuntu0.26.04.1 (Ubuntu)

Copyright (c) 2000, 2026, Oracle and/or its affiliates.

Oracle is a registered trademark of Oracle Corporation and/or its
affiliates. Other names may be trademarks of their respective
owners.

Type 'help;' or '\h' for help. Type '\c' to clear the current input statement.

mysql> SHOW VARIABLES LIKE '%bind_address';
+---------------------+-----------+
| Variable_name       | Value     |
+---------------------+-----------+
| bind_address        | 127.0.0.1 |
| mysqlx_bind_address | 127.0.0.1 |
+---------------------+-----------+
2 rows in set (0.00 sec)

mysql> SELECT @@datadir, @@log_error, @@socket;
+-----------------+--------------------------+-----------------------------+
| @@datadir       | @@log_error              | @@socket                    |
+-----------------+--------------------------+-----------------------------+
| /var/lib/mysql/ | /var/log/mysql/error.log | /var/run/mysqld/mysqld.sock |
+-----------------+--------------------------+-----------------------------+
1 row in set (0.00 sec)
```

| 结果 | 意思 |
|---|---|
| `bind_address = 127.0.0.1` | 服务器只在 127.0.0.1（本机）上监听 3306。**别的电脑连不进来**，这是 Ubuntu 软件包的安全默认值。需要远程连接时怎样改，见第 42 章 |
| `mysqlx_bind_address = 127.0.0.1` | X Protocol（33060 端口）也只允许本机 |
| `@@datadir` | 数据目录 `/var/lib/mysql/` |
| `@@log_error` | 错误日志 `/var/log/mysql/error.log` |
| `@@socket` | 本机连接用的套接字文件 |

`@@变量名` 用来查看服务器的一个设置（系统变量）的当前值，第 5 章会再讲。

**看到什么算做对**：`bind_address` 是 `127.0.0.1`，三个路径和图 3-1 一致。

---

## 3.4 为什么 sudo mysql 不用密码：auth_socket

### 原理

在 Windows 上，root 用的是密码。Ubuntu 的软件包安装时，把 MySQL 的 root 设成了另一种认证方式：

**auth_socket 认证不检查密码，而是问操作系统「通过套接字连过来的这个进程，是哪个操作系统用户」，这个用户名和要登录的 MySQL 用户名相同才允许登录。**

![sudo mysql 以操作系统 root 运行，和 MySQL root 同名，允许；不加 sudo 时是 ubuntu，拒绝](images/ch03-04-auth_socket原理.png)

*图 3-4　auth_socket 怎样判断能不能登录（示意图）*

为什么 Ubuntu 要这样设置？

| 好处 | 说明 |
|---|---|
| root 没有密码可以泄露或被猜 | 不存在「root 密码写在脚本里被别人看到」的问题 |
| 网络上登录不了 root | auth_socket 只对套接字连接有效，从网络（TCP）连过来一律拒绝 |
| 管理员不用另记一个密码 | 能 sudo 的人就能管理 MySQL，权限跟着 Linux 账号走 |

### 小例子：看看 root 用的是什么认证

```text
mysql> SELECT user, host, plugin FROM mysql.user;
+------------------+-----------+-----------------------+
| user             | host      | plugin                |
+------------------+-----------+-----------------------+
| debian-sys-maint | localhost | auth_socket           |
| mysql.infoschema | localhost | caching_sha2_password |
| mysql.session    | localhost | caching_sha2_password |
| mysql.sys        | localhost | caching_sha2_password |
| root             | localhost | auth_socket           |
+------------------+-----------+-----------------------+
5 rows in set (0.00 sec)
```

| 列 | 意思 |
|---|---|
| `user`、`host` | MySQL 用户名和允许从哪里登录（第 40 章） |
| `plugin` | 这个用户用哪种认证方式（认证插件） |
| `root` 的 `plugin` 是 `auth_socket` | 就是本节说的情况 |
| `debian-sys-maint` | Ubuntu 软件包自己用的维护账号（升级时用），也是 auth_socket，不要删 |
| `mysql.infoschema` 等三个 | MySQL 内部使用的账号，不能登录，不要动 |
| `caching_sha2_password` | 用密码认证，MySQL 8.4 的默认方式。Windows 上的 root 就是它 |

**看到什么算做对**：root 那一行的 plugin 是 `auth_socket`。

### 改一处试试：不加 sudo

```text
ubuntu@web01:~$ mysql -u root -p
Enter password: 
ERROR 1698 (28000): Access denied for user 'root'@'localhost'
```

不管输入什么密码（甚至直接回车），结果都一样。因为你是操作系统用户 `ubuntu`，不是 `root`，auth_socket 根本不看密码。

注意和 ERROR 1045 的区别：1045 后面会带 `(using password: YES)`，意思是「密码不对」；1698 没有这一段，意思是「这个用户的认证方式不允许你这样登录」。

---

## 3.5 安装后的安全设置：mysql_secure_installation

### 原理

`mysql_secure_installation` 是 MySQL 自带的一个小工具，一问一答地把新装的 MySQL 调整得更安全。

![验证密码组件学习时选 n，删除匿名用户、禁止 root 远程登录、删除 test 库、重新加载权限都选 y](images/ch03-05-安全设置的四个问题.png)

*图 3-5　mysql_secure_installation 的问题和建议的回答*

### 运行

```text
ubuntu@web01:~$ sudo mysql_secure_installation

Securing the MySQL server deployment.

Connecting to MySQL using a blank password.

VALIDATE PASSWORD COMPONENT can be used to test passwords
and improve security. It checks the strength of password
and allows the users to set only those passwords which are
secure enough. Would you like to setup VALIDATE PASSWORD component?

Press y|Y for Yes, any other key for No: n

Skipping password set for root as authentication with auth_socket is used by default.
If you would like to use password authentication instead, this can be done with the "ALTER_USER" command.
See https://dev.mysql.com/doc/refman/8.0/en/alter-user.html#alter-user-password-management for more information.

By default, a MySQL installation has an anonymous user,
allowing anyone to log into MySQL without having to have
a user account created for them. This is intended only for
testing, and to make the installation go a bit smoother.
You should remove them before moving into a production
environment.

Remove anonymous users? (Press y|Y for Yes, any other key for No) : y
Success.


Normally, root should only be allowed to connect from
'localhost'. This ensures that someone cannot guess at
the root password from the network.

Disallow root login remotely? (Press y|Y for Yes, any other key for No) : y
Success.

By default, MySQL comes with a database named 'test' that
anyone can access. This is also intended only for testing,
and should be removed before moving into a production
environment.


Remove test database and access to it? (Press y|Y for Yes, any other key for No) : y
 - Dropping test database...
Success.

 - Removing privileges on test database...
Success.

Reloading the privilege tables will ensure that all changes
made so far will take effect immediately.

Reload privilege tables now? (Press y|Y for Yes, any other key for No) : y
Success.

All done! 
```

| 输出 | 意思 |
|---|---|
| `Connecting to MySQL using a blank password.` | 它用空密码连接。因为是 sudo 运行，走的是 auth_socket，能连上 |
| `Would you like to setup VALIDATE PASSWORD component?` 答 `n` | 不启用密码强度检查。启用后，以后建账号时密码不够复杂会被拒绝 |
| `Skipping password set for root …` | root 用的是 auth_socket，跳过设置 root 密码这一步 |
| 后面四个问题都答 `y` | 删匿名用户、禁止 root 从网络登录、删 test 库、让修改立即生效 |
| `All done!` | 完成 |

**看到什么算做对**：最后显示 `All done!`，每个 `y` 后面都是 `Success.`。

在 MySQL 8.4 上，新装的服务器本来就没有匿名用户和 test 库，这几步实际上是在「确认一遍」。但这个工具在老版本上是必做的，正式服务器上跑一遍也没有坏处。

---

## 3.6 配置文件

### 原理

![my.cnf 指向 mysql.cnf，它再包含 conf.d 和 mysql.conf.d 两个目录，服务器配置主要在 mysqld.cnf](images/ch03-06-配置文件怎样拼起来.png)

*图 3-6　Ubuntu 上的配置文件怎样拼在一起（示意图）*

Windows 上只有一个 `my.ini`。Ubuntu 上 mysqld 先读 `/etc/mysql/my.cnf`，它通过 `!includedir` 把两个目录里的所有 `.cnf` 文件都读进来。服务器自己的配置主要在 `/etc/mysql/mysql.conf.d/mysqld.cnf`。

### 小例子：看看 mysqld.cnf 里设了什么

```text
ubuntu@web01:~$ grep -v '^#' /etc/mysql/mysql.conf.d/mysqld.cnf | grep -v '^$'
[mysqld]
user		= mysql
bind-address		= 127.0.0.1
mysqlx-bind-address	= 127.0.0.1
key_buffer_size		= 16M
myisam-recover-options  = BACKUP
log_error = /var/log/mysql/error.log
max_binlog_size   = 100M
```

两个 `grep -v` 去掉了注释行（`#` 开头）和空行，只留下真正生效的设置。

| 行 | 意思 |
|---|---|
| `[mysqld]` | 下面的设置给服务器 mysqld 用 |
| `user = mysql` | 服务器以 Linux 用户 `mysql` 的身份运行 |
| `bind-address = 127.0.0.1` | 只允许本机连接（3.3 节） |
| `log_error = …` | 错误日志的位置 |
| 其余三行 | MyISAM 和 binlog 的设置，暂时不用管 |

### 怎样改配置：新建一个文件

推荐的做法是**不改软件包自带的 mysqld.cnf**，而是在 `mysql.conf.d` 里新建一个文件，例如 `99-my.cnf`。同一个参数写了多次时，后读到的生效；目录里的文件按文件名顺序读，`99` 开头的排在最后。好处是以后 `apt upgrade` 升级 MySQL 时，软件包可能会更新 mysqld.cnf，你自己的文件不会被覆盖，也不会被问要不要替换。

具体步骤在动手练习 2 里做。

---

## 3.7 启动、停止、重新启动

| 命令 | 作用 |
|---|---|
| `sudo systemctl stop mysql` | 停止 |
| `sudo systemctl start mysql` | 启动 |
| `sudo systemctl restart mysql` | 重新启动，改了配置文件后用 |
| `sudo systemctl enable mysql` | 设成开机自启（装好时已经是） |
| `sudo systemctl disable mysql` | 取消开机自启 |
| `systemctl status mysql` | 查看状态（查看不用 sudo） |

这些命令成功时都不显示内容，用 `systemctl status mysql` 看结果。

服务启动失败时，看两个地方：

```text
ubuntu@web01:~$ sudo tail -n 20 /var/log/mysql/error.log
ubuntu@web01:~$ sudo journalctl -u mysql -n 20
```

`tail -n 20` 显示文件的最后 20 行；`journalctl -u mysql` 显示 systemd 记录的 mysql 服务日志。错误日志的内容和第 2 章常见问题「执行配置时启动服务器这一步失败」里的格式一样（`[ERROR] [MY-…]`）。

⚠ 本节的 systemctl、journalctl 操作未实机验证。

---

## 3.8 root 想用密码登录时怎么办

有些图形工具要求用密码登录 root。可以把 root 改成密码认证，但要知道后果。

```text
mysql> ALTER USER 'root'@'localhost' IDENTIFIED WITH caching_sha2_password BY 'Root#2026';
Query OK, 0 rows affected (0.01 sec)

mysql> exit
Bye
```

改完以后：

```text
ubuntu@web01:~$ mysql -u root -p
Enter password: 
Welcome to the MySQL monitor.  Commands end with ; or \g.
…
mysql> SELECT CURRENT_USER();
+----------------+
| CURRENT_USER() |
+----------------+
| root@localhost |
+----------------+
1 row in set (0.00 sec)

mysql> exit
Bye
ubuntu@web01:~$ sudo mysql
ERROR 1045 (28000): Access denied for user 'root'@'localhost' (using password: NO)
```

`mysql -u root -p` 能用密码登录了，但 `sudo mysql` 反而不行了：root 现在要密码，`sudo mysql` 没有给密码（`using password: NO`）。

改回 auth_socket（用密码登录后执行）：

```text
mysql> ALTER USER 'root'@'localhost' IDENTIFIED WITH auth_socket;
Query OK, 0 rows affected (0.01 sec)
```

之后 `sudo mysql` 又能登录了。

**建议**：Ubuntu 上 root 保持 auth_socket 不变。需要用密码登录的场合（图形工具、程序），按第 40 章另建一个账号，不要用 root。

---

## ⚠ 常见问题

![2002 是服务器没运行；1698 是 root 用 auth_socket，要用 sudo；1045 是密码错或已改成密码登录](images/ch03-07-登录失败先看错误号.png)

*图 3-7　在 Ubuntu 上登录失败时先看错误号*

### mysql -u root -p 报 ERROR 1698

**现象**：

```text
ubuntu@web01:~$ mysql -u root -p
Enter password: 
ERROR 1698 (28000): Access denied for user 'root'@'localhost'
```

**原因**：Ubuntu 上 MySQL 的 root 用 auth_socket 认证，只认操作系统用户 root。你是以 ubuntu 用户运行的，输入什么密码都没用。

**处理步骤**：

1. 改用 `sudo mysql`（不要 `-u root -p`）。
2. 如果是程序或图形工具要连 MySQL，不要用 root，按第 40 章建一个用密码登录的账号。

**怎样算处理好**：`sudo mysql` 能看到 `mysql>` 提示符。

**怎样预防**：记住 Windows 和 Ubuntu 上 root 的登录方式不同（3.1 节的表）。

### 报 ERROR 2002，连不上套接字

**现象**：

```text
ubuntu@web01:~$ sudo mysql
ERROR 2002 (HY000): Can't connect to local MySQL server through socket '/var/run/mysqld/mysqld.sock' (2)
```

**原因**：服务器没有运行。在 Linux 本机，客户端通过套接字文件连接，服务器不在时套接字文件不存在（括号里的 2 表示「没有这个文件」；有时是 111，表示文件还在但没有程序在等待连接）。这相当于 Windows 上的 ERROR 2003。

**处理步骤**：

1. `systemctl status mysql` 看状态。
2. 是 `inactive (dead)`：运行 `sudo systemctl start mysql`。
3. 是 `failed` 或启动后马上停止：`sudo tail -n 20 /var/log/mysql/error.log`，按第 2 章常见问题里的方法，从 `[ERROR]` 行找原因。

**怎样算处理好**：`systemctl status mysql` 显示 `active (running)`，`sudo mysql` 能登录。

**怎样预防**：改完配置文件马上 `sudo systemctl restart mysql` 并查看状态，出错立刻知道是刚才改的内容。

⚠ 本问题的 systemctl 操作未实机验证，报错信息是实测的。

### 别的电脑连不上服务器上的 MySQL

**现象**：从 Windows 电脑的 DBeaver 连 `192.168.1.50:3306`，报连接被拒绝（Connection refused）。

**原因**：Ubuntu 软件包默认 `bind-address = 127.0.0.1`，MySQL 只在本机地址上监听，从网络来的连接根本到不了 MySQL。

**处理步骤**：远程连接要同时改三处：监听地址、防火墙、允许远程登录的账号。第 42 章专门讲，现在先不改。

**怎样算处理好**：第 42 章做完后，能从 Windows 连上服务器的 MySQL。

**怎样预防**：只有确实需要远程连接时才开放，并且只对需要的 IP 开放。网站程序和 MySQL 在同一台服务器上时，根本不需要开放。

---

## 🎯 动手练习

### 练习 1：找出 root 的认证方式

在 Ubuntu 服务器上，用一条 SQL 只查出 root 这一个账号的 user、host、plugin 三列。

**验收标准**：结果只有 1 行，`plugin` 列是 `auth_socket`。

### 练习 2：用新建配置文件的方式修改最大连接数

MySQL 默认最多同时接受 151 个连接（`max_connections`）。把它改成 200：

1. 先在 MySQL 里查出当前值。
2. 不改 mysqld.cnf，在 `/etc/mysql/mysql.conf.d/` 里新建 `99-my.cnf` 写入设置。
3. 重新启动服务，再查一次。

提示：查看用 `SHOW VARIABLES LIKE 'max_connections';`；配置文件第一行要写 `[mysqld]`；新建文件可以用 `sudo nano 文件名`。

**验收标准**：重新启动后查到的 `max_connections` 是 `200`；`mysqld.cnf` 没有被改动。

卡住了看文末参考答案。

---

## 📌 一句话总结

Ubuntu 上 apt 一条命令装好 MySQL，root 用 sudo mysql 登录，默认只允许本机连接。

---

## 和 SQL Server 不同的地方

| 项目 | SQL Server on Linux | MySQL 8.4 on Ubuntu | 要注意什么 |
|---|---|---|---|
| 安装 | 先加微软的软件源，`apt install mssql-server`，再运行 `mssql-conf setup` 选版本、设 sa 密码 | Ubuntu 自带的软件源里就有，`apt install mysql-server` 装完即可用 | MySQL 不需要单独的配置向导 |
| 管理员登录 | sa + 密码 | `sudo mysql`，auth_socket，不用密码 | Ubuntu 上 `mysql -u root -p` 会报 1698 |
| 配置 | `mssql-conf` 命令改 `/var/opt/mssql/mssql.conf` | 直接编辑 `/etc/mysql/mysql.conf.d/` 下的文本文件 | 改完都要重启服务 |
| 数据目录 | `/var/opt/mssql/data` | `/var/lib/mysql` | |
| 服务名 | `mssql-server` | `mysql` | `systemctl status mysql` |
| 默认监听 | 所有地址的 1433 | 只监听 127.0.0.1 的 3306 | MySQL 默认从网络连不进来（第 42 章） |
| 本机连接 | TCP（localhost,1433） | 套接字文件 `/var/run/mysqld/mysqld.sock` | 所以本机连接报错是 2002（套接字），不是 2003（TCP） |

---

## 下一章

回到 Windows，学会 mysql 命令行客户端的连接参数、提示符和常用命令，并能处理连不上、密码错等报错。

---

<!-- 以下是参考答案，先自己动手，卡住了再往下翻 -->































## 参考答案

### 练习 1

```text
ubuntu@web01:~$ sudo mysql
mysql> SELECT user, host, plugin FROM mysql.user WHERE user = 'root';
+------+-----------+-------------+
| user | host      | plugin      |
+------+-----------+-------------+
| root | localhost | auth_socket |
+------+-----------+-------------+
1 row in set (0.00 sec)
```

思路：`mysql.user` 是 mysql 系统库里存账号的表；`WHERE user = 'root'` 只留下用户名是 root 的行（WHERE 在第 15 章详细讲）。

### 练习 2

第 1 步，查当前值：

```text
mysql> SHOW VARIABLES LIKE 'max_connections';
+-----------------+-------+
| Variable_name   | Value |
+-----------------+-------+
| max_connections | 151   |
+-----------------+-------+
1 row in set (0.00 sec)

mysql> exit
```

第 2 步，新建配置文件：

```text
ubuntu@web01:~$ sudo nano /etc/mysql/mysql.conf.d/99-my.cnf
```

在 nano 里输入下面两行，按 Ctrl+O、回车保存，Ctrl+X 退出：

```ini
[mysqld]
max_connections = 200
```

第 3 步，重新启动并确认：

```text
ubuntu@web01:~$ sudo systemctl restart mysql
ubuntu@web01:~$ sudo mysql
mysql> SHOW VARIABLES LIKE 'max_connections';
+-----------------+-------+
| Variable_name   | Value |
+-----------------+-------+
| max_connections | 200   |
+-----------------+-------+
1 row in set (0.00 sec)
```

思路：`mysql.conf.d` 目录里的文件都会被读进来，`99-my.cnf` 排在 `mysqld.cnf` 后面，同一个参数以后读到的为准。配置文件只在服务器启动时读一次，所以必须重新启动。

两次 `SHOW VARIABLES` 的结果是实测的；`systemctl restart` 未实机验证（写作环境里用重新启动 mysqld 代替）。
