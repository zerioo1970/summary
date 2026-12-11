# 反复执行 apt-get install；遇到解包失败的 .deb 单独 dpkg -i 后再试
export DEBIAN_FRONTEND=noninteractive
for n in 1 2 3 4 5 6 7 8; do
  out=$(apt-get install -y -q --no-install-recommends "$@" 2>&1)
  bad=$(echo "$out" | sed -n 's/^dpkg: error processing archive \(.*\.deb\) (--unpack):/\1/p' | head -1)
  if [ -z "$bad" ] && ! echo "$out" | grep -q '^E:'; then echo "OK after $n"; exit 0; fi
  echo "try $n failed: ${bad:-$(echo "$out" | grep '^E:' | head -2)}"
  [ -n "$bad" ] && dpkg -i "$bad" >/dev/null 2>&1
  [ -z "$bad" ] && apt-get -f install -y -q >/dev/null 2>&1
done
echo "$out" | tail -15
