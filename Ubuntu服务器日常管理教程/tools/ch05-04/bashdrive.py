# interactive bash driver: python3 tty.py steps.json outdir ; screen snapshots as txt
import os,pty,sys,json,time,select,fcntl,termios,struct
sys.path.insert(0,'/projects/sandbox/.tools/pylib'); import pyte
_sgr=pyte.Screen.select_graphic_rendition
pyte.Screen.select_graphic_rendition=lambda self,*a,**k: _sgr(self,*a) if not k.get('private') else None

for _n in ['report_device_status','set_mode','reset_mode','report_device_attributes','erase_in_display','erase_in_line']:
    _f=getattr(pyte.Screen,_n,None)
    if _f:
        def _w(self,*a,_f=_f,**k):
            k.pop('private',None)
            try: return _f(self,*a,**k)
            except TypeError: return None
        setattr(pyte.Screen,_n,_w)
COLS,ROWS=int(os.environ.get('COLS',90)),int(os.environ.get('ROWS',24))
steps=json.load(open(sys.argv[1])); out=sys.argv[2]; os.makedirs(out,exist_ok=True)
scr=pyte.Screen(COLS,ROWS); st=pyte.ByteStream(scr)
pid,fd=pty.fork()
if pid==0:
    os.environ['TERM']='xterm'
    os.execv('/projects/sandbox/.tools/wr.sh',['wr.sh']+(os.environ.get('SHCMD','su - ubuntu').split()))
fcntl.ioctl(fd,termios.TIOCSWINSZ,struct.pack('HHHH',ROWS,COLS,0,0))
def pump(t):
    end=time.time()+t
    while time.time()<end:
        r,_,_=select.select([fd],[],[],0.05)
        if r:
            try: st.feed(os.read(fd,65536))
            except OSError: return
pump(2)
for s in steps:
    if 'sys' in s:
        import subprocess; subprocess.run(s['sys'],shell=True); pump(0.3)
    if 'raw' in s:
        os.write(fd,s['raw'].encode()); pump(0.2)
    if 'k' in s:
        for ch in s['k']:
            os.write(fd,ch.encode()); pump(s.get('gap',0.05))
    pump(s.get('w',0.8))
    if 'shot' in s:
        lines=[l.rstrip() for l in scr.display]
        if s.get('cur'): lines[scr.cursor.y]=lines[scr.cursor.y]+'    <<< cursor col %d'%scr.cursor.x
        open(f"{out}/{s['shot']}.txt",'w').write("\n".join(lines).rstrip()+"\n")
    if s.get('clear'): os.write(fd,b'\x0c'); pump(0.5)
os.kill(pid,9)
