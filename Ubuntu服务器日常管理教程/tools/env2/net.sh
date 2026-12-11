# 模拟服务器网络：ens33 = 192.168.1.50/24，网关 192.168.1.1（测试用 dummy 网卡）
ip link set lo up
ip link add ens33 type dummy 2>/dev/null; ip link set dev ens33 address 00:0c:29:3a:5b:7c; ip link set ens33 up
ip addr add 192.168.1.50/24 dev ens33; ip route add default via 192.168.1.1
