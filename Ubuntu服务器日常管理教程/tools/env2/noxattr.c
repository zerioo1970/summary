/* 测试环境用：用户命名空间里写 security.* 扩展属性会失败，这里让它假装成功 */
#define _GNU_SOURCE
#include <string.h>
#include <dlfcn.h>
#include <sys/types.h>
#include <sys/xattr.h>
#include <errno.h>
static int skip(const char *n){ return n && (strncmp(n,"security.",9)==0 || strncmp(n,"system.posix_acl",16)==0); }
#define W(fn, ...) static int (*r)(); if(!r) r=dlsym(RTLD_NEXT,#fn);
int fsetxattr(int fd,const char*n,const void*v,size_t s,int f){ if(skip(n)) return 0; W(fsetxattr) int x=r(fd,n,v,s,f); if(x<0&&(errno==EINVAL||errno==EPERM||errno==EOPNOTSUPP)) return 0; return x; }
int setxattr(const char*p,const char*n,const void*v,size_t s,int f){ if(skip(n)) return 0; W(setxattr) int x=r(p,n,v,s,f); if(x<0&&(errno==EINVAL||errno==EPERM||errno==EOPNOTSUPP)) return 0; return x; }
int lsetxattr(const char*p,const char*n,const void*v,size_t s,int f){ if(skip(n)) return 0; W(lsetxattr) int x=r(p,n,v,s,f); if(x<0&&(errno==EINVAL||errno==EPERM||errno==EOPNOTSUPP)) return 0; return x; }
/* 用户命名空间只映射了 root，改成其他用户/组会 EINVAL，这里假装成功 */
#include <fcntl.h>
#include <unistd.h>
#define C(call) int x=call; if(x<0&&errno==EINVAL){ errno=0; return 0;} return x;
int chown(const char*p,uid_t u,gid_t g){ static int(*r)(const char*,uid_t,gid_t); if(!r) r=dlsym(RTLD_NEXT,"chown"); C(r(p,u,g)) }
int lchown(const char*p,uid_t u,gid_t g){ static int(*r)(const char*,uid_t,gid_t); if(!r) r=dlsym(RTLD_NEXT,"lchown"); C(r(p,u,g)) }
int fchown(int fd,uid_t u,gid_t g){ static int(*r)(int,uid_t,gid_t); if(!r) r=dlsym(RTLD_NEXT,"fchown"); C(r(fd,u,g)) }
int fchownat(int d,const char*p,uid_t u,gid_t g,int f){ static int(*r)(int,const char*,uid_t,gid_t,int); if(!r) r=dlsym(RTLD_NEXT,"fchownat"); C(r(d,p,u,g,f)) }
