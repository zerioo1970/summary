import sys
lines=open(sys.argv[1]).read().splitlines()
out=['#!/bin/bash','exec 2>&1','__p(){ local w=${PWD/#$HOME/\\~}; printf "%s@ZHANG-PC:%s$ %s\\n" "$USER" "$w" "$1"; }']
for l in lines:
    if not l.strip() or l.startswith('#'): continue
    q=l.replace("'","'\\''")
    out.append(f"__p '{q}'")
    out.append(l+' 2>&1')
print('\n'.join(out))
