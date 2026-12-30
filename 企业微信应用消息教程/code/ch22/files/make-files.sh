#!/usr/bin/env bash
# 第 27 章的测试文件是用 ffmpeg 7.0.2（johnvansickle.com 的 Linux 静态版）生成的，命令如下。
# 在 Windows 上用 gyan.dev 的 ffmpeg（essentials 版就带 libopencore-amrnb 和 libx264），命令相同。

# notice.mp3：3 秒的 440Hz 提示音，44.1kHz 双声道，模拟「手头只有 MP3」
ffmpeg -y -f lavfi -i "sine=frequency=440:duration=3" -ac 2 -ar 44100 -c:a libmp3lame -b:a 64k notice.mp3

# notice.amr：把 MP3 转成 AMR（8000Hz、单声道、12.2kbit/s），企业微信语音只收 AMR
ffmpeg -y -i notice.mp3 -ar 8000 -ac 1 -c:a libopencore_amrnb -b:a 12.2k notice.amr

# product-demo.mp4：2 秒的测试画面 + 提示音，H.264 视频 + AAC 音频
ffmpeg -y -f lavfi -i "testsrc=duration=2:size=320x180:rate=15" -f lavfi -i "sine=frequency=660:duration=2" \
  -c:v libx264 -crf 32 -preset medium -pix_fmt yuv420p -c:a aac -b:a 64k -movflags +faststart -shortest product-demo.mp4
