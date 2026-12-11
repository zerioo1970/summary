#!/bin/bash
# userns 版：沙箱去掉了 CAP_SYS_ADMIN，只能用用户命名空间（只映射 uid 0）
T=/projects/sandbox/.tools
exec /usr/libexec/bwrap/bwrap --unshare-user --uid 0 --gid 0 --unshare-uts --hostname web01 ${NET:+--unshare-net} --die-with-parent \
 --bind $T/w2604 / --dev /dev --bind /proc /proc --tmpfs /tmp --tmpfs /run \
 --setenv HOME /root --setenv LANG C.UTF-8 --setenv LC_ALL C.UTF-8 --setenv TERM xterm \
 --unsetenv CURL_CA_BUNDLE --unsetenv SSL_CERT_FILE --unsetenv REQUESTS_CA_BUNDLE --unsetenv SSL_CERT_DIR \
 --setenv PATH /usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin -- "$@"
