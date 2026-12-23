run(){ v=$1; shift; echo "################ 变体 $v"; PRE=/projects/sandbox/.tools/pre/$v.sh CH=ch03 TESTS=/projects/sandbox/.tools/t03.sh LOGN=0 CASES="$1" timeout 50 bash /projects/sandbox/.tools/t2.sh 2>&1 | grep -v "^--- app.log"; }
run 3a '[["根地址","/"],["直接写文件名","/index.html"]]'
run 3b '[["根地址","/"]]'
run 3c '[["根地址","/"]]'
run 3d '[["nobody","/?loginName=nobody"]]'
run 3e '[["innerHTML","/?loginName=%3Cb%3E%E7%B2%97%E4%BD%93%3C%2Fb%3E","ch03-05-innerHTML.png"],["innerHTML2","/?loginName=%3Cimg%20src=x%20onerror=alert(1)%3E"]]'
run 3f '[["GBK","/","ch03-06-文件编码不对.png"]]'
run 3g '[["根地址","/"]]'
