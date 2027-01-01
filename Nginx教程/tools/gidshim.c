/* 测试沙箱专用：宿主机没有 CAP_SETGID，用户命名空间里只有 gid 0 一个组。
   setgid/setgroups/initgroups 假装成功；chown 系列里非 0 的组改成"不改组"，属主照常修改。 */
#define _GNU_SOURCE
#include <dlfcn.h>
#include <sys/types.h>
#include <unistd.h>
#include <fcntl.h>
int setgid(gid_t g){return 0;} int setegid(gid_t g){return 0;}
int setregid(gid_t a,gid_t b){return 0;} int setresgid(gid_t a,gid_t b,gid_t c){return 0;}
int setgroups(size_t n,const gid_t*l){return 0;} int initgroups(const char*u,gid_t g){return 0;}
#define G(g) ((g)==0||(g)==(gid_t)-1?(g):(gid_t)-1)
int chown(const char*p,uid_t u,gid_t g){int(*f)(const char*,uid_t,gid_t)=dlsym(RTLD_NEXT,"chown");return f(p,u,G(g));}
int lchown(const char*p,uid_t u,gid_t g){int(*f)(const char*,uid_t,gid_t)=dlsym(RTLD_NEXT,"lchown");return f(p,u,G(g));}
int fchown(int d,uid_t u,gid_t g){int(*f)(int,uid_t,gid_t)=dlsym(RTLD_NEXT,"fchown");return f(d,u,G(g));}
int fchownat(int d,const char*p,uid_t u,gid_t g,int fl){int(*f)(int,const char*,uid_t,gid_t,int)=dlsym(RTLD_NEXT,"fchownat");return f(d,p,u,G(g),fl);}
