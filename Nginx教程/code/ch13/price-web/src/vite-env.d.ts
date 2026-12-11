// src/vite-env.d.ts：告诉 TypeScript 有哪些 VITE_ 开头的环境变量
/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_BASE?: string
}
