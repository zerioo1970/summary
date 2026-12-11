# 生成模拟的 /var/log/auth.log：203.0.113.5 连续 6 次密码错误，192.168.1.10 输错一次后成功
import datetime,sys
now=datetime.datetime.now().astimezone()
lines=[]
def L(sec,msg): t=(now-datetime.timedelta(seconds=sec)).isoformat(timespec='microseconds'); lines.append(f"{t} web01 {msg}")
for i,u in enumerate(['root','admin','admin','test','oracle','root']):
    inv='' if u=='root' else 'invalid user '
    L(60-i*5, f"sshd-session[{2301+i}]: Failed password for {inv}{u} from 203.0.113.5 port {51200+i} ssh2")
L(20,"sshd-session[2401]: Failed password for ubuntu from 192.168.1.10 port 50001 ssh2")
L(15,"sshd-session[2401]: Accepted password for ubuntu from 192.168.1.10 port 50001 ssh2")
open(sys.argv[1],'a').write("\n".join(lines)+"\n")
