cd /vm
cloud-localds seed.img user-data meta-data
qemu-img create -f qcow2 -F qcow2 -b base.img sda.qcow2 12G >/dev/null
qemu-img create -f qcow2 sdb.qcow2 10G >/dev/null
qemu-img info sda.qcow2 | head -4
ls -l
