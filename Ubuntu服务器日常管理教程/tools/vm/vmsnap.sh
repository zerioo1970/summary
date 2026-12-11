cd /vm
cp --sparse=always sda.qcow2 snap-sda-pkgs.qcow2
qemu-img create -f qcow2 sdc.qcow2 40G >/dev/null
qemu-img create -f qcow2 sdd.qcow2 5G >/dev/null
ls -l *.qcow2
